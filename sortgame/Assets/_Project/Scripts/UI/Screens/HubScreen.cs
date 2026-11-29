using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>
    /// The meta hub (spec 09): a top strip of counters, three tabs (Shop, Home, Events) and a bottom tab bar.
    /// Home uses the genre's "one hero object, one action" layout: the chapter's sand-art bottle and a large
    /// "Level N" button. Shop and Events are scrolling card lists the flow rebuilds from data.
    /// </summary>
    public sealed class HubScreen
    {
        private const float TopBarHeight = 220f;
        private const float TabBarHeight = 240f;
        private const float TabCellTop = 38f;    // below the plank's brass top rim (about 29 px on screen), plus air
        private const float TabCellBottom = 14f;
        private const float TabBarBleed = 48f;     // the painted plank's bottom rim and corners, hidden below the screen
        private const float BottleWidth = 420f;
        private const float BodyHeight = 500f;
        private const float BottleHeight = BodyHeight + 170f;
        private const float HeroHeight = BottleHeight + 130f; // the bottle plus the chapter bar under it
        private const float MaxHeroScale = 1.15f; // tall phones get a slightly bigger bottle
        private const float BackdropFadeHeight = 260f;
        private const float SideTile = 196f;
        private const float CounterY = -100f;
        private const float CounterHeight = 92f;
        private const float PlayBottom = 190f; // the Level button's centre above the tab bar, with air below it
        private const float PourDelay = 0.45f;     // a won layer starts to pour once the hub has faded in
        private const float PourTime = 1.1f;
        private const float StreamWidth = 24f;
        private const float GrainTile = 0.4f;      // tile scale of the sand grain: about 2.5 px per grain on screen
        private const float BarFillTime = 0.45f;

        // The painted bottle's hollow, measured on sand_bottle_glass.png (fractions of the picture, origin bottom left).
        private static readonly Vector2 BottleHollowMin = new Vector2(0.156f, 0.158f);
        private static readonly Vector2 BottleHollowMax = new Vector2(0.83f, 0.70f);

        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _coins;
        private readonly TextMeshProUGUI _lives;
        private readonly TextMeshProUGUI _livesTimer;
        private readonly TextMeshProUGUI _stars;
        private readonly Image _sound;
        private readonly CanvasGroup[] _pages = new CanvasGroup[3];
        private readonly Image[] _tabBacks = new Image[3];
        private readonly Image[] _tabIcons = new Image[3];
        private readonly TextMeshProUGUI[] _tabLabels = new TextMeshProUGUI[3];
        private readonly GameObject[] _tabBadges = new GameObject[3];
        private readonly bool[] _tabArt = new bool[3];
        private bool _tabFramed;
        private Image _jarIcon;
        private bool _jarArt;
        private readonly RectTransform[] _lists = new RectTransform[2];
        private readonly List<Transform> _listButtons = new List<Transform>();
        private readonly List<(TextMeshProUGUI label, Func<string> text)> _live = new List<(TextMeshProUGUI, Func<string>)>();

        // Home
        private readonly TextMeshProUGUI _chapter;
        private readonly TextMeshProUGUI _chapterProgress;
        private readonly RectTransform _sand;
        private readonly RectTransform _hero;
        private readonly RectTransform _heroContent;
        private readonly Image _progressFill;
        private readonly Button _chest;
        private readonly TextMeshProUGUI _play;
        private readonly Transform _playButton;
        private readonly GameObject _dailyBadge;
        private readonly TextMeshProUGUI _jarLabel;
        private readonly Image _jarFill;
        private readonly GameObject _jarBadge;
        private readonly GameObject _offer;
        private readonly TextMeshProUGUI _offerTimer;
        private readonly List<Image> _layers = new List<Image>();
        private Image _stream;
        private Image _chestGlow;
        private Sequence _pour;
        private Tween _barTween;
        private float _pourEnds;
        private int _shownChapter = -1;
        private bool[] _shownLayers = Array.Empty<bool>();

        public HubTab Tab { get; private set; } = HubTab.Home;

        public event Action<HubTab> TabClicked;
        public event Action PlayClicked;
        public event Action LevelsClicked;
        public event Action CoinsClicked;
        public event Action LivesClicked;
        public event Action SettingsClicked;
        public event Action DailyClicked;
        public event Action JarClicked;
        public event Action OfferClicked;
        public event Action ChestClicked;

        /// <summary>A layer won since the hub was last shown starts to pour into the bottle.</summary>
        public event Action SandPouring;

        /// <summary>That layer settled.</summary>
        public event Action SandLanded;

        /// <summary>It was the chapter's last layer: the chest button pops up.</summary>
        public event Action BottleFull;

        public HubScreen(UiKit kit, Transform canvas)
        {
            _kit = kit;
            RectTransform root = UiKit.Stretch(UiKit.Rect("Hub", canvas));
            _group = UiKit.Group(root);
            BuildBackdrop(root);

            // Pages first, so the bars draw over a scrolled list.
            for (int i = 0; i < _pages.Length; i++)
            {
                RectTransform page = UiKit.Stretch(UiKit.Rect("Page" + (HubTab)i, root), 0f, 0f, TopBarHeight, TabBarHeight);
                _pages[i] = UiKit.Group(page);
            }

            BuildList(0, _pages[(int)HubTab.Shop].transform);
            BuildList(1, _pages[(int)HubTab.Events].transform);

            // ---- top strip: a framed counter per resource (a big picture sitting on the pill's left cap), settings.
            // A dark gradient behind the strip separates it from the bright lamp corner of the backdrop.
            Image topShade = UiKit.Rect("TopShade", root).gameObject.AddComponent<Image>();
            topShade.sprite = kit.Sprites.Gradient(new Color(UiStyle.ShadeWarm.r, UiStyle.ShadeWarm.g, UiStyle.ShadeWarm.b, 0.8f),
                new Color(UiStyle.ShadeWarm.r, UiStyle.ShadeWarm.g, UiStyle.ShadeWarm.b, 0f));
            topShade.raycastTarget = false;
            RectTransform shadeRect = topShade.rectTransform;
            shadeRect.anchorMin = new Vector2(0f, 1f);
            shadeRect.anchorMax = new Vector2(1f, 1f);
            shadeRect.pivot = new Vector2(0.5f, 1f);
            shadeRect.anchoredPosition = Vector2.zero;
            shadeRect.sizeDelta = new Vector2(0f, TopBarHeight + 40f);

            Counter(root, new Vector2(0f, 1f), new Vector2(205f, CounterY), 255f, ArtIds.Heart, IconKind.Heart, UiStyle.Paper,
                () => LivesClicked?.Invoke(), false, out _lives);
            _livesTimer = kit.Text(root, "", UiStyle.Small * 0.8f, UiStyle.Paper);
            _kit.Outline(_livesTimer);
            UiKit.Place(_livesTimer.rectTransform, new Vector2(0f, 1f), new Vector2(225f, CounterY - 66f), new Vector2(240f, 36f));
            Counter(root, new Vector2(0.5f, 1f), new Vector2(-30f, CounterY), 180f, ArtIds.Star, IconKind.Star, UiStyle.Paper,
                null, false, out _stars);
            Counter(root, new Vector2(1f, 1f), new Vector2(-260f, CounterY), 270f, ArtIds.Coin, IconKind.Coin, UiStyle.Paper,
                () => CoinsClicked?.Invoke(), true, out _coins);

            Button sound = kit.Button(root, "", UiStyle.Paper, new Vector2(104f, 104f), () => SettingsClicked?.Invoke(), IconKind.Gear, art: ArtIds.SettingsGear);
            UiKit.Place(sound.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-64f, CounterY), new Vector2(104f, 104f));
            _sound = sound.GetComponent<Image>();

            // ---- home page
            Transform home = _pages[(int)HubTab.Home].transform;
            _chapter = kit.Text(home, "Chapter 1", UiStyle.Heading, UiStyle.Paper);
            _chapter.fontStyle = FontStyles.Bold;
            _kit.Outline(_chapter);
            UiKit.Place(_chapter.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(700f, 80f));
            TextMeshProUGUI shelf = kit.Text(home, "Win levels to fill the bottle", UiStyle.Small, UiStyle.Paper);
            _kit.Outline(shelf);
            UiKit.Place(shelf.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(700f, 50f));

            // The bottle and its bar live in one block that shrinks to the space between the title and the Play
            // button, so short (tablet) and tall phones both fit.
            _hero = UiKit.Stretch(UiKit.Rect("Hero", home), 0f, 0f, 160f, PlayBottom + 110f);
            _heroContent = UiKit.Place(UiKit.Rect("HeroContent", _hero), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(BottleWidth + 60f, HeroHeight));
            RectTransform bottle = UiKit.Place(UiKit.Rect("Bottle", _heroContent), new Vector2(0.5f, 1f),
                new Vector2(0f, -BottleHeight * 0.5f), new Vector2(BottleWidth, BottleHeight));
            _sand = BuildBottle(bottle);

            Image bar = kit.Panel(_heroContent, UiStyle.PanelWarm, 24, "ChapterBar");
            kit.TryFrame(bar, ArtIds.BarTrack, 56f);
            UiKit.Place(bar.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(460f, 56f));
            _progressFill = kit.Panel(bar.transform, UiStyle.Gold, 20, "Fill");
            kit.TryFrame(_progressFill, ArtIds.BarFill, 44f);
            RectTransform fill = _progressFill.rectTransform;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = new Vector2(6f, 6f);
            fill.offsetMax = new Vector2(6f, -6f);
            _chapterProgress = kit.Text(bar.transform, "0 / 10", UiStyle.Small, UiStyle.Paper);
            kit.Outline(_chapterProgress); // readable over both the gold fill and the dark groove
            UiKit.Stretch(_chapterProgress.rectTransform);

            _chest = kit.Button(_heroContent, "Open the chest", UiStyle.Secondary, new Vector2(460f, 110f), () => ChestClicked?.Invoke(), IconKind.Star, art: ArtIds.ChestReward);
            UiKit.Place(_chest.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 55f), new Vector2(460f, 110f));

            _dailyBadge = SideButton(home, "Daily", IconKind.Star, ArtIds.TabEvents, UiStyle.Primary, new Vector2(0f, 0.72f), 1f, () => DailyClicked?.Invoke(), out _, out _, out _).badge;
            SideButton(home, "Levels", IconKind.Play, ArtIds.LevelsMap, UiStyle.Paper, new Vector2(0f, 0.46f), 1f, () => LevelsClicked?.Invoke(), out _, out _, out _);
            (GameObject jarBadge, _) = SideButton(home, "Jar", IconKind.Coin, ArtIds.SandJar, UiStyle.Gold, new Vector2(1f, 0.72f), -1f, () => JarClicked?.Invoke(), out _jarLabel, out _jarFill, out _jarIcon);
            _jarArt = kit.Art(ArtIds.SandJar) != null && kit.Art(ArtIds.SandJarFull) != null; // swap only between two delivered jars
            _jarBadge = jarBadge;
            (_, GameObject offer) = SideButton(home, "Offer", IconKind.Cart, ArtIds.StarterPack, UiStyle.Accent, new Vector2(1f, 0.46f), -1f, () => OfferClicked?.Invoke(), out _offerTimer, out _, out _);
            _offer = offer;

            Button play = kit.Button(home, "Level 1", UiStyle.Primary, new Vector2(680f, 176f), () => PlayClicked?.Invoke(), IconKind.Play, UiStyle.Heading);
            UiKit.Place(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, PlayBottom), new Vector2(680f, 176f));
            _play = UiKit.LabelOf(play);
            _playButton = play.transform;

            // ---- tab bar
            RectTransform tabRect = UiKit.Rect("TabBar", root);
            tabRect.anchorMin = new Vector2(0f, 0f);
            tabRect.anchorMax = new Vector2(1f, 0f);
            tabRect.pivot = new Vector2(0.5f, 0f);
            tabRect.offsetMin = Vector2.zero;
            tabRect.offsetMax = new Vector2(0f, TabBarHeight);
            // The painted plank has rounded corners at the bottom too; they run below the screen edge, so the backdrop
            // never shows in the bottom corners and the plank reads as resting on the screen's edge.
            Image tabBack = kit.Panel(tabRect, UiStyle.PanelWarm, 0, "Back");
            bool tabBarFramed = kit.TryFrame(tabBack, ArtIds.FrameTabBar, TabBarHeight + TabBarBleed);
            UiKit.Stretch(tabBack.rectTransform, 0f, 0f, 0f, tabBarFramed ? -TabBarBleed : 0f);
            _tabFramed = kit.Art(ArtIds.FrameBrass) != null;
            string[] names = { "Shop", "Home", "Events" };
            IconKind[] icons = { IconKind.Cart, IconKind.Drop, IconKind.Star };
            string[] art = { ArtIds.TabShop, ArtIds.TabHome, ArtIds.TabEvents };
            for (int i = 0; i < 3; i++)
            {
                BuildTab(tabRect, i, names[i], icons[i], art[i]);
            }

            SelectTab(HubTab.Home);
            UiKit.Show(_group, false, 0f);
        }

        public bool IsVisible => _group.gameObject.activeSelf && _group.blocksRaycasts;

        public void Show(bool visible)
        {
            UiKit.Show(_group, visible);
            Tween.StopAll(onTarget: _playButton);
            _playButton.localScale = Vector3.one;
            if (!visible)
            {
                Tween.StopAll(onTarget: _chest.transform); // restarted by SetHome when the hub returns
                _chest.transform.localScale = Vector3.one;
                StopPour();
            }

            if (visible)
            {
                // Restarted on every show: a click's press bounce stops tweens on the button.
                Tween.Scale(_playButton, Vector3.one * 1.04f, 0.8f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
            }
        }

        public void SelectTab(HubTab tab)
        {
            Tab = tab;
            for (int i = 0; i < _pages.Length; i++)
            {
                bool on = i == (int)tab;
                UiKit.Show(_pages[i], on, 0f);
                _tabBacks[i].color = on ? (_tabFramed ? Color.white : UiStyle.Primary) : new Color(1f, 1f, 1f, 0f);
                _tabIcons[i].color = _tabArt[i] ? (on ? Color.white : new Color(1f, 1f, 1f, 0.6f)) : on ? UiStyle.Ink : UiStyle.MutedWarm;
                _tabLabels[i].color = on ? (_tabFramed ? UiStyle.InkWarm : UiStyle.Ink) : UiStyle.MutedWarm;
                _tabBacks[i].transform.localScale = on ? Vector3.one * 1.06f : Vector3.one;
            }
        }

        /// <summary>Screen-space anchor the reward coins fly to.</summary>
        public RectTransform CoinsTarget => (RectTransform)_coins.transform.parent;

        /// <summary>Rolls the coin counter from <paramref name="from"/> to <paramref name="to"/> and bumps its pill.</summary>
        public void RollCoins(int from, int to, float duration)
        {
            Tween.StopAll(onTarget: _coins);
            Tween.Custom(_coins, from, to, duration, (label, value) => label.text = Mathf.RoundToInt(value).ToString(), Ease.OutQuad);
            Transform pill = CoinsTarget;
            Tween.StopAll(onTarget: pill);
            pill.localScale = Vector3.one;
            Tween.PunchScale(pill, Vector3.one * 0.15f, 0.3f, frequency: 4);
        }

        /// <summary>Sets the coin counter without a roll (held at the old value while reward coins are in flight).</summary>
        public void ShowCoins(int coins)
        {
            Tween.StopAll(onTarget: _coins);
            _coins.text = coins.ToString();
        }

        /// <summary>Where the chest button sits, for coins that burst out of it.</summary>
        public Vector3 ChestPosition => _chest.transform.position;

        public void SetTopBar(int coins, int stars, bool muted)
        {
            Tween.StopAll(onTarget: _coins); // a rolling counter must not overwrite the real value later
            _coins.text = coins.ToString();
            _stars.text = stars.ToString();
            _sound.color = muted ? UiStyle.MutedWarm : UiStyle.Paper;
        }

        public void SetLives(int lives, int maxLives, TimeSpan nextLife)
        {
            _lives.text = lives >= maxLives ? $"{lives} Full" : lives.ToString();
            _livesTimer.text = lives >= maxLives ? "" : $"+1 in {UiKit.FormatTime(nextLife)}";
        }

        public void SetBadges(bool shop, bool home, bool events)
        {
            _tabBadges[(int)HubTab.Shop].SetActive(shop);
            _tabBadges[(int)HubTab.Home].SetActive(home);
            _tabBadges[(int)HubTab.Events].SetActive(events);
        }

        public void SetHome(HubHome model)
        {
            FitHero();
            _chapter.text = $"Chapter {model.Chapter + 1} of {model.ChapterCount}";
            _play.text = $"Level {model.NextLevel}";
            int total = model.Layers.Length;

            // A layer won since the hub was last shown pours in while the player watches; anything else is laid out at once.
            var filled = new bool[total];
            for (int i = 0; i < total; i++)
            {
                filled[i] = model.Layers[i].a > 0f;
            }

            int fresh = -1;
            int before = 0;
            bool sameBottle = model.Chapter == _shownChapter && _shownLayers.Length == total;
            for (int i = 0; i < total && sameBottle; i++)
            {
                before += _shownLayers[i] ? 1 : 0;
                if (filled[i] && !_shownLayers[i])
                {
                    fresh = i; // the highest new layer pours; lower ones (several wins away from the hub) just appear
                }
            }

            bool pour = fresh >= 0 && IsVisible && Tab == HubTab.Home;
            StopPour();
            FillBottle(model.Layers);
            if (pour)
            {
                ShowProgress(before, total, false, false);
                StartPour(fresh, model.Layers[fresh], before, model.Filled, total, model.ChestReady);
            }
            else
            {
                ShowProgress(model.Filled, total, model.ChestReady, false);
            }

            // Only what the player has seen counts as shown: a refresh while a level runs must not eat the next pour.
            if (IsVisible || _shownChapter < 0)
            {
                _shownChapter = model.Chapter;
                _shownLayers = filled;
            }
            _dailyBadge.SetActive(model.DailyBadge);
            _jarLabel.text = $"Jar {model.JarCoins}";
            _jarFill.fillAmount = model.JarFill;
            if (_jarArt)
            {
                _kit.TryArt(_jarIcon, model.JarBadge ? ArtIds.SandJarFull : ArtIds.SandJar);
            }
            _jarBadge.SetActive(model.JarBadge);
            _offer.SetActive(!string.IsNullOrEmpty(model.OfferTimer));
            _offerTimer.text = model.OfferTimer ?? "";
        }

        public void SetOfferTimer(string timer)
        {
            _offer.SetActive(!string.IsNullOrEmpty(timer));
            _offerTimer.text = timer ?? "";
        }

        /// <summary>Rebuilds the Shop or Events list. Keeps the scroll position.</summary>
        public void SetCards(HubTab tab, IReadOnlyList<HubCard> cards)
        {
            int index = tab == HubTab.Shop ? 0 : tab == HubTab.Events ? 1 : -1;
            if (index < 0)
            {
                return;
            }

            RectTransform list = _lists[index];
            foreach (Transform button in _listButtons)
            {
                if (button != null && button.IsChildOf(list))
                {
                    Tween.StopAll(onTarget: button); // the press bounce must not outlive the destroyed card
                }
            }

            _listButtons.RemoveAll(b => b == null || b.IsChildOf(list));
            _live.RemoveAll(l => l.label == null || l.label.transform.IsChildOf(list));
            for (int i = list.childCount - 1; i >= 0; i--)
            {
                Transform child = list.GetChild(i);
                child.SetParent(null, false); // out of the layout now, destroyed at the end of the frame
                UnityEngine.Object.Destroy(child.gameObject);
            }

            foreach (HubCard card in cards)
            {
                if (card.Section != null)
                {
                    BuildSectionHeader(list, card.Section);
                    continue;
                }

                BuildCard(list, card);
            }
        }

        /// <summary>Updates timers on visible cards and refits the hero to the screen; cheap, called twice a second.</summary>
        public void TickLive()
        {
            FitHero(); // the screen can change size while the hub is up (browser bars, rotation)
            foreach ((TextMeshProUGUI label, Func<string> text) in _live)
            {
                if (label != null)
                {
                    label.text = text();
                }
            }
        }

        /// <summary>Fits the bottle block to the room between the title and the Play button (shrinks on short screens).</summary>
        private void FitHero()
        {
            float room = _hero.rect.height;
            _heroContent.localScale = Vector3.one * (room > 0f ? Mathf.Min(MaxHeroScale, room / HeroHeight) : 1f);
        }

        // ------------------------------------------------------------------ building

        private void BuildList(int index, Transform page)
        {
            RectTransform viewport = UiKit.Stretch(UiKit.Rect("Viewport", page), 30f, 30f, 10f, 10f);
            // Soft top and bottom edges: cards fade out under the counters and the tab bar instead of being cut.
            viewport.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 40);
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            RectTransform content = UiKit.Rect("Content", viewport);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 22f;
            layout.padding = new RectOffset(10, 10, 10, 40);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 40f;
            _lists[index] = content;
        }

        private void BuildCard(RectTransform list, HubCard card)
        {
            bool hasStrip = card.Tiles != null && card.Tiles.Count > 0;
            bool hasBar = card.Progress >= 0f;
            float height = 200f + (hasStrip ? 170f : 0f) + (hasBar ? 50f : 0f);

            Image panel = _kit.Panel(list, card.Highlight ? new Color(1f, 0.93f, 0.74f) : UiStyle.Paper, 40, "Card " + card.Title);
            panel.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            _kit.AddDepth(panel, 40);
            if (_kit.TryFrame(panel, ArtIds.Card, 200f) && card.Highlight)
            {
                panel.color = new Color(1f, 0.95f, 0.82f); // a warmer sheet for something to claim
            }
            RectTransform rect = panel.rectTransform;
            if (card.Highlight)
            {
                var outline = panel.gameObject.AddComponent<Outline>();
                outline.effectColor = UiStyle.Gold;
                outline.effectDistance = new Vector2(5f, -5f);
            }

            Sprite art = _kit.Art(card.Art);
            if (art != null)
            {
                // A medallion in the card's colour (soft glow, tinted disc with depth) under a slightly larger
                // illustration, so every card reads as a set and the picture never floats on the paper.
                Image glow = UiKit.Rect("ArtGlow", rect).gameObject.AddComponent<Image>();
                glow.sprite = _kit.Sprites.SoftCircle(128);
                glow.color = new Color(card.Tint.r, card.Tint.g, card.Tint.b, 0.8f);
                glow.raycastTarget = false;
                UiKit.Place(glow.rectTransform, new Vector2(0f, 1f), new Vector2(98f, -100f), new Vector2(226f, 226f));
                Image rim = _kit.Panel(rect, UiStyle.Gold, 70, "ArtRim");
                rim.raycastTarget = false;
                UiKit.Place(rim.rectTransform, new Vector2(0f, 1f), new Vector2(98f, -100f), new Vector2(152f, 152f));
                _kit.AddDepth(rim, 70);
                Image plate = _kit.Panel(rect, Color.Lerp(card.Tint, Color.white, 0.3f), 62, "ArtPlate");
                plate.raycastTarget = false;
                UiKit.Place(plate.rectTransform, new Vector2(0f, 1f), new Vector2(98f, -100f), new Vector2(136f, 136f));
                var picture = UiKit.Rect("Art", rect).gameObject.AddComponent<Image>();
                picture.sprite = art;
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                UiKit.Place(picture.rectTransform, new Vector2(0f, 1f), new Vector2(98f, -100f), new Vector2(172f, 172f));
            }
            else
            {
                Image disc = _kit.Panel(rect, card.Tint, 60, "IconDisc");
                disc.raycastTarget = false;
                UiKit.Place(disc.rectTransform, new Vector2(0f, 1f), new Vector2(95f, -100f), new Vector2(130f, 130f));
                Image icon = _kit.Icon(disc.transform, card.Icon, UiStyle.Paper, 78f);
                UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(78f, 78f));
            }

            bool hasAction = !string.IsNullOrEmpty(card.ActionLabel) || card.Completed;
            float textRight = hasAction ? 350f : 40f;
            // Title and text stack in a column centred on the medallion's line (200 px band at the card's top), so
            // a one-line card and a three-line offer both sit level with the picture and the button.
            RectTransform column = UiKit.Rect("Text", rect);
            column.anchorMin = new Vector2(0f, 1f);
            column.anchorMax = new Vector2(1f, 1f);
            column.pivot = new Vector2(0f, 1f);
            column.offsetMin = new Vector2(200f, hasBar ? -192f : -186f);
            column.offsetMax = new Vector2(-textRight, -14f);
            var stack = column.gameObject.AddComponent<VerticalLayoutGroup>();
            stack.childAlignment = TextAnchor.MiddleLeft;
            stack.spacing = 4f;
            stack.childControlWidth = true;
            stack.childControlHeight = true;
            stack.childForceExpandWidth = true;
            stack.childForceExpandHeight = false;

            TextMeshProUGUI title = _kit.Text(column, card.Title, UiStyle.Body, UiStyle.InkWarm, TextAlignmentOptions.Left, "Title");
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.enableAutoSizing = true; // long quest names shrink rather than end in "..."
            title.fontSizeMax = UiStyle.Body;
            title.fontSizeMin = UiStyle.Tiny + 4f;

            string bodyText = card.LiveBody != null ? card.LiveBody() : card.Body ?? "";
            TextMeshProUGUI body = _kit.Text(column, bodyText, UiStyle.Small, UiStyle.InkSoft, TextAlignmentOptions.TopLeft, "Body");
            body.lineSpacing = -8f; // a tighter paragraph: three lines of an offer still fit the band
            body.gameObject.SetActive(bodyText.Length > 0 || card.LiveBody != null);
            if (card.LiveBody != null)
            {
                _live.Add((body, card.LiveBody));
            }

            if (hasBar)
            {
                Image track = _kit.Panel(rect, new Color(UiStyle.Ink.r, UiStyle.Ink.g, UiStyle.Ink.b, 0.15f), 18, "Track");
                bool paintedBar = _kit.TryFrame(track, ArtIds.BarTrack, 40f);
                RectTransform trackRect = track.rectTransform;
                trackRect.anchorMin = new Vector2(0f, 1f);
                trackRect.anchorMax = new Vector2(1f, 1f);
                trackRect.pivot = new Vector2(0.5f, 1f);
                trackRect.offsetMin = new Vector2(200f, -235f);
                trackRect.offsetMax = new Vector2(-textRight, -195f);
                Image bar = _kit.Panel(trackRect, UiStyle.Secondary, 16, "Bar");
                _kit.TryFrame(bar, ArtIds.BarFill, 34f);
                RectTransform barRect = bar.rectTransform;
                barRect.anchorMin = Vector2.zero;
                barRect.anchorMax = new Vector2(Mathf.Clamp01(card.Progress), 1f);
                barRect.offsetMin = Vector2.zero;
                barRect.offsetMax = Vector2.zero;
                bar.gameObject.SetActive(card.Progress > 0f);
                if (!string.IsNullOrEmpty(card.ProgressLabel))
                {
                    TextMeshProUGUI label = _kit.Text(trackRect, card.ProgressLabel, UiStyle.Tiny, paintedBar ? UiStyle.Paper : UiStyle.Ink);
                    if (paintedBar)
                    {
                        _kit.Outline(label);
                    }
                    label.fontStyle = FontStyles.Bold;
                    UiKit.Stretch(label.rectTransform);
                }
            }

            if (hasStrip)
            {
                BuildStrip(rect, card.Tiles, hasBar ? 250f : 200f);
            }

            if (card.Completed)
            {
                // A finished task is a quiet check mark, not a disabled button that reads as broken.
                panel.color = new Color(0.93f, 0.9f, 0.85f);
                DoneMark(rect, new Vector2(-110f, -92f), 92f, "DoneStamp");
                TextMeshProUGUI doneLabel = _kit.Text(rect, "Done", UiStyle.Small * 0.85f, UiStyle.InkSoft);
                UiKit.Place(doneLabel.rectTransform, new Vector2(1f, 1f), new Vector2(-110f, -162f), new Vector2(160f, 36f));
            }
            else if (hasAction)
            {
                Button action = _kit.Button(rect, card.ActionLabel, card.ActionEnabled ? card.ActionColor : UiStyle.MutedWarm,
                    new Vector2(300f, 122f), () => card.OnAction?.Invoke(), card.ActionIcon, UiStyle.Small + 4f,
                    art: card.ActionIcon == IconKind.Coin ? ArtIds.Coin : null);
                UiKit.LabelOf(action).fontStyle = FontStyles.Bold; // the action reads first on the card
                action.interactable = card.ActionEnabled;
                UiKit.Place(action.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-180f, -100f), new Vector2(300f, 122f));
                _listButtons.Add(action.transform);
            }
        }

        /// <summary>A section title on a dark pill, so it reads over any backdrop.</summary>
        private void BuildSectionHeader(RectTransform list, string text)
        {
            RectTransform row = UiKit.Rect("Section " + text, list);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            Image pill = _kit.Panel(row, UiStyle.PanelWarm, 30, "Pill");
            _kit.TryFrame(pill, ArtIds.FramePill, 64f);
            pill.raycastTarget = false;
            TextMeshProUGUI label = _kit.Text(pill.transform, text, UiStyle.Body, UiStyle.Gold, TextAlignmentOptions.Center, "Label");
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            float width = label.GetPreferredValues(text).x + 110f; // room for the painted pill's brass caps
            RectTransform rect = pill.rectTransform;
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(0f, 6f);
            rect.sizeDelta = new Vector2(width, 64f);
            UiKit.Stretch(label.rectTransform);
        }

        private void BuildStrip(RectTransform card, IReadOnlyList<HubTile> tiles, float top)
        {
            RectTransform row = UiKit.Rect("Strip", card);
            row.anchorMin = new Vector2(0f, 1f);
            row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(0.5f, 1f);
            row.offsetMin = new Vector2(30f, -top - 150f);
            row.offsetMax = new Vector2(-30f, -top);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            foreach (HubTile tile in tiles)
            {
                Color back = tile.State == HubTileState.Done ? UiStyle.Secondary
                    : tile.State == HubTileState.Today ? UiStyle.Primary
                    : new Color(UiStyle.Ink.r, UiStyle.Ink.g, UiStyle.Ink.b, 0.12f);
                Image cell = _kit.Panel(row, back, 24, "Tile");
                cell.raycastTarget = false;
                bool paintedTile = _kit.TryFrame(cell, ArtIds.DayTile, 150f);
                if (paintedTile)
                {
                    // One parchment tag, tinted by state: green for taken, full for today, faded for later.
                    // With the painted check a taken day recedes to a dim parchment (a green tile hid the green check).
                    Color taken = _kit.Art(ArtIds.IconCheck) != null ? new Color(0.86f, 0.8f, 0.7f) : new Color(0.72f, 0.95f, 0.72f);
                    cell.color = tile.State == HubTileState.Done ? taken
                        : tile.State == HubTileState.Today ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                }

                Color ink = paintedTile || tile.State != HubTileState.Done ? UiStyle.Ink : UiStyle.Paper;
                TextMeshProUGUI top1 = _kit.Text(cell.transform, tile.Top, UiStyle.Tiny, ink);
                RectTransform topRect = UiKit.Stretch(top1.rectTransform, 4f, 4f, 8f, 80f);
                topRect.name = "Top";
                TextMeshProUGUI bottom = _kit.Text(cell.transform, tile.Bottom, UiStyle.Small * 0.9f, ink);
                bottom.enableAutoSizing = true; // "Chest" and "Glass" fit a seventh of the card
                bottom.fontSizeMax = bottom.fontSize;
                bottom.fontSizeMin = UiStyle.Tiny - 4f;
                bottom.fontStyle = FontStyles.Bold;
                UiKit.Stretch(bottom.rectTransform, 4f, 4f, 60f, 10f);
                if (tile.State == HubTileState.Done)
                {
                    // A green check badge on the tile's corner, clear of the day and the reward text.
                    DoneMark(cell.transform, new Vector2(-8f, -8f), 54f, "DoneBadge");
                }
            }
        }

        /// <summary>
        /// A "done" check anchored to the parent's top-right corner: the painted check is its own green enamel badge;
        /// without it, a white check on a green disc.
        /// </summary>
        private void DoneMark(Transform parent, Vector2 position, float size, string name)
        {
            Image check;
            if (_kit.Art(ArtIds.IconCheck) != null)
            {
                check = _kit.Icon(parent, IconKind.Check, Color.white, size * 1.1f);
                check.name = name;
                UiKit.Place(check.rectTransform, new Vector2(1f, 1f), position, Vector2.one * size * 1.1f);
                var shadow = check.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.1f, 0.05f, 0.02f, 0.35f);
                shadow.effectDistance = new Vector2(0f, -4f);
                return;
            }

            Image stamp = _kit.Panel(parent, UiStyle.Secondary, Mathf.RoundToInt(size * 0.5f), name);
            stamp.raycastTarget = false;
            UiKit.Place(stamp.rectTransform, new Vector2(1f, 1f), position, new Vector2(size, size));
            _kit.AddDepth(stamp, Mathf.RoundToInt(size * 0.5f));
            check = _kit.Icon(stamp.transform, IconKind.Check, UiStyle.Paper, size * 0.68f);
            UiKit.Place(check.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.68f);
        }

        private void BuildTab(RectTransform bar, int index, string label, IconKind icon, string art)
        {
            RectTransform cell = UiKit.Rect("Tab" + label, bar);
            cell.anchorMin = new Vector2(index / 3f, 0f);
            cell.anchorMax = new Vector2((index + 1) / 3f, 1f);
            cell.offsetMin = new Vector2(16f, TabCellBottom);
            cell.offsetMax = new Vector2(-16f, -TabCellTop);
            Image back = _kit.Panel(cell, UiStyle.Primary, 40, "Back");
            _kit.TryFrame(back, ArtIds.FrameBrass, TabBarHeight - TabCellTop - TabCellBottom);
            UiKit.Stretch(back.rectTransform);
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            var tab = (HubTab)index;
            button.onClick.AddListener(() => TabClicked?.Invoke(tab));
            Image image = _kit.Icon(back.transform, icon, UiStyle.Ink, 80f);
            UiKit.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(80f, 80f));
            if (_kit.TryArt(image, art))
            {
                _tabArt[index] = true;
                // Icon and caption stack centred in the tab, with air under the plank's rim.
                UiKit.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(126f, 126f));
            }

            TextMeshProUGUI text = _kit.Text(back.transform, label, UiStyle.Small, UiStyle.Ink);
            text.fontStyle = FontStyles.Bold;
            UiKit.Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(300f, 50f));
            _tabBacks[index] = back;
            _tabIcons[index] = image;
            _tabLabels[index] = text;
            _tabBadges[index] = Badge(cell, new Vector2(-30f, -20f));
        }

        private GameObject Badge(Transform parent, Vector2 offsetFromTopRight)
        {
            Image badge = _kit.Panel(parent, UiStyle.Accent, 24, "Badge");
            badge.raycastTarget = false;
            badge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Place(badge.rectTransform, new Vector2(1f, 1f), offsetFromTopRight, new Vector2(48f, 48f));
            if (_kit.TryArt(badge, ArtIds.Badge))
            {
                badge.rectTransform.sizeDelta = new Vector2(58f, 58f);
            }
            TextMeshProUGUI mark = _kit.Text(badge.transform, "!", 34f, UiStyle.Paper);
            mark.fontStyle = FontStyles.Bold;
            UiKit.Stretch(mark.rectTransform);
            badge.gameObject.SetActive(false);
            return badge.gameObject;
        }

        /// <summary>A resource counter from the kit (picture in a socket, value on the pill) and, for coins, a "+".</summary>
        private void Counter(Transform root, Vector2 anchor, Vector2 position, float width, string art, IconKind fallback,
            Color textColor, Action onClick, bool plus, out TextMeshProUGUI label)
        {
            Image pill = _kit.Counter(root, new Vector2(width, CounterHeight), art, fallback, textColor, plus ? 82f : 0f, out label);
            UiKit.Place(pill.rectTransform, anchor, position, new Vector2(width, CounterHeight));
            if (onClick != null)
            {
                var button = pill.gameObject.AddComponent<Button>();
                button.targetGraphic = pill;
                button.onClick.AddListener(() => onClick());
            }

            if (plus)
            {
                Button add = _kit.Button(pill.transform, "", UiStyle.Secondary, new Vector2(66f, 66f), () => onClick?.Invoke(), IconKind.Plus,
                    textColor: UiStyle.Paper);
                UiKit.Place(add.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(66f, 66f));
            }
        }

        /// <summary>A square side button on the home screen; returns its badge and its root.</summary>
        private (GameObject badge, GameObject root) SideButton(Transform page, string label, IconKind icon, string art, Color tint, Vector2 anchor,
            float side, Action onClick, out TextMeshProUGUI caption, out Image fill, out Image picture)
        {
            Image back = _kit.Panel(page, UiStyle.PanelWarm, 36, "Side " + label);
            bool framed = _kit.Art(ArtIds.FrameTile) != null;
            UiKit.Place(back.rectTransform, anchor, new Vector2(side * (framed ? 122f : 105f), 0f), framed ? new Vector2(SideTile, SideTile) : new Vector2(160f, 170f));
            if (framed)
            {
                _kit.TryFrame(back, ArtIds.FrameTile, SideTile);
            }
            else
            {
                _kit.AddDepth(back, 36);
            }
            var button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => onClick());

            // A vertical fill behind the icon (the Sand Jar shows how full it is).
            fill = _kit.Panel(back.transform, new Color(tint.r, tint.g, tint.b, 0.35f), 36, "Fill");
            fill.raycastTarget = false;
            fill.sprite = _kit.Sprites.White;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillAmount = 0f;
            float inset = framed ? 22f : 10f; // inside the painted tile's brass rim
            UiKit.Stretch(fill.rectTransform, inset, inset, inset, inset);

            Image image = _kit.Icon(back.transform, icon, tint, 84f);
            UiKit.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(84f, 84f));
            if (_kit.TryArt(image, art))
            {
                float iconSize = framed ? 152f : 130f;
                UiKit.Place(image.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, framed ? 2f : 24f), new Vector2(iconSize, iconSize));
                // A warm glow behind the illustration lifts it off the dark button.
                Image glow = UiKit.Rect("ArtGlow", back.transform).gameObject.AddComponent<Image>();
                glow.sprite = _kit.Sprites.SoftCircle(128);
                glow.color = new Color(tint.r, tint.g, tint.b, 0.75f);
                glow.raycastTarget = false;
                UiKit.Place(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, framed ? 2f : 24f), new Vector2(framed ? 178f : 160f, framed ? 178f : 160f));
                glow.transform.SetSiblingIndex(fill.transform.GetSiblingIndex()); // under the jar's fill gauge
            }

            picture = image;
            Transform captionParent = back.transform;
            if (framed)
            {
                // The painted tile holds only the picture; its name sits on a small plank under it.
                Image tag = _kit.Panel(back.transform, UiStyle.PanelWarm, 22, "CaptionPlank");
                tag.raycastTarget = false;
                UiKit.Place(tag.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, -26f), new Vector2(SideTile - 10f, 58f));
                _kit.TryFrame(tag, ArtIds.FramePill, 58f);
                captionParent = tag.transform;
            }

            caption = _kit.Text(captionParent, label, UiStyle.Tiny + 2f, UiStyle.Paper);
            caption.fontStyle = FontStyles.Bold;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.enableAutoSizing = true;
            caption.fontSizeMax = caption.fontSize;
            caption.fontSizeMin = UiStyle.Tiny - 6f;
            if (framed)
            {
                _kit.Outline(caption);
                UiKit.Stretch(caption.rectTransform, 30f, 30f, 4f, 6f);
            }
            else
            {
                UiKit.Place(caption.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(160f, 44f));
            }
            GameObject badge = Badge(back.transform, new Vector2(-6f, -6f));
            return (badge, back.gameObject);
        }

        /// <summary>
        /// The workshop backdrop when it was delivered: the picture fills the width from the top and a fill in its
        /// bottom colour continues it to the tab bar, so a 4:5 picture covers any phone without cropping its shelves.
        /// A light shade keeps white text readable on it.
        /// </summary>
        private void BuildBackdrop(RectTransform root)
        {
            Sprite sprite = _kit.Art(ArtIds.HubBackground);
            if (sprite == null)
            {
                return;
            }

            // A solid fill in the picture's bottom colour, not its stretched last row: on 9:20 phones a stretched row
            // shows as streaks across a third of the screen.
            Image tail = _kit.Fill(root, _kit.BackdropTail.a > 0f ? _kit.BackdropTail : UiStyle.PanelWarm, "BackdropTail");
            tail.raycastTarget = false;
            Rect area = sprite.rect;

            RectTransform top = UiKit.Rect("Backdrop", root);
            top.anchorMin = new Vector2(0f, 1f);
            top.anchorMax = new Vector2(1f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = Vector2.zero;
            var picture = top.gameObject.AddComponent<Image>();
            picture.sprite = sprite;
            picture.raycastTarget = false;
            var fitter = top.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fitter.aspectRatio = area.width / area.height;

            // Melts the picture's bottom edge into the fill, so tall phones show no seam.
            Color tailColor = tail.color;
            var fade = UiKit.Rect("BackdropFade", top).gameObject.AddComponent<Image>();
            fade.sprite = _kit.Sprites.Gradient(new Color(tailColor.r, tailColor.g, tailColor.b, 0f), tailColor);
            fade.raycastTarget = false;
            RectTransform fadeRect = fade.rectTransform;
            fadeRect.anchorMin = new Vector2(0f, 0f);
            fadeRect.anchorMax = new Vector2(1f, 0f);
            fadeRect.pivot = new Vector2(0.5f, 0f);
            fadeRect.anchoredPosition = new Vector2(0f, -2f);
            fadeRect.sizeDelta = new Vector2(0f, BackdropFadeHeight);

            Image shade = _kit.Fill(root, new Color(UiStyle.ShadeWarm.r, UiStyle.ShadeWarm.g, UiStyle.ShadeWarm.b, 0.22f), "BackdropShade");
            shade.raycastTarget = false;
            Image vignette = _kit.Fill(root, new Color(UiStyle.ShadeWarm.r, UiStyle.ShadeWarm.g, UiStyle.ShadeWarm.b, 0.75f), "BackdropVignette");
            vignette.sprite = _kit.Sprites.Vignette;
            vignette.raycastTarget = false;
        }

        /// <summary>A decorative sand-art bottle: cork, neck, a rounded glass body that masks the sand layers; returns the sand container.</summary>
        private RectTransform BuildBottle(RectTransform bottle)
        {
            Sprite glassArt = _kit.Art(ArtIds.BottleGlass);
            if (glassArt != null)
            {
                bottle.sizeDelta = new Vector2(BottleWidth, BottleWidth * glassArt.rect.height / glassArt.rect.width);
                Image hollow = _kit.Panel(bottle, Color.white, 70, "Hollow");
                hollow.raycastTarget = false;
                RectTransform hollowRect = hollow.rectTransform;
                hollowRect.anchorMin = BottleHollowMin;
                hollowRect.anchorMax = BottleHollowMax;
                hollowRect.offsetMin = Vector2.zero;
                hollowRect.offsetMax = Vector2.zero;
                hollow.gameObject.AddComponent<Mask>().showMaskGraphic = false;
                RectTransform paintedSand = UiKit.Stretch(UiKit.Rect("Sand", hollow.transform));
                var glassImage = UiKit.Stretch(UiKit.Rect("Glass", bottle)).gameObject.AddComponent<Image>();
                glassImage.sprite = glassArt;
                glassImage.preserveAspect = true;
                glassImage.raycastTarget = false;
                return paintedSand;
            }

            var glass = new Color(1f, 1f, 1f, 0.16f);
            Image neck = _kit.Panel(bottle, glass, 30, "Neck");
            UiKit.Place(neck.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(160f, 130f));
            Image cork = _kit.Panel(bottle, new Color(0.62f, 0.42f, 0.25f), 22, "Cork");
            UiKit.Place(cork.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(190f, 76f));
            _kit.AddDepth(cork, 22);

            Image body = _kit.Panel(bottle, Color.white, 120, "Body");
            UiKit.Place(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, BodyHeight * 0.5f), new Vector2(BottleWidth, BodyHeight));
            var mask = body.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            body.color = glass;
            _kit.AddDepth(body, 120);
            RectTransform sand = UiKit.Stretch(UiKit.Rect("Sand", body.transform));

            Image shine = _kit.Panel(bottle, new Color(1f, 1f, 1f, 0.28f), 20, "Shine");
            shine.raycastTarget = false;
            UiKit.Place(shine.rectTransform, new Vector2(0.5f, 0f), new Vector2(-BottleWidth * 0.33f, BodyHeight * 0.55f), new Vector2(36f, BodyHeight * 0.55f));
            return sand;
        }

        /// <summary>Seconds until the pour started by the last <see cref="SetHome"/> settles; 0 when nothing pours.</summary>
        public float PourRemaining => _pour.isAlive ? Mathf.Max(0f, _pourEnds - Time.unscaledTime) : 0f;

        /// <summary>The chapter bar (or, for a full bottle, the chest button), optionally popping the chest in.</summary>
        private void ShowProgress(int filled, int total, bool chestReady, bool pop)
        {
            _chapterProgress.text = $"{filled} / {total}";
            SetBar(total == 0 ? 0f : filled / (float)total);
            _progressFill.transform.parent.gameObject.SetActive(!chestReady);
            _chest.gameObject.SetActive(chestReady);
            Tween.StopAll(onTarget: _chest.transform);
            _chest.transform.localScale = Vector3.one;
            if (!chestReady)
            {
                return;
            }

            if (pop)
            {
                // The full bottle turns into a reward: the chest springs out of a burst of light, then breathes.
                _chest.transform.localScale = Vector3.zero;
                Tween.Scale(_chest.transform, Vector3.one, 0.45f, Ease.OutBack)
                    .OnComplete(_chest.transform, t => Tween.Scale(t, Vector3.one * 1.06f, 0.6f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo));
                Burst(_chest.transform.position);
                return;
            }

            Tween.Scale(_chest.transform, Vector3.one * 1.06f, 0.6f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
        }

        private void SetBar(float share)
        {
            float width = ((RectTransform)_progressFill.transform.parent).rect.width;
            if (width <= 0f)
            {
                width = 460f;
            }

            _progressFill.rectTransform.offsetMax = new Vector2(6f + Mathf.Max(0f, (width - 12f) * Mathf.Clamp01(share)), -6f);
            _progressFill.gameObject.SetActive(share > 0f);
        }

        /// <summary>
        /// Pours a won layer in: a stream of its sand falls from the neck while the layer rises from nothing and its
        /// mound swells; on landing the bottle gives a small bump and the chapter bar fills to the new count.
        /// </summary>
        private void StartPour(int index, Color colour, int before, int filled, int total, bool chestReady)
        {
            RectTransform rect = _layers[index].rectTransform;
            var mound = (RectTransform)rect.GetChild(0);
            float width = rect.sizeDelta.x;
            float height = rect.sizeDelta.y;
            float bottom = rect.anchoredPosition.y;
            float hidden = Mathf.Max(0f, -bottom); // the bottom layer starts below the hollow: grow from what shows
            rect.sizeDelta = new Vector2(width, hidden);
            mound.localScale = new Vector3(1f, 0f, 1f);

            if (_stream == null)
            {
                _stream = UiKit.Rect("Stream", _sand).gameObject.AddComponent<Image>();
                _stream.sprite = _kit.Sprites.SandGrain;
                _stream.type = Image.Type.Tiled;
                _stream.pixelsPerUnitMultiplier = GrainTile;
                _stream.raycastTarget = false;
                // A soft puff where the stream hits the sand, so it reads as landing rather than a rigid bar.
                Image splash = UiKit.Rect("Splash", _stream.transform).gameObject.AddComponent<Image>();
                splash.sprite = _kit.Sprites.SoftCircle(64);
                splash.raycastTarget = false;
                RectTransform splashRect = splash.rectTransform;
                splashRect.anchorMin = new Vector2(0.5f, 0f);
                splashRect.anchorMax = new Vector2(0.5f, 0f);
                splashRect.pivot = new Vector2(0.5f, 0.5f);
                splashRect.anchoredPosition = Vector2.zero;
                splashRect.sizeDelta = new Vector2(StreamWidth * 5.5f, StreamWidth * 2.4f);
            }

            RectTransform stream = _stream.rectTransform;
            stream.SetAsLastSibling(); // over the layers; the glass picture lies outside the mask, over everything
            stream.anchorMin = new Vector2(0.5f, 1f);
            stream.anchorMax = new Vector2(0.5f, 1f);
            stream.pivot = new Vector2(0.5f, 1f);
            stream.anchoredPosition = new Vector2(rect.anchoredPosition.x * 0.5f, 0f);
            stream.sizeDelta = Vector2.zero;
            _stream.color = colour;
            var puff = (RectTransform)stream.GetChild(0);
            puff.GetComponent<Image>().color = Color.Lerp(colour, Color.white, 0.35f);
            float streamX = stream.anchoredPosition.x;
            _stream.gameObject.SetActive(false);

            float sandHeight = _sand.rect.height > 0f ? _sand.rect.height : BodyHeight;
            float share = 1f / Mathf.Max(1, total);
            _pourEnds = Time.unscaledTime + PourDelay + PourTime;
            _pour = Sequence.Create()
                .ChainDelay(PourDelay)
                .ChainCallback(() =>
                {
                    _stream.gameObject.SetActive(true);
                    SandPouring?.Invoke();
                })
                .Chain(Tween.Custom(0f, 1f, PourTime, t =>
                {
                    float h = hidden + (height - hidden) * t;
                    rect.sizeDelta = new Vector2(width, h);
                    mound.localScale = new Vector3(1f, Mathf.Clamp01(t * 2.5f), 1f);
                    float thin = t > 0.8f ? Mathf.InverseLerp(1f, 0.8f, t) : Mathf.Clamp01(t * 8f); // the stream starts and tails off
                    stream.sizeDelta = new Vector2(StreamWidth * thin, Mathf.Max(0f, sandHeight - bottom - h));
                    stream.anchoredPosition = new Vector2(streamX + Mathf.Sin(t * 37f) * 1.5f, 0f); // a slight sway
                    float wobble = 1f + 0.18f * Mathf.Sin(t * 53f);
                    puff.localScale = new Vector3(wobble * Mathf.Max(0.2f, thin), (2f - wobble) * Mathf.Max(0.2f, thin), 1f);
                }, Ease.OutQuad))
                .ChainCallback(() =>
                {
                    _stream.gameObject.SetActive(false);
                    rect.sizeDelta = new Vector2(width, height);
                    mound.localScale = Vector3.one;
                    SandLanded?.Invoke();
                    Tween.StopAll(onTarget: _heroContent);
                    _heroContent.localScale = Vector3.one;
                    Tween.PunchScale(_heroContent, new Vector3(0.035f, -0.025f, 0f), 0.35f, frequency: 6);
                    _chapterProgress.text = $"{filled} / {total}";
                    if (chestReady)
                    {
                        ShowProgress(filled, total, true, true);
                        BottleFull?.Invoke();
                        return;
                    }

                    _barTween = Tween.Custom(before * share, filled * share, BarFillTime, SetBar, Ease.OutCubic);
                });
        }

        private void StopPour()
        {
            if (_pour.isAlive)
            {
                _pour.Stop();
            }

            if (_barTween.isAlive)
            {
                _barTween.Stop();
            }

            if (_stream != null)
            {
                _stream.gameObject.SetActive(false);
            }
        }

        /// <summary>A soft ring of light that swells and fades at a point (the chest popping out).</summary>
        private void Burst(Vector3 position)
        {
            if (_chestGlow == null)
            {
                _chestGlow = UiKit.Rect("ChestGlow", _heroContent).gameObject.AddComponent<Image>();
                _chestGlow.sprite = _kit.Sprites.SoftCircle(128);
                _chestGlow.raycastTarget = false;
                _chestGlow.rectTransform.sizeDelta = new Vector2(360f, 360f);
            }

            Transform glow = _chestGlow.transform;
            glow.SetSiblingIndex(_chest.transform.GetSiblingIndex()); // just under the chest
            glow.position = position;
            _chestGlow.gameObject.SetActive(true);
            Tween.StopAll(onTarget: glow);
            Tween.StopAll(onTarget: _chestGlow);
            glow.localScale = Vector3.one * 0.3f;
            _chestGlow.color = new Color(1f, 0.85f, 0.4f, 0.95f);
            Tween.Scale(glow, Vector3.one * 2.4f, 0.8f, Ease.OutCubic);
            Tween.Alpha(_chestGlow, 0f, 0.8f, Ease.InQuad).OnComplete(_chestGlow, g => g.gameObject.SetActive(false));
        }

        /// <summary>
        /// One layer per level of the chapter, bottom up; hidden for levels not won yet (alpha 0). Each layer has an
        /// elliptic dome on top and lower layers draw last, so every boundary reads as a soft mound of sand.
        /// </summary>
        private void FillBottle(Color[] layers)
        {
            while (_layers.Count < layers.Length)
            {
                // Painted sand: tiled grain in the body, a grained mound with a lit rim on top.
                Image layer = _kit.Fill(_sand, Color.clear, "Layer");
                layer.sprite = _kit.Sprites.SandGrain;
                layer.type = Image.Type.Tiled;
                layer.pixelsPerUnitMultiplier = GrainTile;
                layer.raycastTarget = false;
                Image dome = _kit.Fill(layer.transform, Color.white, "Dome");
                dome.sprite = _kit.Sprites.SandMound;
                dome.raycastTarget = false;
                _layers.Add(layer);
            }

            float inner = (_sand.rect.height > 0f ? _sand.rect.height : BodyHeight) - 24f;
            float step = layers.Length == 0 ? 0f : inner / layers.Length;
            float bulge = step * 0.4f;
            for (int i = 0; i < _layers.Count; i++)
            {
                Image layer = _layers[i];
                bool used = i < layers.Length && layers[i].a > 0f;
                layer.gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }

                layer.color = layers[i];
                Image dome = layer.transform.GetChild(0).GetComponent<Image>();
                dome.color = layers[i];
                float bottom = i == 0 ? -60f : 12f + i * step - 4f;
                float top = 12f + (i + 1) * step;
                RectTransform rect = layer.rectTransform;
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(1f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2((i % 2 == 0 ? 1f : -1f) * 14f, bottom);
                rect.sizeDelta = new Vector2(40f, top - bottom);
                RectTransform domeRect = dome.rectTransform;
                domeRect.anchorMin = new Vector2(0f, 1f);
                domeRect.anchorMax = new Vector2(1f, 1f);
                domeRect.pivot = new Vector2(0.5f, 0.5f);
                domeRect.anchoredPosition = Vector2.zero;
                domeRect.sizeDelta = new Vector2(-30f, bulge * 2f);
                rect.SetSiblingIndex(_layers.Count - 1 - i); // lower layers draw last: each boundary is a mound
            }
        }
    }
}
