using System;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Meta;
using Hourglass.Meta.Save;
using Hourglass.Services.Analytics;
using Hourglass.Services.Platform;
using Hourglass.UI.Screens;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The game's entry point: builds the flows once the screens exist, routes board and HUD input to them, ticks the
    /// hub and the developer panel, and is the <see cref="IFlowNavigator"/> through which the flows reach each other.
    /// It decides nothing itself; each rule lives in the flow named after it.
    /// </summary>
    public sealed class GameFlow : IStartable, ITickable, IDisposable, IFlowNavigator
    {
        private const float UiTickInterval = 0.5f;

        private readonly GameConfig _config;
        private readonly PlayerProfile _profile;
        private readonly ISaveStorage _storage;
        private readonly FlowAnalytics _analytics;
        private readonly DebuggableClock _clock;
        private readonly BoardRig _board;
        private readonly MonetizationServices _monetization;
        private readonly PresentationServices _presentation;
        private readonly PlayState _state = new PlayState();

        private UiRoot _ui;
        private SceneBackdrop _backdrop;
        private AdOffers _ads;
        private ShopFlow _shop;
        private LossFlow _loss;
        private SeasonFlow _season;
        private MetaHooks _meta;
        private LevelStage _stage;
        private SideModes _side;
        private HubFlow _hub;
        private HomeFlow _home;
        private TutorialGuide _tutorial;
        private BoosterFlow _boosters;
        private WinFlow _win;
        private LevelFlow _level;
        private DebugTools _debug;
        private float _nextUiTick;
        private bool _subscribed;

        public GameFlow(GameConfig config, PlayerProfile profile, ISaveStorage storage, IAnalytics analytics,
            DebuggableClock clock, BoardRig board, MonetizationServices monetization, PresentationServices presentation)
        {
            _config = config;
            _profile = profile;
            _storage = storage;
            _analytics = new FlowAnalytics(analytics);
            _clock = clock;
            _board = board;
            _monetization = monetization;
            _presentation = presentation;
        }

        public void Start()
        {
            _profile.BeginSession();
            _monetization.Interstitials.NoAds = _profile.NoAds;
            _ui = new UiRoot(_presentation.Kit);
            Compose();
            _backdrop.Create();
            _backdrop.Fit();
            Subscribe();
            _debug.Build();
            _ui.Map.Build(_config.Levels.Count);
            _analytics.Log(AnalyticsEvents.SessionStart, ("session", _profile.SessionCount), ("first_session", _profile.IsFirstSession),
                ("coins", _profile.Wallet.Coins), ("highest_level", _profile.Progress.HighestUnlocked + 1), ("no_ads", _profile.NoAds));
            if (_profile.IsFirstSession && _profile.Progress.HighestUnlocked == 0)
            {
                _level.StartLevel(0); // first-time players go straight into play: shortest path to the core loop
            }
            else
            {
                _hub.Show(HubTab.Home, true);
            }

            ReportSaveRecovery();
        }

        public void Tick()
        {
            _debug.CountFrame();
            _board.Presenter.Tick(); // a hint search spread over frames
            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
            {
                _ui.Debug.Toggle(); // the developer panel on desktop, also inside a level
            }

            if (_backdrop.Resized)
            {
                OnResized();
            }

            if (Time.unscaledTime < _nextUiTick)
            {
                return;
            }

            _nextUiTick = Time.unscaledTime + UiTickInterval;
            _hub.Tick();
            if (_ui.Debug.IsOpen)
            {
                _debug.Refresh();
            }
        }

        /// <summary>Null-safe: a Start that never ran, or threw half way, must not hide its error behind another one.</summary>
        public void Dispose()
        {
            if (_subscribed)
            {
                Unsubscribe();
            }

            _backdrop?.Dispose();
            _win?.Dispose();
            _home?.Dispose();
            _loss?.Dispose();
            _boosters?.Dispose();
            _hub?.Dispose();
            _season?.Dispose();
            _ads?.Dispose();
            _debug?.Dispose();
        }

        void IFlowNavigator.ShowHome() => _hub.Show(HubTab.Home, true);

        void IFlowNavigator.ShowHub(HubTab tab, bool allowOffer) => _hub.Show(tab, allowOffer);

        void IFlowNavigator.StartLevel(int level) => _level.StartLevel(level);

        void IFlowNavigator.EndSession() => _level.EndSession();

        void IFlowNavigator.ReturnToSessionState() => _level.ReturnToSessionState();

        void IFlowNavigator.RefreshHud() => _stage.RefreshHud();

        void IFlowNavigator.RefreshHub(bool cards) => _hub.Refresh(cards);

        void IFlowNavigator.SyncInput() => _board.Input.Enabled = _state.AcceptsInput;

        void IFlowNavigator.UpdateTutorial() => _tutorial.Update();

        void IFlowNavigator.OpenShop(string source) => _shop.OpenShop(source);

        void IFlowNavigator.OpenSeason(string source) => _season.Open(source);

        /// <summary>The meta side: ads, lives, shop, season, the hub and its cards. Order follows the dependencies.</summary>
        private void Compose()
        {
            var context = new FlowContext(_config, _profile, _ui, _presentation.Sound, _presentation.Haptics, _analytics,
                _state, this);
            _backdrop = new SceneBackdrop(_config, _presentation.Sprites, _board.Camera, _board.View);
            _ads = new AdOffers(context, _monetization.Ads, _monetization.AdsDebug, _monetization.Interstitials, _clock);
            var lives = new LivesFlow(context, _ads);
            var store = new StorePurchases(context, _monetization.Iap, _monetization.Fulfiller, _monetization.Interstitials);
            _shop = new ShopFlow(context, store, _ads);
            _season = new SeasonFlow(context, store);
            _meta = new MetaHooks(context, _season);
            _stage = new LevelStage(context, _board);
            _side = new SideModes(context, _board, _stage, _meta, _season);
            var shopCards = new ShopCards(context, _shop, store, _ads);
            var eventCards = new EventCards(context, _season, _side);
            _home = new HomeFlow(context, NewCoinFlight());
            _hub = new HubFlow(context, _ads, _shop, shopCards, eventCards, _meta, _home, lives);
            ComposeLevel(context, lives);
        }

        /// <summary>The level side: tutorial, boosters, win and loss, the attempt itself, and the developer panel.</summary>
        private void ComposeLevel(FlowContext context, LivesFlow lives)
        {
            _tutorial = new TutorialGuide(context, _board);
            _boosters = new BoosterFlow(context, _board, _ads, _meta);
            _win = new WinFlow(context, _board, NewCoinFlight(), _ads, _monetization.Interstitials, _meta);
            _loss = new LossFlow(context, _ads, _boosters, _meta);
            _level = new LevelFlow(context, _board, _stage, _win, _loss, _side, lives, _tutorial);
            _debug = new DebugTools(context, _storage, _clock, _monetization, _board, _level, _side);
        }

        /// <summary>A save that had to be recovered is logged and told to the player, never passed over in silence.</summary>
        private void ReportSaveRecovery()
        {
            string outcome;
            string message;
            switch (_storage.LastLoad)
            {
                case SaveLoadOutcome.Backup:
                    outcome = "backup";
                    message = "Your last save was damaged. Progress restored from the one before.";
                    break;
                case SaveLoadOutcome.Unreadable:
                    outcome = "unreadable";
                    message = "Your saved progress could not be read. Starting fresh.";
                    break;
                case SaveLoadOutcome.NewerVersion:
                    outcome = "newer_version"; // a rollback, not damage: kept apart so it does not look like a write bug
                    message = "This save is from a newer version of the game. It is kept and comes back after an update.";
                    break;
                case SaveLoadOutcome.HeldRestored:
                    outcome = "held_restored"; // the cost of a rollback: what the older build saved was replaced
                    message = "Your progress from the newer version is back.";
                    break;
                default:
                    return;
            }

            _analytics.Log(AnalyticsEvents.SaveRecovered, ("outcome", outcome));
            _ui.Toast.Show(message);
        }

        /// <summary>One per owner, so cancelling the win's coins never stops the chest's.</summary>
        private CoinFlight NewCoinFlight() => new CoinFlight(_presentation.Kit, _ui, _presentation.Sound);

        private void OnResized()
        {
            _backdrop.Fit();
            if (_state.Session == null)
            {
                return;
            }

            // Never destroy glasses mid-animation (mobile URL bars resize the canvas during play): the running
            // sequence would be killed and the turn would never finish.
            if (_board.Presenter.IsBusy)
            {
                _state.RebuildPending = true;
                return;
            }

            _board.Presenter.Rebuild();
            _tutorial.Update(); // the hand points at glass positions, which just moved
        }

        private void Subscribe()
        {
            _board.Presenter.TurnFinished += _level.OnTurnFinished;
            _board.Presenter.SelectionChanged += OnSelectionChanged;
            _board.Presenter.MoveMade += OnMoveMade;
            _ui.Hud.HomeClicked += _level.OnHome;
            _ui.Hud.RestartClicked += _level.OnRestart;
            _ui.Hud.CoinsClicked += OnHudCoins;
            _ui.Hud.BoosterClicked += _boosters.OnBooster;
            _profile.Wallet.CoinsChanged += OnCoinsChanged;
            _state.AttemptStarted += _home.Cancel; // campaign, lab and daily starts all leave the hub
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            _board.Presenter.TurnFinished -= _level.OnTurnFinished;
            _board.Presenter.SelectionChanged -= OnSelectionChanged;
            _board.Presenter.MoveMade -= OnMoveMade;
            _ui.Hud.HomeClicked -= _level.OnHome;
            _ui.Hud.RestartClicked -= _level.OnRestart;
            _ui.Hud.CoinsClicked -= OnHudCoins;
            _ui.Hud.BoosterClicked -= _boosters.OnBooster;
            _profile.Wallet.CoinsChanged -= OnCoinsChanged;
            _state.AttemptStarted -= _home.Cancel;
        }

        private void OnHudCoins() => _shop.OpenShop("hud");

        private void OnCoinsChanged(int coins) => _stage.RefreshHud();

        private void OnMoveMade(MoveOutcome outcome)
        {
            _ui.Tutorial.Hide();
            _meta.OnMove(outcome);
        }

        private void OnSelectionChanged(int glass)
        {
            if (!_board.Presenter.IsBusy)
            {
                _tutorial.Update();
            }
        }
    }
}
