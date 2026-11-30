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
        private const string SourceInventory = "inventory";
        private const string SourceCoins = "coins";

        private readonly FlowContext _context;
        private readonly BoardRig _board;
        private readonly AdOffers _ads;
        private readonly MetaHooks _meta;
        private int _extraGlasses;
        private string _pendingHintSource; // set while an off-path hint search runs over the next frames

        public BoosterFlow(FlowContext context, BoardRig board, AdOffers ads, MetaHooks meta)
        {
            _context = context;
            _board = board;
            _ads = ads;
            _meta = meta;
            _context.State.AttemptStarted += OnAttemptStarted;
            _board.Presenter.HintFinished += OnHintFinished;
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

                Use(kind, inLab ? "lab" : SourceInventory);
                return;
            }

            OfferBooster(kind);
        }

        public void Dispose()
        {
            _context.State.AttemptStarted -= OnAttemptStarted;
            _board.Presenter.HintFinished -= OnHintFinished;
        }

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
                    Use(kind, SourceCoins);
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
                case BoosterKind.Hint when _board.Presenter.IsSearchingHint:
                    reason = "Still looking for a move";
                    return false;
                default:
                    return true;
            }
        }

        private void Use(BoosterKind kind, string source)
        {
            _context.Ui.Popup.Close();
            if (kind == BoosterKind.Hint)
            {
                RequestHint(source);
                return;
            }

            Finish(kind, source, Apply(kind));
        }

        /// <summary>Counts a booster that worked, or refunds one that changed nothing; then saves and refreshes.</summary>
        private void Finish(BoosterKind kind, string source, bool applied)
        {
            if (!applied)
            {
                // Refund only what was actually taken: an ad booster or a free lab booster cost nothing.
                if (source == SourceInventory || source == SourceCoins)
                {
                    Profile.Boosters.Add(kind, 1);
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

        /// <summary>Applies Undo or Extra Glass to the session; false when it changed nothing.</summary>
        private bool Apply(BoosterKind kind)
        {
            if (kind == BoosterKind.Undo)
            {
                return State.Session.Undo();
            }

            State.Session.AddEmptyGlass();
            _extraGlasses++;
            return true;
        }

        /// <summary>A hint on the stored solution shows at once; off it, the search answers a few frames later.</summary>
        private void RequestHint(string source)
        {
            HintResult result = _board.Presenter.ShowHint();
            if (result == HintResult.Searching)
            {
                _pendingHintSource = source;
                _context.Ui.Toast.Show("Looking for the best move...");
                return;
            }

            Finish(BoosterKind.Hint, source, Reported(result));
        }

        private void OnHintFinished(HintResult result)
        {
            if (_pendingHintSource == null)
            {
                return;
            }

            string source = _pendingHintSource;
            _pendingHintSource = null;
            Finish(BoosterKind.Hint, source, Reported(result));
        }

        /// <summary>Tells the player why a hint did not show; true when it did.</summary>
        private bool Reported(HintResult result)
        {
            if (result == HintResult.NoSolution)
            {
                _context.Ui.Toast.Show("No way out from here. Try Undo.");
            }
            else if (result == HintResult.TooComplex)
            {
                _context.Ui.Toast.Show("Too many paths to check. Make a move and ask again.");
            }
            else if (result == HintResult.Cancelled && _board.Presenter.IsBound) // not when the level is being left
            {
                _context.Ui.Toast.Show("The board changed before the hint was ready.");
            }

            return result == HintResult.Shown;
        }
    }
}
