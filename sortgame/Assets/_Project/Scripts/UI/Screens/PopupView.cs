using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>A button the popup should offer.</summary>
    public sealed class PopupAction
    {
        public string Label { get; }
        public Color Color { get; }
        public Action OnClick { get; }
        public IconKind? Icon { get; }
        public bool Interactable { get; }

        /// <summary>A painted picture for the icon (a product's own art); null uses the icon kind's picture.</summary>
        public string Art { get; }

        public PopupAction(string label, Color color, Action onClick, IconKind? icon = null, bool interactable = true, string art = null)
        {
            Label = label;
            Color = color;
            OnClick = onClick;
            Icon = icon;
            Interactable = interactable;
            Art = art;
        }
    }

    /// <summary>
    /// Modal dialog: dimmed backdrop, card with title, optional header icon or stars, body text and a column
    /// of buttons. One instance is reused for every popup; content is rebuilt on each <see cref="Open"/>.
    /// </summary>
    public sealed class PopupView
    {
        private const float CardWidth = 860f;

        private readonly UiKit _kit;
        private readonly CanvasGroup _group;
        private readonly RectTransform _card;
        private readonly TextMeshProUGUI _title;
        private readonly TextMeshProUGUI _body;
        private readonly RectTransform _header;
        private readonly RectTransform _buttons;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly float _buttonWidth;

        public bool IsOpen { get; private set; }

        public PopupView(UiKit kit, Transform canvas)
        {
            _kit = kit;
            RectTransform root = UiKit.Stretch(UiKit.Rect("Popup", canvas));
            _group = UiKit.Group(root);
            kit.Fill(root, kit.Art(ArtIds.Panel) != null ? new Color(UiStyle.ShadeWarm.r, UiStyle.ShadeWarm.g, UiStyle.ShadeWarm.b, 0.72f) : UiStyle.Dim, "Backdrop");

            Image card = kit.Panel(root, UiStyle.Paper, 48, "Card");
            bool framed = kit.TryFrame(card, ArtIds.Panel, 900f);
            _buttonWidth = framed ? CardWidth - 200f : CardWidth - 160f;
            _card = card.rectTransform;
            UiKit.Place(_card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, 900f));
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>();
            // The painted window's walnut frame is about 75 canvas px wide: content starts inside it.
            layout.padding = framed ? new RectOffset(92, 92, 104, 96) : new RectOffset(56, 56, 56, 56);
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _title = kit.Text(card.transform, "", UiStyle.Heading, UiStyle.Ink);
            _title.fontStyle = FontStyles.Bold;
            _header = UiKit.Rect("Header", card.transform);
            var headerLayout = _header.gameObject.AddComponent<HorizontalLayoutGroup>();
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.spacing = 18f;
            headerLayout.childControlWidth = false;
            headerLayout.childControlHeight = false;
            headerLayout.childForceExpandWidth = false;
            _header.gameObject.AddComponent<LayoutElement>().preferredHeight = 150f;
            _body = kit.Text(card.transform, "", UiStyle.Body, UiStyle.Ink);
            if (framed)
            {
                _title.color = UiStyle.InkWarm; // warm brown on parchment, not the board's purple ink
                _body.color = UiStyle.InkSoft;
            }
            _buttons = UiKit.Rect("Buttons", card.transform);
            var column = _buttons.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 22f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = false;
            column.childControlHeight = false;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;
            var columnFitter = _buttons.gameObject.AddComponent<ContentSizeFitter>();
            columnFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            UiKit.Show(_group, false, 0f);
        }

        /// <summary>The painted picture for a header icon, when there is one.</summary>
        private static string HeaderArt(IconKind kind)
        {
            switch (kind)
            {
                case IconKind.Star: return ArtIds.Star;
                case IconKind.Coin: return ArtIds.Coin;
                case IconKind.Heart: return ArtIds.Heart;
                case IconKind.Gear: return ArtIds.SettingsGear;
                case IconKind.Bulb: return ArtIds.BoosterHint;
                case IconKind.Undo: return ArtIds.BoosterUndo;
                case IconKind.Plus: return ArtIds.BoosterGlass;
                default: return null;
            }
        }

        /// <param name="headerIcons">Icons in the header row (e.g. stars); null hides the row.</param>
        /// <param name="litIcons">How many header icons are lit; the rest are dimmed.</param>
        public void Open(string title, string body, IReadOnlyList<PopupAction> actions,
            IReadOnlyList<IconKind> headerIcons = null, int litIcons = int.MaxValue, Color? headerColor = null)
        {
            Clear();
            _title.text = title;
            _body.text = body;
            _body.gameObject.SetActive(!string.IsNullOrEmpty(body));
            _header.gameObject.SetActive(headerIcons != null && headerIcons.Count > 0);
            if (headerIcons != null)
            {
                for (int i = 0; i < headerIcons.Count; i++)
                {
                    bool lit = i < litIcons;
                    Color color = lit ? headerColor ?? UiStyle.Gold : new Color(0.8f, 0.76f, 0.7f);
                    Image icon = _kit.Icon(_header, headerIcons[i], color, i == 1 && headerIcons.Count == 3 ? 150f : 120f);
                    if (_kit.TryArt(icon, HeaderArt(headerIcons[i])) && !lit)
                    {
                        icon.color = new Color(0.45f, 0.42f, 0.4f, 0.8f); // an unearned star: the same picture, dimmed
                    }

                    _spawned.Add(icon.gameObject);
                    if (lit)
                    {
                        Transform t = icon.transform;
                        t.localScale = Vector3.zero;
                        Tween.Scale(t, Vector3.one, 0.35f, Ease.OutBack, startDelay: 0.15f + i * 0.15f, useUnscaledTime: true);
                    }
                }
            }

            foreach (PopupAction action in actions)
            {
                Button button = _kit.Button(_buttons, action.Label, action.Color, new Vector2(_buttonWidth, 132f),
                    () => action.OnClick?.Invoke(), action.Icon, art: action.Art);
                button.interactable = action.Interactable;
                _spawned.Add(button.gameObject);
            }

            IsOpen = true;
            UiKit.Show(_group, true);
            _card.localScale = Vector3.one * 0.85f;
            Tween.Scale(_card, Vector3.one, 0.25f, Ease.OutBack, useUnscaledTime: true);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            UiKit.Show(_group, false);
        }

        private void Clear()
        {
            foreach (GameObject go in _spawned)
            {
                if (go != null)
                {
                    UnityEngine.Object.Destroy(go);
                }
            }

            _spawned.Clear();
        }
    }
}
