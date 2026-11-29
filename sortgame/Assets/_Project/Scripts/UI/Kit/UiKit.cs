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

        // Sized for a 375 pt phone, where one reference pixel of the 1080-wide canvas is about 0.35 pt:
        // Small 38 is about 13 pt, Body 48 about 17 pt (larger than desktop habits would pick, on purpose).
        public const float Title = 84f;
        public const float Heading = 64f;
        public const float Body = 48f;
        public const float Small = 38f;

        /// <summary>The smallest a label may shrink to (about 10 pt on a phone).</summary>
        public const float Tiny = 30f;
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
        private const int CapAir = 6;                  // air between a painted frame's cap and the row inside it
        private const float AutoSizeFloor = 0.6f;      // a label may shrink to this share of its size to fit
        private const float IllustrationShare = 0.8f;  // painted illustration in a button, share of its height
        private const float GlyphShare = 0.62f;        // painted glyph alone in a button
        private const float GlyphWithLabelShare = 0.55f; // painted glyph next to a label: about the text's height
        private const float SocketOverhang = 24f;      // a counter's socket is this much taller than the pill
        private const float SocketIconShare = 0.92f;   // the picture inside the socket
        private const float BareCounterIconShare = 1.4f; // without a socket the picture overhangs the plain pill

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
            FitToFrame(image);
            return true;
        }

        /// <summary>Keeps a framed button's row off the painted caps (no-op for an image without a row yet).</summary>
        private static void FitToFrame(Image image)
        {
            if (image.sprite != null && image.sprite.border.x > 0f)
            {
                FitRow(image, Mathf.RoundToInt(image.sprite.border.x / image.pixelsPerUnitMultiplier) + CapAir);
            }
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
        /// A button's row (icon + label) sits between the given side margins (a painted frame's scaled caps); the row
        /// gives the label its words' width, at most the room left, and a long label shrinks its text to fit.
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

            if (!label.enableAutoSizing)
            {
                label.enableAutoSizing = true;
                label.fontSizeMax = label.fontSize;
                label.fontSizeMin = Mathf.Round(label.fontSize * AutoSizeFloor);
            }
        }

        /// <summary>The painted frame for a button colour: one role, one look, in every screen.</summary>
        private static string FrameFor(Color color)
        {
            // The main action and "claim" are both green enamel: a pale brass plate with brown text read as disabled.
            if (color == UiStyle.Primary || color == UiStyle.Secondary) return ArtIds.ButtonGreen;
            if (color == UiStyle.AdBlue) return ArtIds.ButtonBlue;
            if (color == UiStyle.Accent) return ArtIds.ButtonRed;
            if (color == UiStyle.Muted || color == UiStyle.MutedWarm) return ArtIds.ButtonGrey;
            if (color == UiStyle.Paper) return ArtIds.FrameTile;
            if (color == UiStyle.PanelDark || color == UiStyle.PanelWarm) return ArtIds.FramePill;
            return null;
        }

        /// <summary>
        /// A resource counter: a painted pill, the picture in a round wooden socket centred on its left end (a gold star
        /// or coin never lands on the gold cap or a bright backdrop) and the value centred on the dark wood between the
        /// socket and the right cap, or <paramref name="rightRoom"/> when something sits there. Without the painted
        /// kit: a plain dark pill and the procedural icon.
        /// </summary>
        public Image Counter(Transform parent, Vector2 size, string art, IconKind fallback, Color textColor, float rightRoom,
            out TextMeshProUGUI label)
        {
            Image pill = Panel(parent, UiStyle.PanelWarm, 34, "Counter " + art);
            pill.rectTransform.sizeDelta = size;
            if (!TryFrame(pill, ArtIds.FramePill, size.y))
            {
                AddDepth(pill, 34);
            }

            float socketSize = size.y + SocketOverhang;
            Sprite node = Art(ArtIds.Node);
            if (node != null)
            {
                Image socket = Rect("Socket", pill.transform).gameObject.AddComponent<Image>();
                socket.sprite = node;
                socket.preserveAspect = true;
                socket.raycastTarget = false;
                Place(socket.rectTransform, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(socketSize, socketSize));
                var shadow = socket.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.1f, 0.05f, 0.02f, 0.45f);
                shadow.effectDistance = new Vector2(0f, -5f);
            }

            float iconSize = node != null ? socketSize * SocketIconShare : size.y * BareCounterIconShare;
            Image icon = Icon(pill.transform, fallback, textColor, iconSize);
            TryArt(icon, art);
            Place(icon.rectTransform, new Vector2(0f, 0.5f), node != null ? new Vector2(0f, 2f) : new Vector2(14f, 2f), new Vector2(iconSize, iconSize));

            label = Text(pill.transform, "0", UiStyle.Body, textColor);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMax = UiStyle.Body;
            label.fontSizeMin = UiStyle.Tiny;
            Outline(label);
            float cap = size.y * 0.5f + 8f; // the pill's brass cap is about half its height wide, plus air
            Stretch(label.rectTransform, node != null ? socketSize * 0.5f + 8f : iconSize * 0.62f, rightRoom > 0f ? rightRoom : cap, 6f, 6f);
            return pill;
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
            TryArt(image, ArtIds.ForIcon(kind)); // one painted picture per icon kind, everywhere, when it was delivered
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
            row.childControlWidth = true; // icons carry a fixed LayoutElement width, the label its preferred width
            row.childControlHeight = false;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            if (icon.HasValue)
            {
                // An explicit picture wins; an ad button's "play" is the watch-an-ad glyph; otherwise the kind's own art.
                string iconArt = art ?? (color == UiStyle.AdBlue && icon.Value == IconKind.Play ? ArtIds.IconAd : null);
                Image iconImage = Icon(background.transform, icon.Value, ink, size.y * 0.55f);
                TryArt(iconImage, iconArt);
                if (iconImage.sprite != _sprites.Icon(icon.Value))
                {
                    // A painted illustration keeps wide margins inside its square: give it more room than a bare shape.
                    // A painted glyph (order 04) fills its square: next to a label it stays about the text's height.
                    float share = !ArtIds.IsGlyph(iconImage.sprite.name) ? IllustrationShare
                        : string.IsNullOrEmpty(label) ? GlyphShare : GlyphWithLabelShare;
                    iconImage.rectTransform.sizeDelta = Vector2.one * size.y * share;
                }

                var fixedWidth = iconImage.gameObject.AddComponent<LayoutElement>();
                fixedWidth.minWidth = iconImage.rectTransform.sizeDelta.x;
                fixedWidth.preferredWidth = iconImage.rectTransform.sizeDelta.x;
            }

            if (!string.IsNullOrEmpty(label))
            {
                TextMeshProUGUI text = Text(background.transform, label, fontSize, ink);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                if (enamel)
                {
                    Outline(text);
                }
                // Only the height is set here: the row drives the width from the words, so the icon and the label
                // centre as one group (not a lone icon on the left and the text centred in the rest), also after the
                // text changes.
                text.rectTransform.sizeDelta = new Vector2(0f, size.y);
            }

            if (painted)
            {
                FitToFrame(background); // now that the row and the label exist: padding off the caps, auto-size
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

        /// <summary>"9d 4h" for long timers, else the clock format of <see cref="FormatTime"/>.</summary>
        public static string FormatDays(TimeSpan time) =>
            time.TotalDays >= 1 ? $"{(int)time.TotalDays}d {time.Hours}h" : FormatTime(time);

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
