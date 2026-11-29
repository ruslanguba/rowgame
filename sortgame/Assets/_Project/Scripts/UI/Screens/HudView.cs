using System;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta.Economy;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>In-level HUD: level, moves and flips counters, coins, home/restart and the booster bar.</summary>
    public sealed class HudView
    {
        private const int LowMovesWarning = 3;

        // Two rows at the top: home | title | restart on one axis, then the counters centred as a group.
        private const float TopRowY = -100f;
        private const float TopTile = 136f;
        private const float TopTileX = 100f;             // tile centre from the screen edge
        private const float CounterRowY = -232f;
        private const float CounterRowHeight = 96f;
        private const float CounterSocketOverhang = 60f; // a counter's socket sticks out this far left of its pill
        private const float CounterGap = 36f;
        private const float MovesWidth = 330f;
        private const float FlipsWidth = 230f;
        private const float CoinsWidth = 250f;

        // The booster bar: three framed tiles, each with its picture inside the rim above its name.
        private const float BoosterWidth = 270f;
        private const float BoosterHeight = 250f;
        private const float BoosterStep = 300f;
        private const float BoosterY = 178f;        // tile centre above the bottom edge
        private const float BoosterIcon = 146f;
        private const float BoosterIconY = 24f;     // picture centre above the tile centre
        private const float BoosterLabelY = 42f;    // name centre above the tile bottom

        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _level;
        private readonly TextMeshProUGUI _moves;
        private readonly Image _movesPill;
        private readonly TextMeshProUGUI _flips;
        private readonly RectTransform _flipsPill;
        private readonly RectTransform _coinsPill;
        private readonly TextMeshProUGUI _coins;
        private readonly TextMeshProUGUI[] _boosterCounts = new TextMeshProUGUI[3];
        private readonly Image[] _boosterBadges = new Image[3];
        private readonly GameObject[] _boosterPlus = new GameObject[3];
        private readonly Button[] _boosterButtons = new Button[3];
        private readonly bool _movesFramed;
        private int _lastMoves = -1;

        public event Action HomeClicked;
        public event Action RestartClicked;
        public event Action CoinsClicked;
        public event Action<BoosterKind> BoosterClicked;

        public HudView(UiKit kit, Transform canvas)
        {
            RectTransform root = UiKit.Stretch(UiKit.Rect("Hud", canvas));
            _group = UiKit.Group(root);

            Color? tileInk = kit.Art(ArtIds.FrameTile) != null ? UiStyle.Paper : (Color?)null; // light icons on the walnut tile
            // Leaving the level is the brass "close" glyph: the Home tab's hourglass read as a mystery button here.
            Button home = kit.Button(root, "", UiStyle.Paper, new Vector2(TopTile, TopTile), () => HomeClicked?.Invoke(), IconKind.Close, textColor: tileInk);
            kit.TryFrame(UiKit.BackOf(home), ArtIds.FrameTile, TopTile);
            UiKit.Place(home.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(TopTileX, TopRowY), new Vector2(TopTile, TopTile));
            Button restart = kit.Button(root, "", UiStyle.Paper, new Vector2(TopTile, TopTile), () => RestartClicked?.Invoke(), IconKind.Retry, textColor: tileInk);
            kit.TryFrame(UiKit.BackOf(restart), ArtIds.FrameTile, TopTile);
            UiKit.Place(restart.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-TopTileX, TopRowY), new Vector2(TopTile, TopTile));

            // The title sits on the same axis as the two tiles, between them.
            _level = kit.Text(root, "Level 1", UiStyle.Heading, UiStyle.Paper);
            _level.fontStyle = FontStyles.Bold;
            _level.textWrappingMode = TextWrappingModes.NoWrap;
            _level.enableAutoSizing = true;
            _level.fontSizeMax = UiStyle.Heading;
            _level.fontSizeMin = UiStyle.Body;
            kit.Outline(_level);
            UiKit.Place(_level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, TopRowY),
                new Vector2(1080f - 2f * (TopTileX + TopTile * 0.5f) - 40f, TopTile));

            _movesPill = kit.Panel(root, UiStyle.PanelDark, 40, "MovesPill");
            _movesFramed = kit.TryFrame(_movesPill, ArtIds.FramePill, CounterRowHeight);
            _movesPill.rectTransform.sizeDelta = new Vector2(MovesWidth, CounterRowHeight);
            _moves = kit.Text(_movesPill.transform, "Moves 0", UiStyle.Body, UiStyle.Paper);
            _moves.fontStyle = FontStyles.Bold;
            kit.Outline(_moves);
            UiKit.Stretch(_moves.rectTransform);

            // Flips and coins are the same counter as in the hub: the picture in a socket, the value on the pill.
            _flipsPill = kit.Counter(root, new Vector2(FlipsWidth, CounterRowHeight), ArtIds.QuestFlip, IconKind.Flip, UiStyle.Paper, 0f, out _flips).rectTransform;
            Image coins = kit.Counter(root, new Vector2(CoinsWidth, CounterRowHeight), ArtIds.Coin, IconKind.Coin, UiStyle.Paper, 0f, out _coins);
            _coinsPill = coins.rectTransform;
            LayoutCounterRow();
            var coinsButton = coins.gameObject.AddComponent<Button>();
            coinsButton.targetGraphic = coins;
            coinsButton.onClick.AddListener(() => CoinsClicked?.Invoke());

            string[] names = { "Undo", "Glass", "Hint" };
            IconKind[] icons = { IconKind.Undo, IconKind.Plus, IconKind.Bulb };
            string[] art = { ArtIds.BoosterUndo, ArtIds.BoosterGlass, ArtIds.BoosterHint };
            for (int i = 0; i < 3; i++)
            {
                var kind = (BoosterKind)i;
                Button button = kit.Button(root, "", UiStyle.Paper, new Vector2(BoosterWidth, BoosterHeight), () => BoosterClicked?.Invoke(kind));
                bool framed = kit.TryFrame(UiKit.BackOf(button), ArtIds.FrameTile, BoosterHeight);
                var rect = button.GetComponent<RectTransform>();
                UiKit.Place(rect, new Vector2(0.5f, 0f), new Vector2((i - 1) * BoosterStep, BoosterY), new Vector2(BoosterWidth, BoosterHeight));
                Destroy<HorizontalLayoutGroup>(button.gameObject);
                // The picture fills the space inside the brass rim above the name, never over the rim or the name.
                Image icon = kit.Icon(rect, icons[i], UiStyle.Ink, 108f);
                UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, BoosterIconY), new Vector2(108f, 108f));
                if (kit.TryArt(icon, art[i]))
                {
                    UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, BoosterIconY), new Vector2(BoosterIcon, BoosterIcon));
                }

                TextMeshProUGUI label = kit.Text(rect, names[i], UiStyle.Small, framed ? UiStyle.Paper : UiStyle.Ink);
                label.fontStyle = FontStyles.Bold;
                if (framed)
                {
                    kit.Outline(label);
                }
                UiKit.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, BoosterLabelY), new Vector2(BoosterWidth - 40f, 50f));
                // The owned count on the painted red badge; with none left, a small green "+" button instead.
                Image badge = kit.Panel(rect, UiStyle.Accent, 28, "Badge");
                badge.raycastTarget = false;
                UiKit.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(-20f, -16f), new Vector2(84f, 64f));
                bool paintedBadge = kit.TryArt(badge, ArtIds.Badge);
                if (paintedBadge)
                {
                    UiKit.Place(badge.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(76f, 76f));
                }
                TextMeshProUGUI count = kit.Text(badge.transform, "0", UiStyle.Small, Color.white);
                count.fontStyle = FontStyles.Bold;
                if (paintedBadge)
                {
                    kit.Outline(count);
                }
                UiKit.Stretch(count.rectTransform, 0f, 0f, 0f, 4f);

                Image plus = kit.Panel(rect, UiStyle.Secondary, 28, "Plus");
                plus.raycastTarget = false;
                kit.TryFrame(plus, ArtIds.ButtonGreen, 68f);
                UiKit.Place(plus.rectTransform, new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(68f, 68f));
                Image plusIcon = kit.Icon(plus.transform, IconKind.Plus, UiStyle.Paper, 40f);
                UiKit.Place(plusIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
                plus.gameObject.SetActive(false);

                _boosterButtons[i] = button;
                _boosterBadges[i] = badge;
                _boosterPlus[i] = plus.gameObject;
                _boosterCounts[i] = count;
            }

            UiKit.Show(_group, false, 0f);
        }

        public void Show(bool visible) => UiKit.Show(_group, visible);

        public void SetLevel(int number) => _level.text = $"Level {number}";

        public void SetTitle(string title) => _level.text = title;

        public void SetMoves(int left)
        {
            _moves.text = $"Moves {left}";
            bool low = left <= LowMovesWarning;
            _movesPill.color = low ? UiStyle.Accent : _movesFramed ? Color.white : UiStyle.PanelDark;
            if (_lastMoves >= 0 && left != _lastMoves && _movesPill.gameObject.activeInHierarchy)
            {
                Transform t = _movesPill.transform;
                Tween.StopAll(onTarget: t);
                t.localScale = Vector3.one;
                Tween.PunchScale(t, Vector3.one * (low ? 0.18f : 0.08f), 0.25f, frequency: 4);
            }

            _lastMoves = left;
        }

        public void ResetCounters() => _lastMoves = -1;

        public void SetFlips(int left, bool visible)
        {
            _flipsPill.gameObject.SetActive(visible);
            LayoutCounterRow(); // the row re-centres on what is shown: moves and coins, or moves, flips and coins
            _flips.text = left.ToString();
            _flips.color = left > 0 ? UiStyle.Paper : UiStyle.Muted;
        }

        public void SetCoins(int coins) => _coins.text = coins.ToString();

        /// <summary>Centres the visible counters as one group on the second row, evenly spaced.</summary>
        private void LayoutCounterRow()
        {
            var items = new System.Collections.Generic.List<(RectTransform rect, float width, float overhang)>
            {
                (_movesPill.rectTransform, MovesWidth, 0f)
            };
            if (_flipsPill.gameObject.activeSelf)
            {
                items.Add((_flipsPill, FlipsWidth, CounterSocketOverhang));
            }

            items.Add((_coinsPill, CoinsWidth, CounterSocketOverhang));
            float total = CounterGap * (items.Count - 1);
            foreach (var item in items)
            {
                total += item.overhang + item.width;
            }

            float x = -total * 0.5f;
            foreach (var item in items)
            {
                x += item.overhang;
                UiKit.Place(item.rect, new Vector2(0.5f, 1f), new Vector2(x + item.width * 0.5f, CounterRowY), new Vector2(item.width, CounterRowHeight));
                x += item.width + CounterGap;
            }
        }

        /// <summary>Screen-space anchor the reward coins fly to.</summary>
        public RectTransform CoinsTarget => (RectTransform)_coins.transform.parent;

        /// <summary>Rolls the counter from <paramref name="from"/> to <paramref name="to"/> and bumps the pill.</summary>
        public void RollCoins(int from, int to, float duration)
        {
            Tween.StopAll(onTarget: _coins);
            Tween.Custom(_coins, from, to, duration, (label, value) => label.text = Mathf.RoundToInt(value).ToString(), Ease.OutQuad);
            Transform pill = CoinsTarget;
            Tween.StopAll(onTarget: pill);
            pill.localScale = Vector3.one;
            Tween.PunchScale(pill, Vector3.one * 0.15f, 0.3f, frequency: 4);
        }

        /// <summary>Shows the owned count, or a "+" badge when the player has none and must buy.</summary>
        public void SetBooster(BoosterKind kind, int count)
        {
            int i = (int)kind;
            _boosterCounts[i].text = count.ToString();
            _boosterBadges[i].gameObject.SetActive(count > 0);
            _boosterPlus[i].SetActive(count <= 0);
        }

        public RectTransform BoosterRect(BoosterKind kind) => _boosterButtons[(int)kind].GetComponent<RectTransform>();

        private static void Destroy<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            if (component != null)
            {
                UnityEngine.Object.DestroyImmediate(component);
            }
        }
    }
}
