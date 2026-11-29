using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Config;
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
    /// The level path, opened from the hub's "Levels" button: a winding path of level nodes with stars, a back
    /// button and a play button for the next level. The wallet and lives live on the hub's top strip.
    /// </summary>
    public sealed class MapScreen
    {
        private const float NodeSize = 150f;
        private const float RowStep = 250f;       // a node, its stars and air before the next row
        private const float StarSize = 66f;
        private const float StarStep = 60f;
        private const float StarSink = 8f;        // the stars sit on the token's lower rim, not below it
        private const float StarArc = 12f;        // the outer stars rise, following the round token
        private const int Columns = 4;

        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly RectTransform _content;
        private readonly ScrollRect _scroll;
        private readonly TextMeshProUGUI _play;
        private readonly TextMeshProUGUI _stars;
        private readonly Transform _playButton;
        private readonly List<Node> _nodes = new List<Node>();

        public event Action<int> LevelClicked;
        public event Action PlayClicked;
        public event Action BackClicked;

        public MapScreen(UiKit kit, Transform canvas)
        {
            _kit = kit;
            RectTransform root = UiKit.Stretch(UiKit.Rect("Map", canvas));
            _group = UiKit.Group(root);
            kit.Fill(root, UiStyle.ShadeWarm, "Shade"); // opaque: in linear space even 3 % of the hub shows through the dark

            TextMeshProUGUI title = kit.Text(root, "Levels", UiStyle.Title, UiStyle.Paper);
            title.fontStyle = FontStyles.Bold;
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(700f, 110f));

            Button back = kit.Button(root, "", UiStyle.Paper, new Vector2(124f, 112f), () => BackClicked?.Invoke(), IconKind.Close,
                textColor: kit.Art(ArtIds.FrameTile) != null ? UiStyle.Paper : (Color?)null);
            UiKit.Place(back.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(110f, -130f), new Vector2(124f, 112f));

            _stars = kit.Text(root, "", UiStyle.Body, UiStyle.Gold);
            UiKit.Place(_stars.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(400f, 70f));

            RectTransform viewport = UiKit.Rect("Viewport", root);
            viewport.anchorMin = new Vector2(0f, 0f);
            viewport.anchorMax = new Vector2(1f, 1f);
            viewport.offsetMin = new Vector2(40f, 330f);
            viewport.offsetMax = new Vector2(-40f, -300f);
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

        public bool IsVisible => _group.gameObject.activeSelf && _group.blocksRaycasts;

        public void Refresh(ProgressService progress)
        {
            _stars.text = $"{progress.TotalStars} stars";
            int current = progress.HighestUnlocked;
            _play.text = $"Level {current + 1}";
            bool paintedStar = _kit.Art(ArtIds.Star) != null;
            for (int i = 0; i < _nodes.Count; i++)
            {
                Node node = _nodes[i];
                bool unlocked = progress.IsUnlocked(i);
                node.Button.interactable = unlocked;
                bool painted = _kit.TryArt(node.Disc, unlocked ? ArtIds.Node : ArtIds.NodeLocked);
                if (!painted)
                {
                    node.Disc.color = i == current ? UiStyle.Primary : unlocked ? UiStyle.Paper : new Color(0.45f, 0.40f, 0.55f);
                }

                node.Label.gameObject.SetActive(unlocked);
                node.Lock.gameObject.SetActive(!unlocked && !painted); // the painted locked token has its own padlock
                int stars = progress.BestStars(i);
                for (int s = 0; s < node.Stars.Length; s++)
                {
                    node.Stars[s].gameObject.SetActive(unlocked && i != current || stars > 0);
                    node.Stars[s].color = s < stars ? (paintedStar ? Color.white : UiStyle.Gold) : new Color(1f, 1f, 1f, paintedStar ? 0.3f : 0.25f);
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
            root.sizeDelta = new Vector2(NodeSize + 40f, NodeSize + StarSize * 0.5f);
            float x = (col - (Columns - 1) * 0.5f) * 230f + (row % 2 == 0 ? -20f : 20f);
            root.anchoredPosition = new Vector2(x, -100f - row * RowStep);

            RectTransform discRect = UiKit.Place(UiKit.Rect("Disc", root), new Vector2(0.5f, 1f),
                new Vector2(0f, -NodeSize * 0.5f), new Vector2(NodeSize, NodeSize));
            Image disc = discRect.gameObject.AddComponent<Image>();
            disc.sprite = _kit.Sprites.Circle(128);
            if (!_kit.TryArt(disc, ArtIds.Node))
            {
                _kit.AddDepth(disc, 64); // a circle is a rounded rect whose radius is half its size
            }
            var button = discRect.gameObject.AddComponent<Button>();
            button.targetGraphic = disc;
            int captured = index;
            button.onClick.AddListener(() => LevelClicked?.Invoke(captured));

            TextMeshProUGUI label = _kit.Text(discRect, (index + 1).ToString(), UiStyle.Heading, _kit.Art(ArtIds.Node) != null ? UiStyle.Paper : UiStyle.Ink);
            label.fontStyle = FontStyles.Bold;
            UiKit.Stretch(label.rectTransform);
            Image lockIcon = _kit.Icon(discRect, IconKind.Lock, UiStyle.Paper, 64f);
            UiKit.Place(lockIcon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64f, 64f));
            var stars = new Image[ProgressService.MaxStars];
            for (int s = 0; s < stars.Length; s++)
            {
                // An arc of three big stars hugging the token's lower rim, clear of the next row.
                stars[s] = _kit.Icon(root, IconKind.Star, UiStyle.Gold, StarSize);
                float y = StarSize * 0.5f - StarSink + (s == 1 ? 0f : StarArc);
                UiKit.Place(stars[s].rectTransform, new Vector2(0.5f, 0f), new Vector2((s - 1) * StarStep, y), new Vector2(StarSize, StarSize));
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
