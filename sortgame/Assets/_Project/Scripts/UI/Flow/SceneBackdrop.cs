using System.Collections.Generic;
using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using PrimeTween;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The world behind the board: the camera fitted to the screen, the board area between the HUD rows, and the
    /// warm gradient with drifting out-of-focus lights and a vignette.
    /// </summary>
    internal sealed class SceneBackdrop
    {
        private const float TopInsetReference = 330f; // below the HUD's counter row (centre -232, sockets 120 high) + a margin
        private const float BottomInsetReference = 330f; // above the booster tiles (HudView: centre 178, height 250) and their badges
        private const float SideMargin = 0.25f;
        private const float BaseOrthoSize = 9.6f;
        private const float MinWorldWidth = 10.8f;
        private const float Overscan = 1.05f;

        // Back to front behind the board: gradient, lights, vignette (sorting order, then depth from the camera).
        private const int BackgroundOrder = -100;
        private const int BokehOrder = -99;
        private const int VignetteOrder = -98;
        private const float BackgroundDepth = 5f;
        private const float BokehDepth = 4.9f;
        private const float VignetteDepth = 4.8f;

        private const float BokehAlpha = 0.05f;
        private const float BokehAlphaStep = 0.025f; // three brightness steps, so the lights do not look stamped
        private const float DriftX = 0.35f;
        private const float DriftY = 0.25f;
        private const float DriftPeriod = 7f;
        private const float DriftPeriodStep = 1.3f; // every light has its own period, so they never move in step

        private static readonly Color BokehColor = new Color(1f, 0.86f, 0.62f);
        private static readonly Color VignetteColor = new Color(0.12f, 0.05f, 0.02f, 0.55f); // warm walnut edges, matching the hub

        // Soft out-of-focus lights behind the board: (x, y) in -1..1 of the half view, size in world units.
        private static readonly Vector3[] BokehLayout =
        {
            new Vector3(-0.78f, 0.62f, 3.2f), new Vector3(0.55f, 0.82f, 2.2f), new Vector3(0.92f, 0.18f, 3.8f),
            new Vector3(-0.35f, 0.05f, 2.6f), new Vector3(0.18f, -0.45f, 4.4f), new Vector3(-0.88f, -0.62f, 3.0f),
            new Vector3(0.72f, -0.82f, 2.4f), new Vector3(-0.12f, 0.92f, 1.8f)
        };

        private readonly GameConfig _config;
        private readonly SpriteFactory _sprites;
        private readonly Camera _camera;
        private readonly BoardView _board;
        private readonly List<SpriteRenderer> _bokeh = new List<SpriteRenderer>();
        private SpriteRenderer _background;
        private SpriteRenderer _vignette;
        private Vector2Int _screenSize;

        public SceneBackdrop(GameConfig config, SpriteFactory sprites, Camera camera, BoardView board)
        {
            _config = config;
            _sprites = sprites;
            _camera = camera;
            _board = board;
        }

        public bool Resized => Screen.width != _screenSize.x || Screen.height != _screenSize.y;

        public void Create()
        {
            _background = new GameObject("Background").AddComponent<SpriteRenderer>();
            _background.sprite = _sprites.Gradient(_config.BackgroundTop, _config.BackgroundBottom);
            _background.sortingOrder = BackgroundOrder;
            _background.transform.position = new Vector3(0f, 0f, BackgroundDepth);

            for (int i = 0; i < BokehLayout.Length; i++)
            {
                var light = new GameObject("Bokeh" + i).AddComponent<SpriteRenderer>();
                light.sprite = _sprites.SoftCircle();
                light.sortingOrder = BokehOrder;
                Color color = BokehColor;
                color.a = BokehAlpha + BokehAlphaStep * (i % 3);
                light.color = color;
                _bokeh.Add(light);
            }

            _vignette = new GameObject("Vignette").AddComponent<SpriteRenderer>();
            _vignette.sprite = _sprites.Vignette;
            _vignette.sortingOrder = VignetteOrder;
            _vignette.color = VignetteColor;
            _vignette.transform.position = new Vector3(0f, 0f, VignetteDepth);
        }

        /// <summary>Fits the camera to the screen and gives the board the area between the HUD rows.</summary>
        public void Fit()
        {
            _screenSize = new Vector2Int(Screen.width, Screen.height);
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            _camera.orthographic = true;
            _camera.orthographicSize = Mathf.Max(BaseOrthoSize, MinWorldWidth * 0.5f / aspect);
            float scale = UiRoot.PixelScale;
            Vector3 bottomLeft = _camera.ScreenToWorldPoint(new Vector3(0f, BottomInsetReference * scale, 10f));
            Vector3 topRight = _camera.ScreenToWorldPoint(new Vector3(Screen.width, Screen.height - TopInsetReference * scale, 10f));
            _board.SetArea(Rect.MinMaxRect(bottomLeft.x + SideMargin, bottomLeft.y, topRight.x - SideMargin, topRight.y));
            if (_background == null)
            {
                return;
            }

            float height = _camera.orthographicSize * 2f;
            Cover(_background, height * aspect, height);
            Cover(_vignette, height * aspect, height);
            PlaceBokeh(height * aspect * 0.5f, height * 0.5f);
        }

        public void Dispose()
        {
            foreach (SpriteRenderer light in _bokeh)
            {
                if (light != null)
                {
                    Tween.StopAll(onTarget: light.transform);
                }
            }
        }

        private static void Cover(SpriteRenderer sprite, float width, float height)
        {
            Vector3 size = sprite.sprite.bounds.size;
            sprite.transform.localScale = new Vector3(width * Overscan / size.x, height * Overscan / size.y, 1f);
        }

        /// <summary>Spreads the lights over the view and lets each drift slowly (unscaled: DEV slow-mo leaves them).</summary>
        private void PlaceBokeh(float halfWidth, float halfHeight)
        {
            for (int i = 0; i < _bokeh.Count; i++)
            {
                Transform t = _bokeh[i].transform;
                Vector3 spec = BokehLayout[i];
                var start = new Vector3(spec.x * halfWidth, spec.y * halfHeight, BokehDepth);
                Tween.StopAll(onTarget: t);
                t.position = start;
                t.localScale = Vector3.one * spec.z;
                var drift = new Vector3((i % 2 == 0 ? 1f : -1f) * DriftX, DriftY, 0f);
                Tween.Position(t, start, start + drift, DriftPeriod + i * DriftPeriodStep, Ease.InOutSine, cycles: -1,
                    cycleMode: CycleMode.Yoyo, useUnscaledTime: true);
            }
        }
    }
}
