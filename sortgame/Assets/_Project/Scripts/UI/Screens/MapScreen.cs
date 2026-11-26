using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta.Progress;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>
    /// Level map: a winding path of level nodes with stars, the wallet and lives, the shop and a big play
    /// button for the next level.
    /// </summary>
    public sealed class MapScreen
    {
        private const float NodeSize = 150f;
        private const float RowStep = 210f;
        private const int Columns = 4;

        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly RectTransform _content;
        private readonly ScrollRect _scroll;
        private readonly TextMeshProUGUI _coins;
        private readonly TextMeshProUGUI _lives;
        private readonly TextMeshProUGUI _livesTimer;
        private readonly TextMeshProUGUI _play;
        private readonly TextMeshProUGUI _stars;
        private readonly Image _sound;
        private readonly Transform _playButton;
        private readonly List<Node> _nodes = new List<Node>();

        public event Action<int> LevelClicked;
        public event Action PlayClicked;
        public event Action ShopClicked;
        public event Action SoundClicked;
        public event Action LivesClicked;

        public MapScreen(UiKit kit, Transform canvas)
        {
            _kit = kit;
            RectTransform root = UiKit.Stretch(UiKit.Rect("Map", canvas));
            _group = UiKit.Group(root);

            TextMeshProUGUI title = kit.Text(root, "Sandflip", UiStyle.Title * 1.3f, UiStyle.Paper);
            title.fontStyle = FontStyles.Bold;
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 120f));
            TextMeshProUGUI subtitle = kit.Text(root, "hourglass sort", UiStyle.Body, UiStyle.Gold);
            UiKit.Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -235f), new Vector2(900f, 60f));

            Button lives = kit.Button(root, "5", UiStyle.PanelDark, new Vector2(300f, 96f), () => LivesClicked?.Invoke(), IconKind.Heart, UiStyle.Body, UiStyle.Accent);
            UiKit.Place(lives.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(190f, -340f), new Vector2(300f, 96f));
            _lives = UiKit.LabelOf(lives);
            _livesTimer = kit.Text(root, "", UiStyle.Small, UiStyle.Paper);
            UiKit.Place(_livesTimer.rectTransform, new Vector2(0f, 1f), new Vector2(190f, -415f), new Vector2(300f, 50f));

            Button coins = kit.Button(root, "0", UiStyle.PanelDark, new Vector2(300f, 96f), () => ShopClicked?.Invoke(), IconKind.Coin, UiStyle.Body, UiStyle.Gold);
            UiKit.Place(coins.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-190f, -340f), new Vector2(300f, 96f));
            _coins = UiKit.LabelOf(coins);

            Button sound = kit.Button(root, "Sound", UiStyle.Paper, new Vector2(190f, 84f), () => SoundClicked?.Invoke(), null, UiStyle.Small);
            UiKit.Place(sound.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(130f, -90f), new Vector2(190f, 84f));
            _sound = sound.GetComponent<Image>();

            _stars = kit.Text(root, "", UiStyle.Body, UiStyle.Gold);
            UiKit.Place(_stars.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(300f, 70f));

            RectTransform viewport = UiKit.Rect("Viewport", root);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(40f, 330f);
            viewport.offsetMax = new Vector2(-40f, -470f);
            viewport.gameObject.AddComponent<RectMask2D>();
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            _content = UiKit.Rect("Content", viewport);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _scroll = viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.viewport = viewport;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 40f;

            Button play = kit.Button(root, "Play", UiStyle.Primary, new Vector2(640f, 170f), () => PlayClicked?.Invoke(), IconKind.Play, UiStyle.Heading);
            UiKit.Place(play.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0f, 170f), new Vector2(640f, 170f));
            _play = UiKit.LabelOf(play);
            _playButton = play.transform;

            UiKit.Show(_group, false, 0f);
        }

        public void Show(bool visible)
        {
            UiKit.Show(_group, visible);
            Tween.StopAll(onTarget: _playButton);
            _playButton.localScale = Vector3.one;
            if (visible)
            {
                // Restarted on every show: a click's press bounce stops tweens on the button.
                Tween.Scale(_playButton, Vector3.one * 1.04f, 0.8f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
            }
        }

        public void Build(int levelCount)
        {
            foreach (Node node in _nodes)
            {
                UnityEngine.Object.Destroy(node.Root.gameObject);
            }

            _nodes.Clear();
            int rows = Mathf.CeilToInt(levelCount / (float)Columns);
            _content.sizeDelta = new Vector2(0f, rows * RowStep + 120f);
            for (int i = 0; i < levelCount; i++)
            {
                _nodes.Add(CreateNode(i));
            }
        }

        public void Refresh(ProgressService progress, int coins, int lives, int maxLives, TimeSpan nextLife, bool muted)
        {
            _coins.text = coins.ToString();
            SetLives(lives, maxLives, nextLife);
            _stars.text = $"{progress.TotalStars} stars";
            _sound.color = muted ? UiStyle.Muted : UiStyle.Paper;
            int current = progress.HighestUnlocked;
            _play.text = $"Level {current + 1}";
            for (int i = 0; i < _nodes.Count; i++)
            {
                Node node = _nodes[i];
                bool unlocked = progress.IsUnlocked(i);
                node.Button.interactable = unlocked;
                node.Disc.color = i == current ? UiStyle.Primary : unlocked ? UiStyle.Paper : new Color(0.45f, 0.40f, 0.55f);
                node.Label.gameObject.SetActive(unlocked);
                node.Lock.gameObject.SetActive(!unlocked);
                int stars = progress.BestStars(i);
                for (int s = 0; s < node.Stars.Length; s++)
                {
                    node.Stars[s].gameObject.SetActive(unlocked && i != current || stars > 0);
                    node.Stars[s].color = s < stars ? UiStyle.Gold : new Color(1f, 1f, 1f, 0.25f);
                }

                Tween.StopAll(onTarget: node.Disc.transform);
                node.Disc.transform.localScale = Vector3.one;
                if (i == current)
                {
                    Tween.Scale(node.Disc.transform, Vector3.one * 1.1f, 0.6f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
                }
            }

            ScrollTo(current);
        }

        public void SetLives(int lives, int maxLives, TimeSpan nextLife)
        {
            _lives.text = lives >= maxLives ? $"{lives} Full" : lives.ToString();
            _livesTimer.text = lives >= maxLives ? "" : $"+1 in {UiKit.FormatTime(nextLife)}";
        }

        private void ScrollTo(int level)
        {
            if (_nodes.Count == 0)
            {
                return;
            }

            float row = level / Columns;
            float rows = Mathf.Max(1f, Mathf.Ceil(_nodes.Count / (float)Columns) - 1f);
            _scroll.verticalNormalizedPosition = Mathf.Clamp01(1f - row / rows);
        }

        private Node CreateNode(int index)
        {
            int row = index / Columns;
            int col = index % Columns;
            if (row % 2 == 1)
            {
                col = Columns - 1 - col; // snake path
            }

            RectTransform root = UiKit.Rect("Level" + (index + 1), _content);
            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.sizeDelta = new Vector2(NodeSize, NodeSize + 50f);
            float x = (col - (Columns - 1) * 0.5f) * 230f + (row % 2 == 0 ? -20f : 20f);
            root.anchoredPosition = new Vector2(x, -100f - row * RowStep);

            RectTransform discRect = UiKit.Place(UiKit.Rect("Disc", root), new Vector2(0.5f, 1f),
                new Vector2(0f, -NodeSize * 0.5f), new Vector2(NodeSize, NodeSize));
            Image disc = discRect.gameObject.AddComponent<Image>();
            disc.sprite = _kit.Sprites.Circle(128);
            _kit.AddDepth(disc, 64); // a circle is a rounded rect whose radius is half its size
            var button = discRect.gameObject.AddComponent<Button>();
            button.targetGraphic = disc;
            int captured = index;
            button.onClick.AddListener(() => LevelClicked?.Invoke(captured));

            TextMeshProUGUI label = _kit.Text(discRect, (index + 1).ToString(), UiStyle.Heading, UiStyle.Ink);
            label.fontStyle = FontStyles.Bold;
            UiKit.Stretch(label.rectTransform);
            Image lockIcon = _kit.Icon(discRect, IconKind.Lock, UiStyle.Paper, 64f);
            UiKit.Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            var stars = new Image[ProgressService.MaxStars];
            for (int s = 0; s < stars.Length; s++)
            {
                stars[s] = _kit.Icon(root, IconKind.Star, UiStyle.Gold, 44f);
                UiKit.Place(stars[s].rectTransform, new Vector2(0.5f, 0f), new Vector2((s - 1) * 44f, -6f), new Vector2(44f, 44f));
            }

            return new Node(root, disc, button, label, lockIcon, stars);
        }

        private sealed class Node
        {
            public RectTransform Root { get; }
            public Image Disc { get; }
            public Button Button { get; }
            public TextMeshProUGUI Label { get; }
            public Image Lock { get; }
            public Image[] Stars { get; }

            public Node(RectTransform root, Image disc, Button button, TextMeshProUGUI label, Image lockIcon, Image[] stars)
            {
                Root = root;
                Disc = disc;
                Button = button;
                Label = label;
                Lock = lockIcon;
                Stars = stars;
            }
        }
    }
}
