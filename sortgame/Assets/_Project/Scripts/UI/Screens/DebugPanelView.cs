using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.UI.Kit;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>
    /// Developer panel for test builds: economy and time cheats, ad/IAP failure toggles and the live analytics
    /// event log. Opened from a small "DEV" tab in the corner.
    /// </summary>
    public sealed class DebugPanelView
    {
        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly RectTransform _grid;
        private readonly TextMeshProUGUI _log;
        private readonly TextMeshProUGUI _status;
        private readonly List<(Button button, Func<string> label)> _dynamic = new List<(Button, Func<string>)>();

        public bool IsOpen { get; private set; }

        public DebugPanelView(UiKit kit, Transform canvas)
        {
            _kit = kit;
            Button tab = kit.Button(canvas, "DEV", new Color(0f, 0f, 0f, 0.35f), new Vector2(110f, 60f), Toggle, null, UiStyle.Small, UiStyle.Paper);
            UiKit.Place(tab.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(110f, 60f));

            RectTransform root = UiKit.Stretch(UiKit.Rect("DebugPanel", canvas));
            _group = UiKit.Group(root);
            kit.Fill(root, new Color(0.04f, 0.03f, 0.08f, 0.94f), "Back");
            TextMeshProUGUI title = kit.Text(root, "Debug panel", UiStyle.Heading, UiStyle.Gold);
            UiKit.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(900f, 80f));
            Button close = kit.Button(root, "", UiStyle.Paper, new Vector2(100f, 100f), Toggle, IconKind.Close);
            UiKit.Place(close.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(-90f, -110f), new Vector2(100f, 100f));

            _status = kit.Text(root, "", 26f, UiStyle.Paper, TextAlignmentOptions.TopLeft); // three lines with the fps readout
            UiKit.Place(_status.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -215f), new Vector2(960f, 120f));

            _grid = UiKit.Rect("Grid", root);
            UiKit.Place(_grid, new Vector2(0.5f, 1f), new Vector2(0f, -560f), new Vector2(980f, 560f));
            var grid = _grid.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(470f, 92f);
            grid.spacing = new Vector2(20f, 16f);
            grid.childAlignment = TextAnchor.UpperCenter;

            TextMeshProUGUI logTitle = kit.Text(root, "Analytics events (latest first)", UiStyle.Small, UiStyle.Gold, TextAlignmentOptions.Left);
            UiKit.Place(logTitle.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 820f), new Vector2(960f, 50f));
            _log = kit.Text(root, "", 26f, UiStyle.Paper, TextAlignmentOptions.TopLeft);
            _log.richText = false;
            UiKit.Place(_log.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(960f, 760f));
            UiKit.Show(_group, false, 0f);
        }

        public event Action Opened;

        public void AddButton(string label, Action onClick) => AddButton(() => label, onClick);

        /// <summary>A button whose label is re-evaluated after every click (for toggles).</summary>
        public void AddButton(Func<string> label, Action onClick)
        {
            Button button = null;
            button = _kit.Button(_grid, label(), UiStyle.Paper, new Vector2(470f, 92f), () =>
            {
                onClick?.Invoke();
                RefreshLabels();
            }, null, 30f);
            _dynamic.Add((button, label));
        }

        public void SetStatus(string status) => _status.text = status;

        public void SetLog(string text) => _log.text = text;

        public void Toggle()
        {
            IsOpen = !IsOpen;
            UiKit.Show(_group, IsOpen);
            if (IsOpen)
            {
                RefreshLabels();
                Opened?.Invoke();
            }
        }

        private void RefreshLabels()
        {
            foreach ((Button button, Func<string> label) in _dynamic)
            {
                UiKit.LabelOf(button).text = label();
            }
        }
    }
}
