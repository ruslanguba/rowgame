using System;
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
    /// <summary>Outcome of a hint request.</summary>
    public enum HintResult
    {
        Shown = 0,
        NoSolution = 1,

        /// <summary>The search hit its budget: the board may still be solvable.</summary>
        TooComplex = 2,
        Unavailable = 3
    }

    public sealed class BoardPresenter : IDisposable
    {
        // Large enough for mid-game states of every shipped level, small enough to stay a short hitch on WebGL.
        private const int HintSolverNodes = 150_000;

        private readonly BoardView _view;
        private readonly PointerInput _input;
        private readonly ISoundService _sound;
        private readonly IHaptics _haptics;
        private GameSession _session;
        private int _selected = -1;
        private bool _busy;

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
        }

        public void Bind(GameSession session)
        {
            Unbind();
            _session = session;
            _session.BoardReset += OnBoardReset;
            _selected = -1;
            _busy = false;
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
        public HintResult ShowHint()
        {
            if (_session == null || _session.IsOver || _busy)
            {
                return HintResult.Unavailable;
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
            if (_session == null || _busy || _session.IsOver)
            {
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

        private void Reject(int glass)
        {
            _sound.Play(SoundId.Error);
            _view.Shake(glass);
        }

        private void ApplyPour(Move pour)
        {
            int sourceBefore = _session.Board.CountAt(pour.From);
            int targetBefore = _session.Board.CountAt(pour.To);
            int color = _session.Board.TopColor(pour.From);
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
            _sound.Play(SoundId.Pour);
            _haptics.Play(HapticKind.Light);
            _view.PlayPour(pour.From, pour.To, sourceBefore, targetBefore, amount, color, () =>
            {
                _view.Refresh(_session.Board);
                if (_session.Board.IsComplete(pour.To))
                {
                    _sound.Play(SoundId.GlassComplete);
                    _haptics.Play(HapticKind.Medium);
                    _view.CelebrateGlass(pour.To);
                    GlassCompleted?.Invoke(pour.To);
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
            _view.PlayFlip(glass, _session.Board.GetColors(glass), FinishTurn);
        }

        private void FinishTurn()
        {
            _busy = false;
            TurnFinished?.Invoke();
        }

        private void OnBoardReset()
        {
            _selected = -1;
            _busy = false;
            _view.Sync(_session.Board);
        }

        public void Dispose()
        {
            if (_input != null)
            {
                _input.Tapped -= OnTapped;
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
