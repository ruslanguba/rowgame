using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Creates the screen-space canvas and every screen, in draw order. Canvas Scaler: Scale With Screen Size,
    /// 1080x1920 reference, match = 0 (width). Portrait phones are taller than 9:16, so matching width keeps
    /// the booster bar and HUD the same size on every phone and gives the extra height to the board; the WebGL
    /// template locks desktop browsers to 9:16, where both matches are identical.
    /// </summary>
    public sealed class UiRoot
    {
        public const float ReferenceWidth = 1080f;
        public const float ReferenceHeight = 1920f;

        public Canvas Canvas { get; }
        public HubScreen Hub { get; }
        public MapScreen Map { get; }
        public SeasonScreen Season { get; }
        public HudView Hud { get; }
        public TutorialView Tutorial { get; }
        public ToastView Toast { get; }
        public PopupView Popup { get; }
        public AdOverlayView AdOverlay { get; }
        public DebugPanelView Debug { get; }

        public UiRoot(UiKit kit)
        {
            var go = new GameObject("UI");
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            go.AddComponent<GraphicRaycaster>();

            // The scene ships without an EventSystem; the UI owns it so input setup lives in one place.
            var events = new GameObject("EventSystem");
            events.AddComponent<EventSystem>();
            events.AddComponent<InputSystemUIInputModule>();

            Transform root = Canvas.transform;
            Hub = new HubScreen(kit, root);
            Map = new MapScreen(kit, root); // the level path opens over the hub
            Season = new SeasonScreen(kit, root); // so does the Sand Season track
            Hud = new HudView(kit, root);
            Tutorial = new TutorialView(kit, Canvas);
            Toast = new ToastView(kit, root);
            Popup = new PopupView(kit, root);
            AdOverlay = new AdOverlayView(kit, root);
            Debug = new DebugPanelView(kit, root);
        }

        /// <summary>Screen pixels per reference pixel (match = width).</summary>
        public static float PixelScale => Screen.width / ReferenceWidth;
    }
}
