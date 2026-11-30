using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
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
        private readonly HintFinder _hints = new HintFinder();
        private readonly BoardSoundCues _cues;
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

        /// <summary>Raised when a hint search ends (see <see cref="ShowHint"/>); Shown means the hint is on the board.</summary>
        public event Action<HintResult> HintFinished;

        public bool IsBusy => _busy;
        public int Selected => _selected;
        public bool IsSearchingHint => _hints.IsSearching;

        public BoardPresenter(BoardView view, PointerInput input, ISoundService sound, IHaptics haptics)
        {
            _view = view;
            _input = input;
            _sound = sound;
            _haptics = haptics;
            _input.Tapped += OnTapped;
            _input.Swiped += OnSwiped;
            _cues = new BoardSoundCues(view, sound);
            _hints.Finished += OnHintFinished;
        }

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

            _hints.Cancel(); // after unbinding, so listeners can tell "level left" from "board changed"
            _view.Clear();
        }

        /// <summary>A session is bound: a level is on the board.</summary>
        public bool IsBound => _session != null;

        /// <summary>Stops a running hint search (e.g. a debug cheat changes the board behind the presenter).</summary>
        public void CancelHint() => _hints.Cancel();

        /// <summary>The level's stored shortest solution, so a hint on that path is a lookup (D19).</summary>
        public void SetSolution(IReadOnlyList<Move> solution) =>
            _hints.SetSolution(_session?.Board, _session?.FlipsLeft ?? 0, solution);

        /// <summary>Advances a running hint search by one frame's slice (driven by the game flow's tick).</summary>
        public void Tick() => _hints.Tick();

        /// <summary>
        /// Highlights the next move of a shortest solution at once when it is on the stored path (Shown); otherwise a
        /// search starts (Searching) and its outcome arrives through <see cref="HintFinished"/>.
        /// </summary>
        public HintResult ShowHint()
        {
            if (_session == null || _session.IsOver || _busy)
            {
                return HintResult.Unavailable;
            }

            HintResult result = _hints.Request(_session.Board, _session.FlipsLeft, out Move move);
            if (result == HintResult.Shown)
            {
                Highlight(move);
            }

            return result;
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

        private void ApplyPour(Move pour)
        {
            int sourceBefore = _session.Board.CountAt(pour.From);
            int targetBefore = _session.Board.CountAt(pour.To);
            int color = _session.Board.TopColor(pour.From);
            // Where the run comes to rest: the top, or under lighter liquids (spec 08); the view inserts it there.
            int landing = _session.Board.LandingIndex(pour.To, color);
            if (!_session.TryApply(pour))
            {
                return;
            }

            int amount = sourceBefore - _session.Board.CountAt(pour.From);
            StartTurn(new MoveOutcome(pour, amount, color));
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

            StartTurn(new MoveOutcome(flip, 0, 0));
            _sound.Play(SoundId.Flip);
            _haptics.Play(HapticKind.Medium);
            _completionStreak = 0;
            AfterMoveFeedback();
            _view.PlayFlip(glass, _session.Board.GetColors(glass), FinishTurn);
        }

        /// <summary>
        /// The move is in the model: a hint search for the old board is cancelled (its answer would mislead), the move
        /// is reported, and input locks until the animation ends.
        /// </summary>
        private void StartTurn(MoveOutcome outcome)
        {
            _hints.Cancel();
            MoveMade?.Invoke(outcome);
            ClearHint();
            _busy = true;
            _selected = -1;
            SelectionChanged?.Invoke(-1);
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

        private void OnHintFinished(HintResult result, Move move)
        {
            if (result == HintResult.Shown && _session != null)
            {
                // No deselect here: the answer arrives a second or so later, and a glass the player picked meanwhile
                // stays picked.
                _view.SetHint(move.From, move.Kind == MoveKind.Pour ? move.To : move.From);
            }

            HintFinished?.Invoke(result);
        }

        private void Highlight(Move move)
        {
            Deselect();
            _view.SetHint(move.From, move.Kind == MoveKind.Pour ? move.To : move.From);
        }

        private void OnBoardReset()
        {
            _hints.Cancel(); // undo or an added glass changed the board the search started from
            _selected = -1;
            _busy = false;
            _bufferedTaps.Clear();
            _view.Sync(_session.Board);
        }

        public void Dispose()
        {
            _hints.Finished -= OnHintFinished;
            if (_input != null)
            {
                _input.Tapped -= OnTapped;
                _input.Swiped -= OnSwiped;
            }

            _cues.Dispose();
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
