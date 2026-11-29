using System;
using Hourglass.Gameplay.Config;
using Hourglass.Meta.Economy;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>Puts an attempt on screen (menus away, HUD up, board bound) and keeps the HUD's numbers current.</summary>
    internal sealed class LevelStage
    {
        private static readonly BoosterKind[] Boosters = { BoosterKind.Undo, BoosterKind.ExtraGlass, BoosterKind.Hint };

        private readonly FlowContext _context;
        private readonly BoardRig _board;

        public LevelStage(FlowContext context, BoardRig board)
        {
            _context = context;
            _board = board;
        }

        /// <summary>Shows the session of <see cref="PlayState"/>; <paramref name="setTitle"/> names it in the HUD.</summary>
        public void Present(LevelEntry entry, Action<HudView> setTitle)
        {
            UiRoot ui = _context.Ui;
            ui.Hub.Show(false);
            ui.Map.Show(false);
            ui.Season.Show(false); // an overlay over the hub must never stay over a level
            ui.Hud.ResetCounters();
            setTitle(ui.Hud);
            _board.Presenter.Bind(_context.State.Session);
            _board.Presenter.SetSolution(entry.SolutionMoves());
            RefreshHud();
            ui.Hud.Show(true);
            _context.Navigator.SyncInput();
        }

        public void RefreshHud()
        {
            HudView hud = _context.Ui.Hud;
            PlayState state = _context.State;
            if (state.Session != null)
            {
                hud.SetMoves(state.Session.MovesLeft);
                hud.SetFlips(state.Session.FlipsLeft, state.Session.Level.Flips > 0);
            }

            if (!state.CoinRollPending)
            {
                hud.SetCoins(_context.Profile.Wallet.Coins);
            }

            foreach (BoosterKind kind in Boosters)
            {
                hud.SetBooster(kind, _context.Profile.Boosters.Count(kind));
            }
        }
    }
}
