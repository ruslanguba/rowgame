using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Services.Ads;
using Hourglass.UI.Kit;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hourglass.UI.Screens
{
    /// <summary>Full-screen stand-in for a simulated ad (<see cref="IAdsDebug"/>); a real SDK draws its own ad.</summary>
    public sealed class AdOverlayView
    {
        private readonly CanvasGroup _group;
        private readonly TextMeshProUGUI _caption;
        private readonly RectTransform _bar;

        public AdOverlayView(UiKit kit, Transform canvas)
        {
            RectTransform root = UiKit.Stretch(UiKit.Rect("AdOverlay", canvas));
            _group = UiKit.Group(root);
            kit.Fill(root, new Color(0.02f, 0.02f, 0.05f, 0.96f), "Black");
            TextMeshProUGUI tag = kit.Text(root, "AD", UiStyle.Title * 1.6f, UiStyle.AdBlue);
            tag.fontStyle = FontStyles.Bold;
            UiKit.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(800f, 200f));
            _caption = kit.Text(root, "", UiStyle.Body, UiStyle.Paper);
            UiKit.Place(_caption.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(900f, 120f));
            Image track = kit.Panel(root, new Color(1f, 1f, 1f, 0.15f), 12, "Track");
            UiKit.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -140f), new Vector2(700f, 24f));
            Image bar = kit.Panel(track.transform, UiStyle.AdBlue, 12, "Bar");
            _bar = bar.rectTransform;
            _bar.anchorMin = new Vector2(0f, 0f);
            _bar.anchorMax = new Vector2(0f, 1f);
            _bar.pivot = new Vector2(0f, 0.5f);
            _bar.sizeDelta = new Vector2(0f, 0f);
            UiKit.Show(_group, false, 0f);
        }

        public void Show(AdKind kind, string placement, float seconds)
        {
            _caption.text = kind == AdKind.Rewarded
                ? $"Simulated rewarded ad\n<size=70%>placement: {placement}</size>"
                : $"Simulated interstitial\n<size=70%>placement: {placement}</size>";
            UiKit.Show(_group, true, 0.1f);
            Tween.StopAll(onTarget: _bar);
            _bar.sizeDelta = new Vector2(0f, 0f);
            Tween.UISizeDelta(_bar, new Vector2(700f, 0f), seconds, Ease.Linear, useUnscaledTime: true);
        }

        public void Hide() => UiKit.Show(_group, false, 0.1f);
    }

    /// <summary>Short message that floats up and fades.</summary>
    public sealed class ToastView
    {
        private const float ShownY = 430f;

        private readonly CanvasGroup _group;
        private readonly RectTransform _rect;
        private readonly TextMeshProUGUI _text;

        public ToastView(UiKit kit, Transform canvas)
        {
            Image pill = kit.Panel(canvas, UiStyle.PanelDark, 44, "Toast");
            _rect = pill.rectTransform;
            // Low on the screen, above the Play button and the booster bar, so it never covers a card's text.
            UiKit.Place(_rect, new Vector2(0.5f, 0f), new Vector2(0f, ShownY), new Vector2(820f, 100f));
            bool framed = kit.TryFrame(pill, ArtIds.FramePill, 100f);
            _group = UiKit.Group(_rect);
            _group.blocksRaycasts = false;
            _text = kit.Text(_rect, "", UiStyle.Body, UiStyle.Paper);
            _text.enableAutoSizing = true;
            _text.fontSizeMax = UiStyle.Body;
            _text.fontSizeMin = UiStyle.Tiny;
            kit.Outline(_text);
            UiKit.Stretch(_text.rectTransform, framed ? 70f : 24f, framed ? 70f : 24f);
            _group.alpha = 0f;
        }

        public void Show(string message)
        {
            _text.text = message;
            Tween.StopAll(onTarget: _group);
            Tween.StopAll(onTarget: _rect);
            _group.alpha = 1f;
            _rect.anchoredPosition = new Vector2(0f, ShownY - 60f);
            Tween.UIAnchoredPosition(_rect, new Vector2(0f, ShownY), 0.3f, Ease.OutQuad, useUnscaledTime: true);
            Tween.Alpha(_group, 0f, 0.4f, startDelay: 1.6f, useUnscaledTime: true);
        }
    }

    /// <summary>Tutorial pointer: a pulsing hand at a screen point plus a one-line hint, no text walls.</summary>
    public sealed class TutorialView
    {
        private readonly RectTransform _root;
        private readonly RectTransform _hand;
        private readonly TextMeshProUGUI _hint;

        public TutorialView(UiKit kit, Canvas canvas)
        {
            _root = UiKit.Stretch(UiKit.Rect("Tutorial", canvas.transform));
            CanvasGroup group = UiKit.Group(_root);
            group.blocksRaycasts = false;
            Image hand = kit.Icon(_root, IconKind.Hand, Color.white, 130f);
            _hand = hand.rectTransform;
            _hand.anchorMin = _hand.anchorMax = Vector2.zero;
            if (kit.Art(ArtIds.IconHand) != null)
            {
                // The painted glove points up and to the left: the pivot is its fingertip, so it taps the glass.
                _hand.sizeDelta = new Vector2(190f, 190f);
                _hand.pivot = new Vector2(0.15f, 0.82f);
            }
            else
            {
                _hand.pivot = new Vector2(0.4f, 0.95f);
            }
            // The tip sits on the painted walnut pill of the kit, its text outlined like the rest of the painted UI.
            Image hintBack = kit.Panel(_root, UiStyle.PanelDark, 40, "HintBack");
            UiKit.Place(hintBack.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -400f), new Vector2(940f, 116f)); // under the HUD's counter row
            bool framed = kit.TryFrame(hintBack, ArtIds.FramePill, 116f);
            _hint = kit.Text(hintBack.transform, "", UiStyle.Body, UiStyle.Paper);
            _hint.fontStyle = FontStyles.Bold;
            _hint.enableAutoSizing = true;
            _hint.fontSizeMax = UiStyle.Body;
            _hint.fontSizeMin = UiStyle.Tiny;
            if (framed)
            {
                kit.Outline(_hint);
            }
            UiKit.Stretch(_hint.rectTransform, framed ? 70f : 20f, framed ? 70f : 20f, 8f, 8f);
            Hide();
        }

        public void Show(string hint, Vector3 worldPoint, Camera worldCamera)
        {
            _root.gameObject.SetActive(true);
            _hand.gameObject.SetActive(true);
            _hint.text = hint;
            _hint.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            Vector2 screen = worldCamera.WorldToScreenPoint(worldPoint);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, null, out Vector2 local);
            Tween.StopAll(onTarget: _hand);
            _hand.anchoredPosition = local + _root.rect.size * 0.5f;
            _hand.localScale = Vector3.one;
            Tween.Scale(_hand, Vector3.one * 0.85f, 0.45f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
        }

        public void ShowHintOnly(string hint)
        {
            _root.gameObject.SetActive(true);
            _hand.gameObject.SetActive(false);
            _hint.text = hint;
            _hint.transform.parent.gameObject.SetActive(true);
        }

        public void Hide()
        {
            Tween.StopAll(onTarget: _hand);
            _hand.gameObject.SetActive(true);
            _root.gameObject.SetActive(false);
        }
    }
}
