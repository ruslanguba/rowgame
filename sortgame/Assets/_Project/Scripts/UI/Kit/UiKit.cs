using System;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Hourglass.UI.Kit
{
    /// <summary>Palette and type scale of the interface (1080x1920 reference pixels).</summary>
    public static class UiStyle
    {
        public static readonly Color Ink = new Color(0.17f, 0.12f, 0.24f);
        public static readonly Color Paper = new Color(1f, 0.97f, 0.91f);
        public static readonly Color PanelDark = new Color(0.14f, 0.11f, 0.24f, 0.92f);

        /// <summary>Dark walnut for panels over the hub's warm workshop backdrop (the purple belongs to the dusk board).</summary>
        public static readonly Color PanelWarm = new Color(0.30f, 0.18f, 0.11f, 0.94f);

        /// <summary>Dark walnut-brown text for parchment, brass and other light painted surfaces.</summary>
        public static readonly Color InkWarm = new Color(0.27f, 0.16f, 0.09f);

        /// <summary>Secondary text on parchment: still warm and opaque, readable at small sizes.</summary>
        public static readonly Color InkSoft = new Color(0.42f, 0.30f, 0.21f);

        /// <summary>Warm grey-beige for disabled buttons and unselected tabs over the warm hub (the lilac Muted suits the board).</summary>
        public static readonly Color MutedWarm = new Color(0.76f, 0.68f, 0.61f);

        /// <summary>Deep brown for shades and dimming over warm art, opaque; set the alpha where it is used.</summary>
        public static readonly Color ShadeWarm = new Color(0.17f, 0.09f, 0.05f, 1f);
        public static readonly Color Dim = new Color(0.05f, 0.03f, 0.10f, 0.72f);
        public static readonly Color Primary = new Color(0.99f, 0.73f, 0.24f);
        public static readonly Color Secondary = new Color(0.39f, 0.78f, 0.62f);
        public static readonly Color Accent = new Color(0.93f, 0.39f, 0.45f);
        public static readonly Color Muted = new Color(0.62f, 0.58f, 0.70f);
        public static readonly Color AdBlue = new Color(0.33f, 0.58f, 0.98f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.30f);

        public const float Title = 76f;
        public const float Heading = 56f;
        public const float Body = 42f;
        public const float Small = 32f;
    }

    /// <summary>
    /// Builds uGUI elements in code: the whole interface is created at runtime from these helpers, so screens
    /// are reviewable C# and nothing depends on hand-edited prefabs.
    /// </summary>
    public sealed class UiKit
    {
        private readonly SpriteFactory _sprites;
        private readonly UiArt _art;

        public TMP_FontAsset Font { get; }
        public SpriteFactory Sprites => _sprites;

        public UiKit(SpriteFactory sprites, GameConfig config)
        {
            _sprites = sprites;
            _art = config.UiArt;
            Font = config.Font != null ? TMP_FontAsset.CreateFontAsset(config.Font) : TMP_Settings.defaultFontAsset;
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
            return rect;
        }

        public static RectTransform Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public Image Panel(Transform parent, Color color, int radius = 36, string name = "Panel")
        {
            RectTransform rect = Rect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _sprites.RoundedRect(radius);
            image.type = Image.Type.Sliced;
            image.color = color;
            return image;
        }

        public Image Fill(Transform parent, Color color, string name = "Fill")
        {
            RectTransform rect = Stretch(Rect(name, parent));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _sprites.White;
            image.color = color;
            return image;
        }

        /// <summary>A generated illustration by name (<see cref="ArtIds"/>), or null when it was not delivered.</summary>
        public Sprite Art(string id) => _art != null ? _art.Find(id) : null;

        /// <summary>
        /// Puts the illustration on an existing image (an icon) when it exists: untinted, aspect kept. Returns false
        /// and leaves the procedural icon alone otherwise.
        /// </summary>
        public bool TryArt(Image image, string id)
        {
            Sprite sprite = Art(id);
            if (image == null || sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            return true;
        }

        private const string BevelName = "Bevel";

        /// <summary>
        /// Dresses a panel or button background in a painted 9-sliced frame (<see cref="ArtIds"/>) when it was delivered:
        /// untinted, the procedural shadow and bevel removed (the art has its own shading). The frame's borders scale
        /// with <paramref name="height"/>, so brass caps keep their proportions from a 64-px pill to a 210-px bar.
        /// Returns false and leaves the procedural panel alone otherwise.
        /// </summary>
        public bool TryFrame(Image image, string id, float height)
        {
            Sprite sprite = Art(id);
            if (image == null || sprite == null)
            {
                return false;
            }

            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = sprite.rect.height / Mathf.Max(1f, height);
            StripDepth(image);
            if (sprite.border.x > 0f)
            {
                FitRow(image, Mathf.RoundToInt(sprite.border.x / image.pixelsPerUnitMultiplier) + 6);
            }

            return true;
        }

        /// <summary>Makes a panel or button background invisible (its content stays): counters standing on a plank.</summary>
        public void Bare(Image image)
        {
            image.color = new Color(1f, 1f, 1f, 0f);
            StripDepth(image);
            FitRow(image, 10);
        }

        /// <summary>A dark-brown outline that keeps light text readable on painted wood, enamel and busy art.</summary>
        public void Outline(TextMeshProUGUI text)
        {
            if (text.GetComponent<TextOutline>() == null)
            {
                text.gameObject.AddComponent<TextOutline>(); // applied when the label is live (see TextOutline)
            }
        }

        private static void StripDepth(Image image)
        {
            UnityEngine.Object.Destroy(image.GetComponent<Shadow>());
            foreach (Transform child in image.transform)
            {
                if (child.name == BevelName)
                {
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }

        /// <summary>
        /// A button's row (icon + label) sits between the given side margins (a painted frame's scaled caps, or a small
        /// margin for a bare counter); the label gets the room that is left and shrinks its text to fit.
        /// </summary>
        private static void FitRow(Image image, int side)
        {
            var row = image.GetComponent<HorizontalLayoutGroup>();
            if (row == null)
            {
                return;
            }

            row.padding = new RectOffset(side, side, row.padding.top, row.padding.bottom);

            TextMeshProUGUI label = image.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null || label.transform.parent != image.transform)
            {
                return;
            }

            float used = 0f;
            int others = 0;
            foreach (RectTransform child in image.transform)
            {
                var element = child.GetComponent<LayoutElement>();
                if (child == label.rectTransform || (element != null && element.ignoreLayout))
                {
                    continue;
                }

                used += child.sizeDelta.x;
                others++;
            }

            float room = image.rectTransform.sizeDelta.x - row.padding.left - row.padding.right - used - row.spacing * others;
            if (room > 20f)
            {
                label.rectTransform.sizeDelta = new Vector2(room, label.rectTransform.sizeDelta.y);
                label.enableAutoSizing = true;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Round(label.fontSize * 0.6f);
            }
        }

        /// <summary>The painted frame for a button colour: one role, one look, in every screen.</summary>
        private static string FrameFor(Color color)
        {
            if (color == UiStyle.Primary) return ArtIds.FrameBrass;
            if (color == UiStyle.Secondary) return ArtIds.ButtonGreen;
            if (color == UiStyle.AdBlue) return ArtIds.ButtonBlue;
            if (color == UiStyle.Accent) return ArtIds.ButtonRed;
            if (color == UiStyle.Muted || color == UiStyle.MutedWarm) return ArtIds.ButtonGrey;
            if (color == UiStyle.Paper) return ArtIds.FrameTile;
            if (color == UiStyle.PanelDark || color == UiStyle.PanelWarm) return ArtIds.FramePill;
            return null;
        }

        /// <summary>The background image of a button made by <see cref="Button"/>.</summary>
        public static Image BackOf(Button button) => (Image)button.targetGraphic;

        /// <summary>Colour that continues the hub backdrop below the picture; alpha 0 without one.</summary>
        public Color BackdropTail => _art != null ? _art.BackdropTail : Color.clear;

        public Image Icon(Transform parent, IconKind kind, Color color, float size)
        {
            RectTransform rect = Rect("Icon" + kind, parent);
            rect.sizeDelta = new Vector2(size, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = _sprites.Icon(kind);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public TextMeshProUGUI Text(Transform parent, string text, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Center, string name = "Text")
        {
            RectTransform rect = Rect(name, parent);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        /// <summary>Rounded button with optional icon and label; bounces when pressed.</summary>
        public Button Button(Transform parent, string label, Color color, Vector2 size, UnityAction onClick,
            IconKind? icon = null, float fontSize = UiStyle.Body, Color? textColor = null, string art = null)
        {
            Image background = Panel(parent, color, 34, "Button " + label);
            background.rectTransform.sizeDelta = size;
            AddDepth(background, 34);
            string frame = FrameFor(color);
            bool painted = TryFrame(background, frame, size.y); // the painted button of the same role, when delivered
            bool enamel = painted && (frame == ArtIds.ButtonGreen || frame == ArtIds.ButtonBlue || frame == ArtIds.ButtonRed);
            var button = background.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            button.colors = colors;
            // Light text on coloured enamel, warm brown on brass and painted tiles, the old ink on procedural panels.
            Color ink = textColor ?? (enamel ? UiStyle.Paper : painted ? UiStyle.InkWarm : UiStyle.Ink);

            var row = background.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 14f;
            row.padding = new RectOffset(20, 20, 8, 8);
            row.childControlWidth = false;
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            if (icon.HasValue)
            {
                TryArt(Icon(background.transform, icon.Value, ink, size.y * 0.55f), art); // the illustration when delivered
            }

            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI text = Text(background.transform, label, fontSize, ink);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                if (enamel)
                {
                    Outline(text);
                }
                text.rectTransform.sizeDelta = new Vector2(size.x - (icon.HasValue ? size.y : 0f) - 40f, size.y);
            }

            Transform t = background.transform;
            button.onClick.AddListener(() =>
            {
                Tween.StopAll(onTarget: t);
                t.localScale = Vector3.one;
                Tween.PunchScale(t, new Vector3(-0.08f, -0.08f, 0f), 0.2f, frequency: 4, useUnscaledTime: true);
            });
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            return button;
        }

        /// <summary>
        /// Gives a flat rounded shape some volume to sit with the 2.5D board: a drop shadow and a bevel (light
        /// rim on top, soft shade below). The bevel ignores any layout group on the shape.
        /// </summary>
        public void AddDepth(Image shape, int radius)
        {
            var shadow = shape.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.03f, 0.10f, 0.35f);
            shadow.effectDistance = new Vector2(0f, -7f);

            RectTransform rect = Stretch(Rect(BevelName, shape.transform));
            rect.SetAsFirstSibling();
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var bevel = rect.gameObject.AddComponent<Image>();
            bevel.sprite = _sprites.Bevel(radius);
            bevel.type = Image.Type.Sliced;
            bevel.raycastTarget = false;
        }

        /// <summary>Label of a button created by <see cref="Button"/>.</summary>
        public static TextMeshProUGUI LabelOf(Button button) => button.GetComponentInChildren<TextMeshProUGUI>(true);

        public static void Show(CanvasGroup group, bool visible, float duration = 0.18f)
        {
            Tween.StopAll(onTarget: group);
            group.blocksRaycasts = visible;
            group.interactable = visible;
            bool alreadyHidden = !visible && (!group.gameObject.activeSelf || group.alpha <= 0f);
            bool alreadyShown = visible && group.gameObject.activeSelf && group.alpha >= 1f;
            if (duration <= 0f || alreadyHidden || alreadyShown || !group.transform.parent.gameObject.activeInHierarchy)
            {
                group.alpha = visible ? 1f : 0f;
                group.gameObject.SetActive(visible);
                return;
            }

            if (visible)
            {
                group.gameObject.SetActive(true);
            }

            Tween.Alpha(group, visible ? 1f : 0f, duration, useUnscaledTime: true).OnComplete(() =>
            {
                if (!visible)
                {
                    group.gameObject.SetActive(false);
                }
            });
        }

        public static CanvasGroup Group(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        public static string FormatTime(TimeSpan time) =>
            time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}" : $"{time.Minutes:00}:{time.Seconds:00}";

        public static void Destroy(Component component)
        {
            if (component != null)
            {
                UnityEngine.Object.Destroy(component.gameObject);
            }
        }

        public static Action Noop => () => { };
    }
}
