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

        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _level;
        private readonly TextMeshProUGUI _moves;
        private readonly Image _movesPill;
        private readonly TextMeshProUGUI _flips;
        private readonly RectTransform _flipsPill;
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
            Button home = kit.Button(root, "", UiStyle.Paper, new Vector2(120f, 120f), () => HomeClicked?.Invoke(), IconKind.Close, textColor: tileInk, art: ArtIds.TabHome);
            kit.TryFrame(UiKit.BackOf(home), ArtIds.FrameTile, 120f);
            UiKit.Place(home.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(100f, -110f), new Vector2(120f, 120f));
            Button restart = kit.Button(root, "", UiStyle.Paper, new Vector2(120f, 120f), () => RestartClicked?.Invoke(), IconKind.Retry, textColor: tileInk);
            kit.TryFrame(UiKit.BackOf(restart), ArtIds.FrameTile, 120f);
            UiKit.Place(restart.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-100f, -110f), new Vector2(120f, 120f));

            _level = kit.Text(root, "Level 1", UiStyle.Heading, UiStyle.Paper);
            _level.fontStyle = FontStyles.Bold;
            UiKit.Place(_level.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(600f, 80f));

            _movesPill = kit.Panel(root, UiStyle.PanelDark, 40, "MovesPill");
            _movesFramed = kit.TryFrame(_movesPill, ArtIds.FramePill, 96f);
            UiKit.Place(_movesPill.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, -190f), new Vector2(330f, 96f));
            _moves = kit.Text(_movesPill.transform, "Moves 0", UiStyle.Body, UiStyle.Paper);
            _moves.fontStyle = FontStyles.Bold;
            kit.Outline(_moves);
            UiKit.Stretch(_moves.rectTransform);

            // Flips and coins are the same counter as in the hub: the picture in a socket, the value on the pill.
            _flipsPill = kit.Counter(root, new Vector2(230f, 96f), ArtIds.QuestFlip, IconKind.Flip, UiStyle.Paper, 0f, out _flips).rectTransform;
            UiKit.Place(_flipsPill, new Vector2(0.5f, 1f), new Vector2(205f, -190f), new Vector2(230f, 96f));

            Image coins = kit.Counter(root, new Vector2(230f, 84f), ArtIds.Coin, IconKind.Coin, UiStyle.Paper, 0f, out _coins);
            UiKit.Place(coins.rectTransform, new Vector2(1f, 1f), new Vector2(-150f, -300f), new Vector2(230f, 84f));
            var coinsButton = coins.gameObject.AddComponent<Button>();
            coinsButton.targetGraphic = coins;
            coinsButton.onClick.AddListener(() => CoinsClicked?.Invoke());

            string[] names = { "Undo", "Glass", "Hint" };
            IconKind[] icons = { IconKind.Undo, IconKind.Plus, IconKind.Bulb };
            string[] art = { ArtIds.BoosterUndo, ArtIds.BoosterGlass, ArtIds.BoosterHint };
            for (int i = 0; i < 3; i++)
            {
                var kind = (BoosterKind)i;
                Button button = kit.Button(root, "", UiStyle.Paper, new Vector2(230f, 200f), () => BoosterClicked?.Invoke(kind));
                bool framed = kit.TryFrame(UiKit.BackOf(button), ArtIds.FrameTile, 200f);
                var rect = button.GetComponent<RectTransform>();
                UiKit.Place(rect, new Vector2(0.5f, 0f), new Vector2((i - 1) * 270f, 170f), new Vector2(230f, 200f));
                Destroy<HorizontalLayoutGroup>(button.gameObject);
                Image icon = kit.Icon(rect, icons[i], UiStyle.Ink, 96f);
                UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(96f, 96f));
                if (kit.TryArt(icon, art[i]))
                {
                    UiKit.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 32f), new Vector2(140f, 140f));
                }

                TextMeshProUGUI label = kit.Text(rect, names[i], UiStyle.Small, framed ? UiStyle.Paper : UiStyle.Ink);
                UiKit.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(220f, 50f));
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
            _flips.text = left.ToString();
            _flips.color = left > 0 ? UiStyle.Paper : UiStyle.Muted;
        }

        public void SetCoins(int coins) => _coins.text = coins.ToString();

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
