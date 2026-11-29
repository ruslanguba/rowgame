using System;
using System.Collections.Generic;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Economy;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Undo, Extra Glass and Hint: from the inventory, or offered for an ad or coins when none is left. Lab boosters
    /// are free and touch no economy (D20); a booster that changes nothing is refunded.
    /// </summary>
    internal sealed class BoosterFlow : IDisposable
    {
        private const int MaxExtraGlasses = 2;

        private readonly FlowContext _context;
        private readonly BoardRig _board;
        private readonly AdOffers _ads;
        private readonly MetaHooks _meta;
        private int _extraGlasses;

        public BoosterFlow(FlowContext context, BoardRig board, AdOffers ads, MetaHooks meta)
        {
            _context = context;
            _board = board;
            _ads = ads;
            _meta = meta;
            _context.State.AttemptStarted += OnAttemptStarted;
        }

        private PlayerProfile Profile => _context.Profile;
        private PlayState State => _context.State;

        public void OnBooster(BoosterKind kind)
        {
            GameSession session = State.Session;
            if (session == null || _board.Presenter.IsBusy || session.State == SessionState.Won)
            {
                return;
            }

            if (!CanUse(kind, out string reason))
            {
                _context.Sound.Play(SoundId.Error);
                _context.Ui.Toast.Show(reason);
                _context.Navigator.ReturnToSessionState(); // e.g. "Extra glass" tapped on the Stuck popup at the cap
                return;
            }

            bool inLab = State.Lab >= 0;
            if (Profile.Boosters.Count(kind) > 0 || inLab)
            {
                if (!inLab)
                {
                    Profile.Boosters.TryConsume(kind);
                }

                Use(kind, inLab ? "lab" : "inventory");
                return;
            }

            OfferBooster(kind);
        }

        public void Dispose() => _context.State.AttemptStarted -= OnAttemptStarted;

        private void OnAttemptStarted() => _extraGlasses = 0;

        private void OfferBooster(BoosterKind kind)
        {
            int price = Profile.Rules.PriceOf(kind);
            var actions = new List<PopupAction>();
            if (_ads.Offer(AdPlacements.FreeBooster))
            {
                actions.Add(new PopupAction("Watch ad: free", UiStyle.AdBlue,
                    () => _ads.Watch(AdPlacements.FreeBooster, () => Use(kind, "rewarded")), IconKind.Play));
            }

            actions.Add(new PopupAction($"Buy for {price}", UiStyle.Primary, () =>
            {
                if (Profile.TryBuyBooster(kind))
                {
                    Profile.Boosters.TryConsume(kind);
                    Use(kind, "coins");
                }
                else
                {
                    _context.Navigator.OpenShop("booster");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Not now", UiStyle.Muted, () =>
            {
                _context.Ui.Popup.Close();
                _context.Navigator.ReturnToSessionState();
            }));
            _context.Ui.Popup.Open(FlowLabels.BoosterName(kind), FlowLabels.BoosterDescription(kind), actions,
                new[] { FlowLabels.BoosterIcon(kind) }, 1, UiStyle.Ink);
        }

        private bool CanUse(BoosterKind kind, out string reason)
        {
            reason = null;
            switch (kind)
            {
                case BoosterKind.Undo when !State.Session.CanUndo:
                    reason = "Nothing to undo yet";
                    return false;
                case BoosterKind.ExtraGlass when _extraGlasses >= MaxExtraGlasses:
                    reason = "No room for another glass";
                    return false;
                case BoosterKind.Hint when State.Session.IsOver:
                    reason = "Undo first, then ask for a hint";
                    return false;
                default:
                    return true;
            }
        }

        private void Use(BoosterKind kind, string source)
        {
            _context.Ui.Popup.Close();
            if (!Apply(kind))
            {
                if (source != "rewarded")
                {
                    Profile.Boosters.Add(kind, 1); // refund only what was actually consumed
                }
            }
            else
            {
                State.BoostersUsed++;
                _meta.OnBoosterUsed();
                _context.Sound.Play(SoundId.Coin);
                _context.Analytics.Log(AnalyticsEvents.BoosterUsed, ("type", kind.ToString()), ("level", State.Level + 1),
                    ("source", source), ("moves_used", State.Session.MovesUsed));
            }

            Profile.Save();
            _context.Navigator.RefreshHud();
            _context.Navigator.SyncInput();
        }

        /// <summary>Applies the booster to the session; false when it changed nothing.</summary>
        private bool Apply(BoosterKind kind)
        {
            switch (kind)
            {
                case BoosterKind.Undo:
                    return State.Session.Undo();
                case BoosterKind.ExtraGlass:
                    State.Session.AddEmptyGlass();
                    _extraGlasses++;
                    return true;
                default:
                    HintResult hint = _board.Presenter.ShowHint();
                    if (hint == HintResult.NoSolution)
                    {
                        _context.Ui.Toast.Show("No way out from here. Try Undo.");
                    }
                    else if (hint == HintResult.TooComplex)
                    {
                        _context.Ui.Toast.Show("Too many paths to check. Make a move and ask again.");
                    }

                    return hint == HintResult.Shown;
            }
        }
    }
}
