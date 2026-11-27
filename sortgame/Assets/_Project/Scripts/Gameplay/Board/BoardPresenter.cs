using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Input;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using UnityEngine;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// Connects taps to the session: select a glass, pour into another, flip with the floating button.
    /// The model changes first; the view then animates and input stays locked until it finishes.
    /// </summary>
    public sealed class BoardPresenter : IDisposable
    {
        // Budget chosen for mid-game states of the shipped levels; the WebGL main-thread cost is not measured
        // yet (to check with the first WebGL build on the hardest level).
        private const int HintSolverNodes = 150_000;

        private readonly BoardView _view;
        private readonly PointerInput _input;
        private readonly ISoundService _sound;
        private readonly IHaptics _haptics;
        private const int MaxBufferedTaps = 2;
        private const int LowMovesWarning = 3;
        private const float ComboPitchStep = 0.12f;
        private const float MaxComboPitch = 1.6f;

        private readonly Queue<Vector2> _bufferedTaps = new Queue<Vector2>();
        private GameSession _session;
        private readonly Dictionary<string, Move> _solutionPath = new Dictionary<string, Move>();
        private int _selected = -1;
        private bool _busy;
        private int _completionStreak;

        /// <summary>Raised after a move's animation has finished; check the session state then.</summary>
        public event Action TurnFinished;

        /// <summary>Raised when a move was applied (before the animation), for analytics and tutorials.</summary>
        public event Action<MoveOutcome> MoveMade;

        /// <summary>Raised when a glass becomes complete.</summary>
        public event Action<int> GlassCompleted;

        /// <summary>Raised when a glass is selected or deselected (-1).</summary>
        public event Action<int> SelectionChanged;

        public bool IsBusy => _busy;
        public int Selected => _selected;

        public BoardPresenter(BoardView view, PointerInput input, ISoundService sound, IHaptics haptics)
        {
            _view = view;
            _input = input;
            _sound = sound;
            _haptics = haptics;
            _input.Tapped += OnTapped;
            _input.Swiped += OnSwiped;
            _view.LidMoved += OnLidMoved;
            _view.StreamStarted += OnStreamStarted;
            _view.StreamLanded += OnStreamLanded;
            _view.NeckFlowStarted += OnNeckFlowStarted;
        }

        // Sounds that follow the animation, raised by the view at the exact moments.
        private void OnLidMoved(bool open) => _sound.Play(open ? SoundId.LidOpen : SoundId.LidClose);

        private void OnStreamStarted() => _sound.Play(SoundId.Pour);

        private void OnStreamLanded() => _sound.Play(SoundId.Land);

        private void OnNeckFlowStarted() => _sound.Play(SoundId.NeckFlow);

        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _session.BoardReset += OnBoardReset;
            _selected = -1;
            _busy = false;
            _completionStreak = 0;
            _bufferedTaps.Clear();
            _view.Build(session.Board);
        }

        /// <summary>Rebuilds the view from the current board (e.g. after a resize) and resets selection.</summary>
        public void Rebuild()
        {
            if (_session == null)
            {
                return;
            }

            _selected = -1;
            _busy = false;
            _bufferedTaps.Clear();
            _view.Build(_session.Board);
            SelectionChanged?.Invoke(-1);
        }

        public void Unbind()
        {
            if (_session != null)
            {
                _session.BoardReset -= OnBoardReset;
                _session = null;
            }

            _view.Clear();
        }

        /// <summary>Asks the solver for the next optimal move from the current state and highlights it.</summary>
        /// <summary>
        /// Remembers the states along the level's stored shortest solution, each with its next move, so a hint on
        /// that path is a lookup instead of a search (the hard levels need seconds of search from the start).
        /// </summary>
        public void SetSolution(IReadOnlyList<Move> solution)
        {
            _solutionPath.Clear();
            if (_session == null || solution == null)
            {
                return;
            }

            SandBoard board = _session.Board.Clone();
            int flips = _session.FlipsLeft;
            foreach (Move move in solution)
            {
                if (!board.CanApply(move))
                {
                    _solutionPath.Clear(); // a stale solution must never give a wrong hint
                    return;
                }

                _solutionPath[StateKey(board, flips)] = move;
                board.Apply(move);
                flips -= move.Kind == MoveKind.Flip ? 1 : 0;
            }
        }

        private static string StateKey(SandBoard board, int flipsLeft)
        {
            var key = new System.Text.StringBuilder(board.GlassCount * 9 + 2);
            key.Append(flipsLeft).Append(':');
            for (int g = 0; g < board.GlassCount; g++)
            {
                key.Append(board.EncodeGlass(g).ToString("X8"));
            }

            return key.ToString();
        }

        public HintResult ShowHint()
        {
            if (_session == null || _session.IsOver || _busy)
            {
                return HintResult.Unavailable;
            }

            if (_solutionPath.TryGetValue(StateKey(_session.Board, _session.FlipsLeft), out Move stored))
            {
                Deselect();
                _view.SetHint(stored.From, stored.Kind == MoveKind.Pour ? stored.To : stored.From);
                return HintResult.Shown;
            }

            SolveResult result = new SandSolver(HintSolverNodes).Solve(_session.Board, _session.FlipsLeft);
            if (!result.IsSolvable || result.Moves.Count == 0)
            {
                return result.HitNodeLimit ? HintResult.TooComplex : HintResult.NoSolution;
            }

            Move next = result.Moves[0];
            Deselect();
            _view.SetHint(next.From, next.Kind == MoveKind.Pour ? next.To : next.From);
            return HintResult.Shown;
        }

        public void ClearHint() => _view.SetHint(-1, -1);

        private void OnTapped(Vector2 world)
        {
            if (_session == null || _session.IsOver)
            {
                return;
            }

            if (_busy)
            {
                // Buffer instead of dropping: fast players pick the next glass while sand is still falling.
                if (_bufferedTaps.Count < MaxBufferedTaps)
                {
                    _bufferedTaps.Enqueue(world);
                }

                return;
            }

            if (_selected >= 0 && _view.HitsFlipButton(world))
            {
                TryFlip(_selected);
                return;
            }

            int glass = _view.Pick(world);
            if (glass < 0)
            {
                Deselect();
                return;
            }

            if (_selected < 0)
            {
                TrySelect(glass);
                return;
            }

            if (glass == _selected)
            {
                Deselect();
                return;
            }

            Move pour = Move.Pour(_selected, glass);
            if (_session.CanApply(pour))
            {
                ApplyPour(pour);
            }
            else if (!_session.Board.IsEmpty(glass))
            {
                _sound.Play(SoundId.Tap);
                Select(glass);
            }
            else
            {
                Reject(glass);
            }
        }

        private void TrySelect(int glass)
        {
            if (_session.Board.IsEmpty(glass) || _session.Board.IsComplete(glass))
            {
                Reject(glass);
                return;
            }

            _sound.Play(SoundId.Tap);
            _haptics.Play(HapticKind.Light);
            Select(glass);
        }

        private void Select(int glass)
        {
            ClearHint();
            _selected = glass;
            bool canFlip = _session.FlipsLeft > 0 && _session.Board.CanFlip(glass);
            _view.Select(glass, canFlip);
            SelectionChanged?.Invoke(glass);
        }

        private void Deselect()
        {
            if (_selected < 0)
            {
                return;
            }

            _selected = -1;
            _view.ClearSelection();
            SelectionChanged?.Invoke(-1);
        }

        /// <summary>Swipe up or down on a glass flips it (same rules as the flip button).</summary>
        private void OnSwiped(Vector2 world)
        {
            if (_session == null || _busy || _session.IsOver)
            {
                return;
            }

            int glass = _view.Pick(world);
            if (glass < 0)
            {
                return;
            }

            if (_session.CanApply(Move.Flip(glass)))
            {
                TryFlip(glass);
            }
            else
            {
                Reject(glass);
            }
        }

        private void Reject(int glass)
        {
            _sound.Play(SoundId.Error);
            _view.Shake(glass);
        }

        private void AfterMoveFeedback()
        {
            int left = _session.MovesLeft;
            if (left > 0 && left <= LowMovesWarning && !_session.Board.IsSolved())
            {
                _sound.Play(SoundId.Tick, 1f + (LowMovesWarning - left) * 0.08f);
                _haptics.Play(HapticKind.Light);
            }
        }

        private static int LandingIndex(SandBoard board, int glass, int color)
        {
            int[] colors = board.GetColors(glass);
            var cells = new byte[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                cells[i] = (byte)colors[i];
            }

            return Materials.LandingIndex(cells, cells.Length, color);
        }

        private void ApplyPour(Move pour)
        {
            int sourceBefore = _session.Board.CountAt(pour.From);
            int targetBefore = _session.Board.CountAt(pour.To);
            int color = _session.Board.TopColor(pour.From);
            // Where the run comes to rest: the top, or under lighter liquids (spec 08); the view inserts it there.
            int landing = LandingIndex(_session.Board, pour.To, color);
            if (!_session.TryApply(pour))
            {
                return;
            }

            int amount = sourceBefore - _session.Board.CountAt(pour.From);
            MoveMade?.Invoke(new MoveOutcome(pour, amount, color));
            ClearHint();
            _busy = true;
            _selected = -1;
            SelectionChanged?.Invoke(-1);
            _haptics.Play(HapticKind.Light); // the pour's sounds follow the animation's cues
            AfterMoveFeedback();
            _view.PlayPour(pour.From, pour.To, sourceBefore, targetBefore, amount, color, landing, () =>
            {
                _view.Refresh(_session.Board);
                if (_session.Board.IsComplete(pour.To))
                {
                    // Consecutive completions climb in pitch: a combo feeling without a combo mechanic.
                    _completionStreak++;
                    float pitch = Mathf.Min(MaxComboPitch, 1f + (_completionStreak - 1) * ComboPitchStep);
                    _sound.Play(SoundId.GlassComplete, pitch);
                    _haptics.Play(HapticKind.Medium);
                    _view.CelebrateGlass(pour.To);
                    GlassCompleted?.Invoke(pour.To);
                }
                else
                {
                    _completionStreak = 0;
                }

                FinishTurn();
            });
        }

        private void TryFlip(int glass)
        {
            Move flip = Move.Flip(glass);
            if (!_session.TryApply(flip))
            {
                Reject(glass);
                return;
            }

            MoveMade?.Invoke(new MoveOutcome(flip, 0, 0));
            ClearHint();
            _busy = true;
            _selected = -1;
            SelectionChanged?.Invoke(-1);
            _sound.Play(SoundId.Flip);
            _haptics.Play(HapticKind.Medium);
            _completionStreak = 0;
            AfterMoveFeedback();
            _view.PlayFlip(glass, _session.Board.GetColors(glass), FinishTurn);
        }

        private void FinishTurn()
        {
            _busy = false;
            TurnFinished?.Invoke();
            // The flow may have ended the level or opened a popup inside TurnFinished; only replay while playing.
            while (!_busy && _bufferedTaps.Count > 0)
            {
                Vector2 tap = _bufferedTaps.Dequeue();
                if (_session == null || _session.IsOver || !_input.Enabled)
                {
                    _bufferedTaps.Clear();
                    break;
                }

                OnTapped(tap);
            }
        }

        private void OnBoardReset()
        {
            _selected = -1;
            _busy = false;
            _bufferedTaps.Clear();
            _view.Sync(_session.Board);
        }

        public void Dispose()
        {
            if (_input != null)
            {
                _input.Tapped -= OnTapped;
                _input.Swiped -= OnSwiped;
            }

            if (_view != null)
            {
                _view.LidMoved -= OnLidMoved;
                _view.StreamStarted -= OnStreamStarted;
                _view.StreamLanded -= OnStreamLanded;
                _view.NeckFlowStarted -= OnNeckFlowStarted;
            }

            if (_session != null)
            {
                _session.BoardReset -= OnBoardReset;
                _session = null;
            }

            if (_view != null)
            {
                _view.Clear();
            }
        }
    }
}
