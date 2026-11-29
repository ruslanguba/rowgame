using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Input;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>The world-space board the flows drive: its view, presenter, pointer input and camera.</summary>
    public sealed class BoardRig
    {
        public BoardView View { get; }
        public BoardPresenter Presenter { get; }
        public PointerInput Input { get; }
        public Camera Camera { get; }

        public BoardRig(BoardView view, BoardPresenter presenter, PointerInput input, Camera camera)
        {
            View = view;
            Presenter = presenter;
            Input = input;
            Camera = camera;
        }
    }
}
