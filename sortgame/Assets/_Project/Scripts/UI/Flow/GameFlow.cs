using System;
using System.Collections.Generic;
using System.Text;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Input;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Ads;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Save;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VContainer.Unity;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The game's state machine: hub → level → win/fail → next. Owns the moments where meta, monetization and
    /// analytics touch the core loop (continues, boosters, lives, interstitials, shop).
    /// </summary>
    public sealed partial class GameFlow : IStartable, ITickable, IDisposable
    {
        private const float TopInsetReference = 330f; // below the HUD's counter row (centre -232, sockets 120 high) + a margin
        private const float BottomInsetReference = 330f; // above the booster tiles (HudView: centre 178, height 250) and their badges
        private const float SideMargin = 0.25f;
        private const float BaseOrthoSize = 9.6f;
        private const float MinWorldWidth = 10.8f;
        private const float WinPopupDelay = 0.9f;
        private const int MaxExtraGlasses = 2;
        private const int TutorialLevels = 2;

        private readonly GameConfig _config;
        private readonly PlayerProfile _profile;
        private readonly ISaveStorage _storage;
        private readonly InterstitialPolicy _interstitials;
        private readonly FakeAds _ads;
        private readonly FakeIap _iap;
        private readonly PurchaseFulfiller _fulfiller;
        private readonly IAnalytics _analytics;
        private readonly ISoundService _sound;
        private readonly IHaptics _haptics;
        private readonly DebuggableClock _clock;
        private readonly BoardView _board;
        private readonly BoardPresenter _presenter;
        private readonly PointerInput _input;
        private readonly Camera _camera;
        private readonly UiKit _kit;
        private readonly SpriteFactory _sprites;
        private readonly Dictionary<int, int> _attempts = new Dictionary<int, int>();

        private UiRoot _ui;
        private GameSession _session;
        private int _level = -1;

        /// <summary>Index into the Density lab catalog while a lab level runs (spec 08), otherwise -1.</summary>
        private int _lab = -1;
        private float _levelStartTime;
        private int _boostersUsed;
        private int _continues;
        private int _paidContinues;
        private int _extraGlasses;
        private float _nextUiTick;
        private Vector2Int _screenSize;
        private bool _adShowing;
        private bool _purchasing;
        private bool _rebuildPending;
        private Tween _winDelay;
        private int _lastWinStars;
        private int _lastWinReward;

        public GameFlow(GameConfig config, PlayerProfile profile, ISaveStorage storage, InterstitialPolicy interstitials,
            FakeAds ads, FakeIap iap, PurchaseFulfiller fulfiller, IAnalytics analytics, ISoundService sound,
            IHaptics haptics, DebuggableClock clock, BoardView board, BoardPresenter presenter, PointerInput input,
            Camera camera, UiKit kit, SpriteFactory sprites)
        {
            _config = config;
            _profile = profile;
            _storage = storage;
            _interstitials = interstitials;
            _ads = ads;
            _iap = iap;
            _fulfiller = fulfiller;
            _analytics = analytics;
            _sound = sound;
            _haptics = haptics;
            _clock = clock;
            _board = board;
            _presenter = presenter;
            _input = input;
            _camera = camera;
            _kit = kit;
            _sprites = sprites;
        }

        private int LevelCount => _config.Levels.Count;

        public void Start()
        {
            _profile.BeginSession();
            _interstitials.NoAds = _profile.NoAds;
            _ui = new UiRoot(_kit);
            CreateBackground();
            FitCameraAndBoard();
            Subscribe();
            BuildDebugPanel();
            _ui.Map.Build(LevelCount);

            Log(AnalyticsEvents.SessionStart, ("session", _profile.SessionCount), ("first_session", _profile.IsFirstSession),
                ("coins", _profile.Wallet.Coins), ("highest_level", _profile.Progress.HighestUnlocked + 1), ("no_ads", _profile.NoAds));

            if (_profile.IsFirstSession && _profile.Progress.HighestUnlocked == 0)
            {
                StartLevel(0); // first-time players go straight into play: shortest path to the core loop
            }
            else
            {
                ShowHome();
            }
        }

        public void Tick()
        {
            CountFrame();
            if (Keyboard.current != null && Keyboard.current.backquoteKey.wasPressedThisFrame)
            {
                _ui.Debug.Toggle(); // the developer panel on desktop, also inside a level
            }

            if (Screen.width != _screenSize.x || Screen.height != _screenSize.y)
            {
                FitCameraAndBoard();
                if (_session != null)
                {
                    // Never destroy glasses mid-animation (mobile URL bars resize the canvas during play):
                    // the running sequence would be killed and the turn would never finish.
                    if (_presenter.IsBusy)
                    {
                        _rebuildPending = true;
                    }
                    else
                    {
                        _presenter.Rebuild();
                        UpdateTutorial(); // the hand points at glass positions, which just moved
                    }
                }
            }

            if (Time.unscaledTime < _nextUiTick)
            {
                return;
            }

            _nextUiTick = Time.unscaledTime + 0.5f;
            TickHub();
            if (_ui.Debug.IsOpen)
            {
                RefreshDebug();
            }
        }

        // ------------------------------------------------------------------ map

        /// <summary>
        /// Plays a Density spike level (spec 08) outside the progression: no lives, stars, rewards, coins or ads;
        /// boosters are free (D20). Reached from the DEV panel.
        /// </summary>
        private void StartLabLevel(int index)
        {
            LevelCatalog lab = _config.LabLevels;
            if (lab == null || lab.Count == 0)
            {
                _ui.Toast.Show("No lab levels: run Hourglass > Levels > Generate Lab Levels");
                return;
            }

            _ui.Popup.Close();
            EndSession();
            int wrapped = ((index % lab.Count) + lab.Count) % lab.Count;
            LevelEntry entry = lab.Get(wrapped);
            _session = new GameSession(entry.ToSpec());
            _level = -1;
            _lab = wrapped;
            _boostersUsed = 0;
            _continues = 0;
            _paidContinues = 0;
            _extraGlasses = 0;
            HideMenus();
            _ui.Hud.ResetCounters();
            _ui.Hud.SetTitle($"Lab {wrapped + 1}: density");
            _presenter.Bind(_session);
            _presenter.SetSolution(entry.SolutionMoves());
            RefreshHud();
            _ui.Hud.Show(true);
            SyncInput();
            Log("lab_level_start", ("lab", wrapped + 1), ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit));
        }

        private void ShowLabResult(bool celebrate)
        {
            int lab = _lab;
            LevelEntry entry = _config.LabLevels.Get(lab);
            bool won = _session.State == SessionState.Won;
            if (celebrate && won)
            {
                _sound.Play(SoundId.Win);
                _board.CelebrateAll(_session.Board);
            }

            Log("lab_level_end", ("lab", lab + 1), ("won", won), ("moves_used", _session.MovesUsed), ("min_moves", entry.MinMoves));
            string body = won
                ? $"{_session.MovesUsed} moves, the shortest is {entry.MinMoves}."
                : "Water slides under oil, oil always floats.";
            _ui.Popup.Open(won ? "Lab level solved" : "No way forward", body, new List<PopupAction>
            {
                new PopupAction(won ? "Next lab" : "Retry", UiStyle.Primary,
                    () => StartLabLevel(won ? lab + 1 : lab), won ? IconKind.Play : IconKind.Retry),
                new PopupAction("Home", UiStyle.Muted, ShowHome, IconKind.Close)
            });
        }

        private void OnMapLevel(int level)
        {
            if (_profile.Progress.IsUnlocked(level))
            {
                _sound.Play(SoundId.Tap);
                StartLevel(level);
            }
        }

        // ------------------------------------------------------------------ level

        private void StartLevel(int level)
        {
            _ui.Popup.Close();
            if (_profile.Lives.Lives <= 0)
            {
                Log(AnalyticsEvents.LivesEmpty, ("source", "level_start"), ("level", level + 1));
                ShowHub(HubTab.Home, allowOffer: false); // the previous attempt must not stay playable behind the popup
                ShowOutOfLives();
                return;
            }

            EndSession();
            _level = level;
            LevelEntry entry = _config.Levels.Get(level);
            _session = new GameSession(entry.ToSpec());
            _attempts.TryGetValue(level, out int attempt);
            _attempts[level] = ++attempt;
            _levelStartTime = Time.realtimeSinceStartup;
            _boostersUsed = 0;
            _continues = 0;
            _paidContinues = 0;
            _extraGlasses = 0;

            HideMenus();
            _ui.Hud.ResetCounters();
            _ui.Hud.SetLevel(level + 1);
            _presenter.Bind(_session);
            _presenter.SetSolution(entry.SolutionMoves());
            RefreshHud();
            _ui.Hud.Show(true);
            SyncInput();

            Log(AnalyticsEvents.LevelStart, ("level", level + 1), ("attempt", attempt), ("lives", _profile.Lives.Lives),
                ("coins", _profile.Wallet.Coins), ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit),
                ("flips", entry.Flips), ("glasses", _session.Board.GlassCount));
            UpdateTutorial();
        }

        private void EndSession()
        {
            _lab = -1;
            _daily = false;
            if (_winDelay.isAlive)
            {
                _winDelay.Stop();
            }

            _ui?.Tutorial.Hide();
            _presenter.Unbind();
            _session = null;
            _rebuildPending = false;
            _coinRollPending = false; // never leave the counter frozen if the player moves on before coins land
            Time.timeScale = 1f;      // DEV "Board speed" must not follow the player out of the level
        }

        /// <summary>The single place that decides whether board taps are accepted.</summary>
        private void SyncInput() => _input.Enabled = _session != null && !_session.IsOver && !_adShowing && !_purchasing;

        /// <summary>
        /// After a side popup (shop, booster offer, failed ad) closes, show the offers of the state the level is
        /// in again, so an out-of-moves or won board never ends up without a way forward.
        /// </summary>
        private void ReturnToSessionState()
        {
            if (_session == null)
            {
                return;
            }

            if (InSideMode && _session.State != SessionState.Playing)
            {
                ShowSideResult(celebrate: false);
                return;
            }

            switch (_session.State)
            {
                case SessionState.OutOfMoves:
                    ShowOutOfMoves();
                    break;
                case SessionState.Stuck:
                    ShowStuck();
                    break;
                case SessionState.Won:
                    ShowWinPopup(_level, _lastWinStars, _lastWinReward);
                    break;
                default:
                    SyncInput();
                    break;
            }
        }

        private void OnTurnFinished()
        {
            if (_session == null)
            {
                return;
            }

            if (_rebuildPending)
            {
                _rebuildPending = false;
                _presenter.Rebuild();
            }

            RefreshHud();
            SyncInput();
            if (InSideMode && _session.State != SessionState.Playing)
            {
                ShowSideResult(celebrate: true);
                return;
            }

            switch (_session.State)
            {
                case SessionState.Won:
                    OnWin();
                    break;
                case SessionState.OutOfMoves:
                case SessionState.Stuck:
                    // Feedback only when the loss happens, not each time the popup is re-presented.
                    _sound.Play(SoundId.Fail);
                    _haptics.Play(HapticKind.Failure);
                    if (_session.State == SessionState.OutOfMoves)
                    {
                        ShowOutOfMoves();
                    }
                    else
                    {
                        ShowStuck();
                    }

                    break;
                default:
                    UpdateTutorial();
                    break;
            }
        }

        private void OnWin()
        {
            _ui.Tutorial.Hide();
            SyncInput();
            LevelEntry entry = _config.Levels.Get(_level);
            int stars = _profile.Progress.Complete(_level, _session.MovesUsed, entry.MinMoves, entry.MoveLimit);
            EconomyRules rules = _profile.Rules;
            int reward = rules.LevelRewardBase + rules.LevelRewardPerStar * (stars - 1);
            _lastWinStars = stars;
            _lastWinReward = reward;
            _coinsBeforeReward = _profile.Wallet.Coins;
            _coinRollPending = true; // the HUD counter rolls up when the reward coins land, not instantly
            _profile.Wallet.Add(reward);
            if (_level == 0)
            {
                _profile.TutorialSeen = true;
            }

            HubOnWin(stars);
            _profile.Save();
            _interstitials.RecordCompletion();
            Log(AnalyticsEvents.LevelComplete, ("level", _level + 1), ("moves_used", _session.MovesUsed),
                ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit), ("stars", stars),
                ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - _levelStartTime)),
                ("boosters_used", _boostersUsed), ("continues", _continues), ("reward", reward),
                ("flips_used", _session.Level.Flips - _session.FlipsLeft));

            _sound.Play(SoundId.Win);
            _haptics.Play(HapticKind.Success);
            _board.CelebrateAll(_session.Board);
            int completed = _level;
            _winDelay = Tween.Delay(WinPopupDelay, () =>
            {
                ShowWinPopup(completed, stars, reward);
                PlayRewardFeedback(stars, reward);
            });
        }

        /// <summary>Stars "stamp" in with rising chimes, then reward coins fly into the HUD counter.</summary>
        private void PlayRewardFeedback(int stars, int reward)
        {
            for (int i = 0; i < stars; i++)
            {
                float pitch = 1f + i * 0.15f;
                Tween.Delay(_sound, StarStampDelay + i * StarStampStep, sound => sound.Play(SoundId.Star, pitch));
            }

            float flyStart = StarStampDelay + stars * StarStampStep;
            Vector3 from = _ui.Canvas.transform.position + Vector3.down * Screen.height * 0.06f;
            FlyCoins(from, _ui.Hud.CoinsTarget, Mathf.Clamp(reward / 4, 3, 8), flyStart, () =>
            {
                _coinRollPending = false;
                _ui.Hud.RollCoins(_coinsBeforeReward, _profile.Wallet.Coins, 0.4f);
            });
        }

        /// <summary>Coins pop up around a point and fly into a counter, a clink each; the last one calls back.</summary>
        private void FlyCoins(Vector3 from, RectTransform target, int count, float start, Action onLast)
        {
            for (int i = 0; i < count; i++)
            {
                Image coin = _kit.Icon(_ui.Canvas.transform, IconKind.Coin, UiStyle.Gold, 72f);
                Transform t = coin.transform;
                t.position = from + (Vector3)(UnityEngine.Random.insideUnitCircle * Screen.width * 0.06f);
                t.localScale = Vector3.zero;
                float delay = start + i * 0.05f;
                bool last = i == count - 1;
                Sequence.Create()
                    .ChainDelay(delay)
                    .Chain(Tween.Scale(t, Vector3.one, 0.15f, Ease.OutBack))
                    .Chain(Tween.Position(t, target.position, 0.45f, Ease.InCubic))
                    .ChainCallback(() =>
                    {
                        _sound.Play(SoundId.Coin, 1f + UnityEngine.Random.Range(-0.05f, 0.1f));
                        if (last)
                        {
                            onLast?.Invoke();
                        }

                        UnityEngine.Object.Destroy(t.gameObject);
                    });
            }
        }

        private const float StarStampDelay = 0.2f;
        private const float StarStampStep = 0.15f;
        private int _coinsBeforeReward;
        private bool _coinRollPending;

        private void ShowWinPopup(int completed, int stars, int reward)
        {
            if (_winDelay.isAlive)
            {
                _winDelay.Stop(); // shown early (e.g. back from the shop): the pending delayed show must not repeat it
            }

            var actions = new List<PopupAction>
            {
                new PopupAction(completed < TutorialLevels ? "Next level" : completed + 1 < LevelCount ? "Continue" : "Home",
                    UiStyle.Primary, () => ProceedAfterWin(completed), IconKind.Play)
            };
            if (completed >= TutorialLevels + 1 && OfferRewarded(AdPlacements.DoubleReward))
            {
                actions.Add(new PopupAction($"Double it  +{reward}", UiStyle.AdBlue, () =>
                    WatchRewarded(AdPlacements.DoubleReward, () =>
                    {
                        _profile.Wallet.Add(reward);
                        _profile.Save();
                        _sound.Play(SoundId.Coin);
                        _ui.Toast.Show($"+{reward} coins");
                        ProceedAfterWin(completed);
                    }), IconKind.Play));
            }

            _ui.Popup.Open($"Level {completed + 1} complete!", $"+{reward} coins\n+{_lastSeasonPoints} season points", actions,
                new[] { IconKind.Star, IconKind.Star, IconKind.Star }, stars);
        }

        private void ProceedAfterWin(int completed)
        {
            _ui.Popup.Close();
            Action next = () =>
            {
                if (completed >= TutorialLevels && completed + 1 < LevelCount)
                {
                    // Home after every win past the tutorial: the won layer pours into the chapter's bottle there,
                    // and the next level is one tap on the pulsing Level button.
                    ShowHome();
                }
                else if (completed + 1 < LevelCount)
                {
                    StartLevel(completed + 1);
                }
                else
                {
                    ShowHome();
                    _ui.Toast.Show("You finished every level!");
                }
            };

            DateTime now = _clock.UtcNow;
            if (_interstitials.ShouldShow(completed, now, _continues > 0) && _ads.IsInterstitialReady)
            {
                Log(AnalyticsEvents.InterstitialShown, ("placement", AdPlacements.LevelEnd), ("level", completed + 1));
                _ads.ShowInterstitial(AdPlacements.LevelEnd, () =>
                {
                    _interstitials.RecordAdShown(_clock.UtcNow, wasInterstitial: true);
                    next();
                });
            }
            else
            {
                next();
            }
        }

        private void ShowOutOfMoves()
        {
            _ui.Tutorial.Hide();
            EconomyRules rules = _profile.Rules;
            var actions = new List<PopupAction>();
            if (OfferRewarded(AdPlacements.ContinueMoves))
            {
                actions.Add(new PopupAction($"Watch ad: +{rules.ContinueMoves} moves", UiStyle.AdBlue,
                    () => WatchRewarded(AdPlacements.ContinueMoves, () => Continue("rewarded")), IconKind.Play));
            }

            // Each further paid continue in the same attempt costs more, so coins cannot flatten the curve.
            int price = rules.ContinuePrice * (1 + _paidContinues);
            actions.Add(new PopupAction($"+{rules.ContinueMoves} moves for {price}", UiStyle.Primary, () =>
            {
                if (_profile.Wallet.TrySpend(price))
                {
                    _paidContinues++;
                    _profile.Save();
                    Continue("coins");
                }
                else
                {
                    OpenShop("continue");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Give up", UiStyle.Muted, () => FailLevel("out_of_moves", ShowHome)));
            _ui.Popup.Open("Out of moves", "So close! Keep pouring?", actions);
        }

        private void Continue(string source)
        {
            _ui.Popup.Close();
            _continues++;
            _session.AddMoves(_profile.Rules.ContinueMoves);
            RefreshHud();
            SyncInput();
            _ui.Toast.Show($"+{_profile.Rules.ContinueMoves} moves");
            UpdateTutorial();
        }

        private void ShowStuck()
        {
            _ui.Tutorial.Hide();
            var actions = new List<PopupAction>
            {
                new PopupAction("Undo last move", UiStyle.Primary, () =>
                {
                    _ui.Popup.Close();
                    OnBooster(BoosterKind.Undo);
                }, IconKind.Undo),
                new PopupAction("Extra glass", UiStyle.Secondary, () =>
                {
                    _ui.Popup.Close();
                    OnBooster(BoosterKind.ExtraGlass);
                }, IconKind.Plus),
                new PopupAction("Retry", UiStyle.Muted, () => FailLevel("stuck", () => StartLevel(_level)), IconKind.Retry)
            };
            _ui.Popup.Open("No moves left", "Every pour is blocked.", actions);
        }

        /// <summary>Ends the attempt as a loss: costs a life (only if the player actually played).</summary>
        private void FailLevel(string reason, Action then)
        {
            _ui.Popup.Close();
            if (_session != null && _session.State == SessionState.Won)
            {
                then?.Invoke(); // a won level can never be failed
                return;
            }

            if (_session != null && _level >= 0)
            {
                LevelEntry entry = _config.Levels.Get(_level);
                bool played = _session.MovesUsed > 0;
                if (played)
                {
                    _profile.Lives.TrySpend();
                    HubOnLoss();
                    _profile.Save();
                }

                Log(AnalyticsEvents.LevelFail, ("level", _level + 1), ("reason", reason), ("moves_used", _session.MovesUsed),
                    ("min_moves", entry.MinMoves), ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - _levelStartTime)),
                    ("boosters_used", _boostersUsed), ("continues", _continues), ("life_spent", played),
                    ("flips_used", _session.Level.Flips - _session.FlipsLeft),
                    ("lives_left", _profile.Lives.Lives));
                if (played && _profile.Lives.Lives == 0)
                {
                    Log(AnalyticsEvents.LivesEmpty, ("source", "level_fail"), ("level", _level + 1));
                }
            }

            then?.Invoke();
        }

        private void OnHome()
        {
            if (_session == null || _presenter.IsBusy)
            {
                return;
            }

            if (InSideMode)
            {
                ShowHome(); // lab and daily levels cost nothing
                return;
            }

            if (_session.State == SessionState.Won)
            {
                ShowHome(); // leaving a won level is free
                return;
            }

            if (_session.MovesUsed == 0)
            {
                FailLevel("quit", ShowHome); // logged as a quit, but no life is spent: nothing was played
                return;
            }

            _ui.Popup.Open("Leave level?", "You will lose a life.", new List<PopupAction>
            {
                new PopupAction("Keep playing", UiStyle.Primary, () => _ui.Popup.Close(), IconKind.Play),
                new PopupAction("Leave", UiStyle.Accent, () => FailLevel("quit", ShowHome), IconKind.Close)
            });
        }

        private void OnRestart()
        {
            if (_session == null || _presenter.IsBusy)
            {
                return;
            }

            if (_lab >= 0)
            {
                StartLabLevel(_lab);
                return;
            }

            if (_daily)
            {
                StartDailyLevel(); // the daily level costs no lives
                return;
            }

            if (_session.MovesUsed == 0)
            {
                return;
            }

            if (_session.State == SessionState.Won)
            {
                StartLevel(_level); // replaying a won level costs nothing
                return;
            }

            _ui.Popup.Open("Restart level?", "You will lose a life.", new List<PopupAction>
            {
                new PopupAction("Keep playing", UiStyle.Primary, () => _ui.Popup.Close(), IconKind.Play),
                new PopupAction("Restart", UiStyle.Accent, () => FailLevel("restart", () => StartLevel(_level)), IconKind.Retry)
            });
        }

        // ------------------------------------------------------------------ boosters

        private void OnBooster(BoosterKind kind)
        {
            if (_session == null || _presenter.IsBusy || _session.State == SessionState.Won)
            {
                return;
            }

            if (!CanUseBooster(kind, out string reason))
            {
                _sound.Play(SoundId.Error);
                _ui.Toast.Show(reason);
                ReturnToSessionState(); // e.g. "Extra glass" tapped on the Stuck popup at the cap
                return;
            }

            if (_profile.Boosters.Count(kind) > 0 || _lab >= 0)
            {
                if (_lab < 0)
                {
                    _profile.Boosters.TryConsume(kind);
                }

                UseBooster(kind, _lab >= 0 ? "lab" : "inventory"); // lab boosters are free and touch no economy (D20)
                return;
            }

            int price = _profile.Rules.PriceOf(kind);
            var actions = new List<PopupAction>();
            if (OfferRewarded(AdPlacements.FreeBooster))
            {
                actions.Add(new PopupAction("Watch ad: free", UiStyle.AdBlue,
                    () => WatchRewarded(AdPlacements.FreeBooster, () => UseBooster(kind, "rewarded")), IconKind.Play));
            }

            actions.Add(new PopupAction($"Buy for {price}", UiStyle.Primary, () =>
            {
                if (_profile.TryBuyBooster(kind))
                {
                    _profile.Boosters.TryConsume(kind);
                    UseBooster(kind, "coins");
                }
                else
                {
                    OpenShop("booster");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Not now", UiStyle.Muted, () =>
            {
                _ui.Popup.Close();
                ReturnToSessionState();
            }));
            _ui.Popup.Open(BoosterName(kind), BoosterDescription(kind), actions, new[] { BoosterIcon(kind) }, 1, UiStyle.Ink);
        }

        private bool CanUseBooster(BoosterKind kind, out string reason)
        {
            reason = null;
            switch (kind)
            {
                case BoosterKind.Undo when !_session.CanUndo:
                    reason = "Nothing to undo yet";
                    return false;
                case BoosterKind.ExtraGlass when _extraGlasses >= MaxExtraGlasses:
                    reason = "No room for another glass";
                    return false;
                case BoosterKind.Hint when _session.IsOver:
                    reason = "Undo first, then ask for a hint";
                    return false;
                default:
                    return true;
            }
        }

        private void UseBooster(BoosterKind kind, string source)
        {
            _ui.Popup.Close();
            bool applied;
            switch (kind)
            {
                case BoosterKind.Undo:
                    applied = _session.Undo();
                    break;
                case BoosterKind.ExtraGlass:
                    _session.AddEmptyGlass();
                    _extraGlasses++;
                    applied = true;
                    break;
                default:
                    HintResult hint = _presenter.ShowHint();
                    applied = hint == HintResult.Shown;
                    if (hint == HintResult.NoSolution)
                    {
                        _ui.Toast.Show("No way out from here. Try Undo.");
                    }
                    else if (hint == HintResult.TooComplex)
                    {
                        _ui.Toast.Show("Too many paths to check. Make a move and ask again.");
                    }

                    break;
            }

            if (!applied)
            {
                if (source != "rewarded")
                {
                    _profile.Boosters.Add(kind, 1); // refund only what was actually consumed
                }
            }
            else
            {
                _boostersUsed++;
                HubOnBoosterUsed();
                _sound.Play(SoundId.Coin);
                Log(AnalyticsEvents.BoosterUsed, ("type", kind.ToString()), ("level", _level + 1), ("source", source),
                    ("moves_used", _session.MovesUsed));
            }

            _profile.Save();
            RefreshHud();
            SyncInput();
        }

        private static string BoosterName(BoosterKind kind) =>
            kind == BoosterKind.Undo ? "Undo" : kind == BoosterKind.ExtraGlass ? "Extra Glass" : "Hint";

        private static string BoosterDescription(BoosterKind kind) =>
            kind == BoosterKind.Undo ? "Take back your last move."
            : kind == BoosterKind.ExtraGlass ? "Adds an empty glass to this level."
            : "Shows the best next move.";

        private static IconKind BoosterIcon(BoosterKind kind) =>
            kind == BoosterKind.Undo ? IconKind.Undo : kind == BoosterKind.ExtraGlass ? IconKind.Plus : IconKind.Bulb;

        // ------------------------------------------------------------------ ads, lives, shop

        /// <summary>True when a rewarded offer can be shown; logs the impression of the offer.</summary>
        private bool OfferRewarded(string placement)
        {
            if (!_ads.IsRewardedReady)
            {
                return false;
            }

            Log(AnalyticsEvents.RewardedOfferShown, ("placement", placement), ("level", LevelForLog));
            return true;
        }

        private void WatchRewarded(string placement, Action onReward)
        {
            _ui.Popup.Close();
            Log(AnalyticsEvents.RewardedOfferAccepted, ("placement", placement), ("level", LevelForLog));
            if (!_ads.IsRewardedReady)
            {
                _ui.Toast.Show("No ad available right now.");
                ReturnToSessionState();
                return;
            }

            _ads.ShowRewarded(placement, rewarded =>
            {
                _interstitials.RecordAdShown(_clock.UtcNow, wasInterstitial: false);
                if (rewarded)
                {
                    onReward?.Invoke();
                }
                else
                {
                    _ui.Toast.Show("Ad closed early. No reward.");
                    ReturnToSessionState();
                }
            });
        }

        private void ShowOutOfLives()
        {
            EconomyRules rules = _profile.Rules;
            var actions = new List<PopupAction>();
            if (OfferRewarded(AdPlacements.RefillLives))
            {
                actions.Add(new PopupAction("Watch ad: refill", UiStyle.AdBlue,
                    () => WatchRewarded(AdPlacements.RefillLives, RefillLives), IconKind.Play));
            }

            actions.Add(new PopupAction($"Refill for {rules.RefillLivesPrice}", UiStyle.Primary, () =>
            {
                if (_profile.Wallet.TrySpend(rules.RefillLivesPrice))
                {
                    RefillLives();
                }
                else
                {
                    OpenShop("lives");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Wait", UiStyle.Muted, () =>
            {
                _ui.Popup.Close();
                ShowHome();
            }));
            _ui.Popup.Open("Out of lives", $"Next life in {UiKit.FormatTime(_profile.Lives.TimeToNextLife)}", actions,
                new[] { IconKind.Heart }, 0, UiStyle.Accent);
        }

        private void RefillLives()
        {
            _profile.Lives.RefillAll();
            _profile.Save();
            _ui.Popup.Close();
            _ui.Toast.Show("Lives refilled!");
            ShowHome();
        }

        private void OnLivesClicked()
        {
            if (_profile.Lives.IsFull)
            {
                _ui.Toast.Show("Lives are full");
                return;
            }

            ShowOutOfLives();
        }

        private void OpenShop(string source)
        {
            if (_session == null)
            {
                Log(AnalyticsEvents.ShopOpened, ("source", source), ("coins", _profile.Wallet.Coins));
                ShowHub(HubTab.Shop); // between levels the shop is a tab of the hub
                return;
            }

            Log(AnalyticsEvents.ShopOpened, ("source", source), ("coins", _profile.Wallet.Coins));
            var actions = new List<PopupAction>();
            foreach (IapProduct product in _iap.Products)
            {
                if (!IapProducts.IsStoreItem(product.Id))
                {
                    continue;
                }

                bool owned = product.Id == IapProducts.NoAds && _profile.NoAds;
                string label = owned ? $"{product.Title}  owned" : $"{product.Title}  {product.Price}";
                actions.Add(new PopupAction(label, owned ? UiStyle.Muted : UiStyle.Primary, () => Buy(product, source),
                    IconKind.Cart, !owned, ProductArt(product.Id))); // each product shows its own picture
            }

            actions.Add(new PopupAction("Close", UiStyle.Muted, () =>
            {
                _ui.Popup.Close();
                ReturnToSessionState();
            }));
            _ui.Popup.Open("Shop", "Test build: no real payments.", actions);
        }

        private void Buy(IapProduct product, string source)
        {
            if (_purchasing)
            {
                return; // a second tap while the store answers must never start a second purchase
            }

            Log(AnalyticsEvents.IapClick, ("product", product.Id), ("price", product.Price), ("source", source));
            _ui.Popup.Close();
            _purchasing = true;
            SyncInput();
            int jarCoins = _profile.Jar.Coins;
            _iap.Purchase(product.Id, success =>
            {
                _purchasing = false;
                if (success && _fulfiller.Fulfill(product.Id))
                {
                    OnProductGranted(product.Id, jarCoins);
                    _interstitials.NoAds = _profile.NoAds;
                    _sound.Play(SoundId.Coin);
                    _ui.Toast.Show($"Purchased: {product.Title}");
                }
                else
                {
                    _ui.Toast.Show("Purchase failed (simulated)");
                }

                RefreshHud();
                if (_session == null)
                {
                    ShowHub(_ui.Hub.Tab);
                    if (product.Id == IapProducts.SeasonGolden)
                    {
                        OpenSeason("purchase"); // back to the track, where the golden row is now open
                    }
                }
                else
                {
                    ReturnToSessionState(); // e.g. bought coins from "out of moves": show the continue offer again
                }
            });
        }

        // ------------------------------------------------------------------ tutorial

        /// <summary>
        /// Tutorial levels point at the solver's next move instead of scripted steps, so they stay correct
        /// for any layout: hand on the source glass, then on the target (or the flip button).
        /// </summary>
        private void UpdateTutorial()
        {
            if (_session == null || InSideMode || _level > TutorialLevels || _session.IsOver)
            {
                _ui.Tutorial.Hide();
                return;
            }

            if (_level == TutorialLevels)
            {
                if (_session.MovesUsed == 0)
                {
                    _ui.Tutorial.ShowHintOnly($"Only {_session.MovesLeft} moves. Plan ahead!");
                }
                else
                {
                    _ui.Tutorial.Hide();
                }

                return;
            }

            SolveResult result = new SandSolver(20_000).Solve(_session.Board, _session.FlipsLeft);
            if (!result.IsSolvable || result.Moves.Count == 0)
            {
                _ui.Tutorial.Hide();
                return;
            }

            Move next = result.Moves[0];
            IReadOnlyList<GlassView> glasses = _board.Glasses;
            if (next.Kind == MoveKind.Flip)
            {
                if (_presenter.Selected == next.From)
                {
                    _ui.Tutorial.Show("Flip it: tap the button or swipe the glass", BoardView.FlipButtonPosition(glasses[next.From]), _camera);
                }
                else
                {
                    _ui.Tutorial.Show("Tap this glass", glasses[next.From].transform.position, _camera);
                }

                return;
            }

            if (_presenter.Selected == next.From)
            {
                string tip = _session.Board.IsEmpty(next.To) ? "Pour into the empty glass" : "Pour onto the same colour";
                _ui.Tutorial.Show(tip, glasses[next.To].transform.position, _camera);
            }
            else
            {
                _ui.Tutorial.Show(_session.MovesUsed == 0 ? "Tap a glass to pick it up" : "Keep sorting the sand", glasses[next.From].transform.position, _camera);
            }
        }

        // ------------------------------------------------------------------ plumbing

        private void Subscribe()
        {
            _presenter.TurnFinished += OnTurnFinished;
            _presenter.SelectionChanged += OnSelectionChanged;
            _presenter.MoveMade += OnMoveMade;
            _ui.Hud.HomeClicked += OnHome;
            _ui.Hud.RestartClicked += OnRestart;
            _ui.Hud.CoinsClicked += OnHudCoins;
            _ui.Hud.BoosterClicked += OnBooster;
            SubscribeHub();
            _ui.Debug.Opened += RefreshDebug;
            _profile.Wallet.CoinsChanged += OnCoinsChanged;
            _haptics.Played += OnHapticPlayed;
            _ads.AdStarted += OnAdStarted;
            _ads.AdEnded += OnAdEnded;
        }

        private void Unsubscribe()
        {
            _presenter.TurnFinished -= OnTurnFinished;
            _presenter.SelectionChanged -= OnSelectionChanged;
            _presenter.MoveMade -= OnMoveMade;
            if (_ui != null)
            {
                _ui.Hud.HomeClicked -= OnHome;
                _ui.Hud.RestartClicked -= OnRestart;
                _ui.Hud.CoinsClicked -= OnHudCoins;
                _ui.Hud.BoosterClicked -= OnBooster;
                UnsubscribeHub();
                _ui.Debug.Opened -= RefreshDebug;
            }

            _profile.Wallet.CoinsChanged -= OnCoinsChanged;
            _haptics.Played -= OnHapticPlayed;
            _ads.AdStarted -= OnAdStarted;
            _ads.AdEnded -= OnAdEnded;
        }

        private void OnHudCoins() => OpenShop("hud");

        private void OnMapPlay() => StartLevel(_profile.Progress.HighestUnlocked);

        private void OnCoinsChanged(int coins) => RefreshHud();

        private void OnHapticPlayed(HapticKind kind) => _lastHaptic = kind.ToString();

        private void OnSoundToggle()
        {
            _sound.Muted = !_sound.Muted;
            RefreshHub();
        }

        private void OnSettingsClicked()
        {
            _sound.Play(SoundId.Tap);
            _ui.Popup.Open("Settings", "Test build: no real payments or ads.", new List<PopupAction>
            {
                new PopupAction(_sound.Muted ? "Sound: off" : "Sound: on", _sound.Muted ? UiStyle.Muted : UiStyle.Secondary, () =>
                {
                    OnSoundToggle();
                    OnSettingsClicked();
                }),
                new PopupAction("Developer panel", UiStyle.AdBlue, () =>
                {
                    _ui.Popup.Close();
                    _ui.Debug.Toggle();
                }),
                new PopupAction("Close", UiStyle.Muted, () => _ui.Popup.Close())
            }, new[] { IconKind.Gear }, 1);
        }

        private void OnMoveMade(MoveOutcome outcome)
        {
            _ui.Tutorial.Hide();
            HubOnMove(outcome);
        }

        private void OnSelectionChanged(int glass)
        {
            if (!_presenter.IsBusy)
            {
                UpdateTutorial();
            }
        }

        private void OnAdStarted(AdKind kind, string placement)
        {
            _adShowing = true;
            SyncInput();
            _ui.AdOverlay.Show(kind, placement, kind == AdKind.Rewarded ? _ads.RewardedSeconds : _ads.InterstitialSeconds);
        }

        private void OnAdEnded(AdKind kind, string placement)
        {
            _adShowing = false;
            _ui.AdOverlay.Hide();
            SyncInput(); // the reward callback runs next and calls SyncInput again after changing the session
        }

        private void RefreshHud()
        {
            if (_ui == null)
            {
                return;
            }

            if (_session != null)
            {
                _ui.Hud.SetMoves(_session.MovesLeft);
                _ui.Hud.SetFlips(_session.FlipsLeft, _session.Level.Flips > 0);
            }

            if (!_coinRollPending)
            {
                _ui.Hud.SetCoins(_profile.Wallet.Coins);
            }
            foreach (BoosterKind kind in new[] { BoosterKind.Undo, BoosterKind.ExtraGlass, BoosterKind.Hint })
            {
                _ui.Hud.SetBooster(kind, _profile.Boosters.Count(kind));
            }
        }

        private void FitCameraAndBoard()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(BaseOrthoSize, MinWorldWidth * 0.5f / aspect);
            float scale = UiRoot.PixelScale;
            Vector3 bottomLeft = _camera.ScreenToWorldPoint(new Vector3(0f, BottomInsetReference * scale, 10f));
            Vector3 topRight = _camera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height - TopInsetReference * scale, 10f));
            _board.SetArea(Rect.MinMaxRect(bottomLeft.x + SideMargin, bottomLeft.y, topRight.x - SideMargin, topRight.y));
            if (_background != null)
            {
                float height = _camera.orthographicSize * 2f;
                _background.transform.localScale = new Vector3(height * aspect * 1.05f / _background.sprite.bounds.size.x,
                    height * 1.05f / _background.sprite.bounds.size.y, 1f);
                _vignette.transform.localScale = new Vector3(height * aspect * 1.05f / _vignette.sprite.bounds.size.x,
                    height * 1.05f / _vignette.sprite.bounds.size.y, 1f);
                PlaceBokeh(height * aspect * 0.5f, height * 0.5f);
            }
        }

        private SpriteRenderer _background;
        private SpriteRenderer _vignette;
        private readonly List<SpriteRenderer> _bokeh = new List<SpriteRenderer>();

        // Soft out-of-focus lights behind the board: (x, y) in -1..1 of the half view, size in world units.
        private static readonly Vector3[] BokehLayout =
        {
            new Vector3(-0.78f, 0.62f, 3.2f), new Vector3(0.55f, 0.82f, 2.2f), new Vector3(0.92f, 0.18f, 3.8f),
            new Vector3(-0.35f, 0.05f, 2.6f), new Vector3(0.18f, -0.45f, 4.4f), new Vector3(-0.88f, -0.62f, 3.0f),
            new Vector3(0.72f, -0.82f, 2.4f), new Vector3(-0.12f, 0.92f, 1.8f)
        };

        private void CreateBackground()
        {
            _background = new GameObject("Background").AddComponent<SpriteRenderer>();
            _background.sprite = _sprites.Gradient(_config.BackgroundTop, _config.BackgroundBottom);
            _background.sortingOrder = -100;
            _background.transform.position = new Vector3(0f, 0f, 5f);

            for (int i = 0; i < BokehLayout.Length; i++)
            {
                var light = new GameObject("Bokeh" + i).AddComponent<SpriteRenderer>();
                light.sprite = _sprites.SoftCircle();
                light.sortingOrder = -99;
                light.color = new Color(1f, 0.86f, 0.62f, 0.05f + 0.025f * (i % 3));
                _bokeh.Add(light);
            }

            _vignette = new GameObject("Vignette").AddComponent<SpriteRenderer>();
            _vignette.sprite = _sprites.Vignette;
            _vignette.sortingOrder = -98;
            _vignette.color = new Color(0.12f, 0.05f, 0.02f, 0.55f); // warm walnut edges, matching the hub
            _vignette.transform.position = new Vector3(0f, 0f, 4.8f);
        }

        /// <summary>Spreads the lights over the view and lets each drift slowly (unscaled: DEV slow-mo leaves them).</summary>
        private void PlaceBokeh(float halfWidth, float halfHeight)
        {
            for (int i = 0; i < _bokeh.Count; i++)
            {
                Transform t = _bokeh[i].transform;
                Vector3 spec = BokehLayout[i];
                var start = new Vector3(spec.x * halfWidth, spec.y * halfHeight, 4.9f);
                Tween.StopAll(onTarget: t);
                t.position = start;
                t.localScale = Vector3.one * spec.z;
                var drift = new Vector3((i % 2 == 0 ? 1f : -1f) * 0.35f, 0.25f, 0f);
                Tween.Position(t, start, start + drift, 7f + i * 1.3f, Ease.InOutSine, cycles: -1,
                    cycleMode: CycleMode.Yoyo, useUnscaledTime: true);
            }
        }

        private void Log(string name, params (string key, object value)[] parameters)
        {
            var dict = new Dictionary<string, object>(parameters.Length);
            foreach ((string key, object value) in parameters)
            {
                dict[key] = value;
            }

            _analytics.Log(name, dict);
        }

        // ------------------------------------------------------------------ debug panel

        private void BuildDebugPanel()
        {
            DebugPanelView debug = _ui.Debug;
            debug.AddButton("+500 coins", () => _profile.Wallet.Add(500));
            debug.AddButton("Refill lives", () => _profile.Lives.RefillAll());
            debug.AddButton("Lose a life", () => _profile.Lives.TrySpend());
            debug.AddButton("Skip 20 minutes", () => _clock.Offset += TimeSpan.FromMinutes(20));
            debug.AddButton("Skip 1 day", () => _clock.Offset += TimeSpan.FromDays(1));
            debug.AddButton("Open starter offer", () => _profile.Starter.OnLevelWon(StarterOffer.UnlockLevel));
            debug.AddButton("Fill the Sand Jar", () =>
            {
                while (!_profile.Jar.IsFull)
                {
                    _profile.Jar.OnWin();
                }
            });
            debug.AddButton(() => $"Ad fill: {(_ads.HasFill ? "ON" : "OFF")}", () => _ads.HasFill = !_ads.HasFill);
            debug.AddButton(() => $"Rewarded: {(_ads.SimulateSkip ? "skip" : "complete")}", () => _ads.SimulateSkip = !_ads.SimulateSkip);
            debug.AddButton(() => $"IAP: {(_iap.SimulateFailure ? "fail" : "succeed")}", () => _iap.SimulateFailure = !_iap.SimulateFailure);
            debug.AddButton(() => $"Haptics: {(_haptics.Enabled ? "ON" : "OFF")}", () => _haptics.Enabled = !_haptics.Enabled);
            // Slows or freezes the board's animations (scaled time) to check pours, flips and lids frame by frame.
            // Most UI runs on unscaled time; the win popup waits on scaled time, so it waits too. Reset on leaving
            // the level.
            debug.AddButton(() => Time.timeScale <= 0f ? "Board speed: paused" : $"Board speed: {Time.timeScale:0.##}x",
                () => Time.timeScale = Time.timeScale >= 1f ? 0.25f : Time.timeScale >= 0.25f ? 0.1f : Time.timeScale > 0f ? 0f : 1f);
            debug.AddButton("Lab: density levels", () => StartLabLevel(_lab >= 0 ? _lab + 1 : 0));
            debug.AddButton("Unlock all levels", () => _profile.Progress.UnlockAll());
            debug.AddButton("Solve level (cheat)", SolveCurrentLevel);
            debug.AddButton("+3 of each booster", () =>
            {
                _profile.Boosters.Add(BoosterKind.Undo, 3);
                _profile.Boosters.Add(BoosterKind.ExtraGlass, 3);
                _profile.Boosters.Add(BoosterKind.Hint, 3);
            });
            debug.AddButton("Reset save + reload", () =>
            {
                _storage.Clear();
                Tween.StopAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        private string _lastHaptic = "-";

        private void RefreshDebug()
        {
            _profile.Save();
            RefreshHud();
            if (_session == null)
            {
                RefreshHub(cards: false); // rebuilding the cards every 0.5 s would swallow taps on them
                if (_ui.Map.IsVisible)
                {
                    _ui.Map.Refresh(_profile.Progress);
                }
            }

            _ui.Debug.SetStatus($"coins {_profile.Wallet.Coins} | lives {_profile.Lives.Lives} (next {UiKit.FormatTime(_profile.Lives.TimeToNextLife)}) | " +
                                $"no-ads {_profile.NoAds} | session {_profile.SessionCount} | clock +{_clock.Offset.TotalMinutes:0}m | haptic {_lastHaptic}\n" +
                                $"fps {_fps:0} | screen {Screen.width}x{Screen.height}");
            var log = new StringBuilder();
            IReadOnlyList<AnalyticsRecord> recent = _analytics.Recent;
            for (int i = recent.Count - 1; i >= 0 && i >= recent.Count - 16; i--)
            {
                log.AppendLine($"{recent[i].TimeUtc:HH:mm:ss} {ConsoleAnalytics.Format(recent[i])}");
            }

            _ui.Debug.SetLog(log.ToString());
        }

        // A frame-rate readout for the DEV panel, so a phone build can be measured without tools.
        private const float FpsWindow = 1f;
        private int _fpsFrames;
        private float _fpsTime;
        private float _fps;

        private void CountFrame()
        {
            _fpsFrames++;
            _fpsTime += Time.unscaledDeltaTime;
            if (_fpsTime >= FpsWindow)
            {
                _fps = _fpsFrames / _fpsTime;
                _fpsFrames = 0;
                _fpsTime = 0f;
            }
        }

        private void SolveCurrentLevel()
        {
            if (_session == null || _session.IsOver || _presenter.IsBusy)
            {
                return;
            }

            SolveResult result = new SandSolver().Solve(_session.Board, _session.FlipsLeft);
            if (!result.IsSolvable)
            {
                _ui.Toast.Show("Solver: no solution from this state");
                return;
            }

            foreach (Move move in result.Moves)
            {
                _session.TryApply(move);
            }

            _board.Refresh(_session.Board);
            if (_ui.Debug.IsOpen)
            {
                _ui.Debug.Toggle();
            }

            OnTurnFinished();
        }

        public void Dispose()
        {
            foreach (SpriteRenderer light in _bokeh)
            {
                if (light != null)
                {
                    Tween.StopAll(onTarget: light.transform);
                }
            }

            if (_winDelay.isAlive)
            {
                _winDelay.Stop();
            }

            Unsubscribe();
        }
    }
}
