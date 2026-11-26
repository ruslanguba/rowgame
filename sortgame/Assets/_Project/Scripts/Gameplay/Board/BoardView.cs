using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using PrimeTween;
using UnityEngine;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// Lays out the glasses inside the board area and plays pour/flip animations. Owns the sand stream, the
    /// particle bursts and the floating flip button above the selected glass.
    /// </summary>
    public sealed class BoardView : MonoBehaviour
    {
        public const float PourDuration = 0.32f;
        public const float FlipDuration = 0.5f;
        private const float MoveToTargetDuration = 0.22f;
        private const float ReturnDuration = 0.2f;
        private const float MaxSlotWidth = 2.05f;
        private const float GlassSlotWidth = 1.95f;
        private const float RowGap = 0.55f;
        private const int MaxPerRow = 5;
        private const float PourTilt = 72f;
        private const float MaxScale = 1.3f; // small levels get bigger glasses

        private readonly List<GlassView> _glasses = new List<GlassView>();
        private SpriteFactory _sprites;
        private GameConfig _config;
        private Rect _area;
        private SpriteRenderer _stream;
        private ParticleSystem _particles;
        private Transform _flipButton;
        private Sequence _pourSequence;

        public IReadOnlyList<GlassView> Glasses => _glasses;

        public void Initialize(SpriteFactory sprites, GameConfig config)
        {
            _sprites = sprites;
            _config = config;

            _stream = new GameObject("SandStream").AddComponent<SpriteRenderer>();
            _stream.transform.SetParent(transform, false);
            _stream.sprite = sprites.RoundedRect(8);
            _stream.drawMode = SpriteDrawMode.Sliced;
            _stream.sortingOrder = 100;
            _stream.enabled = false;

            _particles = CreateParticles();
            _flipButton = CreateFlipButton();
        }

        /// <summary>World-space rectangle the glasses must fit in.</summary>
        public void SetArea(Rect area) => _area = area;

        public void Build(SandBoard board)
        {
            Clear();
            for (int g = 0; g < board.GlassCount; g++)
            {
                var view = new GameObject("Glass" + g).AddComponent<GlassView>();
                view.transform.SetParent(transform, false);
                view.Build(g, board.Capacity, board.IsFlippable(g), _sprites, _config);
                _glasses.Add(view);
            }

            Layout();
            Refresh(board);
        }

        public void Refresh(SandBoard board)
        {
            for (int g = 0; g < _glasses.Count && g < board.GlassCount; g++)
            {
                _glasses[g].Show(board.GetColors(g));
            }
        }

        /// <summary>Rebuilds when the glass count changed (extra glass booster), otherwise just redraws.</summary>
        public void Sync(SandBoard board)
        {
            if (board.GlassCount != _glasses.Count)
            {
                Build(board);
                return;
            }

            foreach (GlassView glass in _glasses)
            {
                glass.ResetPose();
                glass.SetHighlighted(false);
            }

            Refresh(board);
        }

        public int Pick(Vector2 world)
        {
            Collider2D hit = Physics2D.OverlapPoint(world);
            if (hit == null)
            {
                return -1;
            }

            var glass = hit.GetComponent<GlassView>();
            return glass != null ? glass.Index : -1;
        }

        public bool HitsFlipButton(Vector2 world) =>
            _flipButton.gameObject.activeSelf &&
            Vector2.Distance(world, _flipButton.position) < 0.55f * _flipButton.lossyScale.x;

        public void Select(int glass, bool showFlip)
        {
            for (int g = 0; g < _glasses.Count; g++)
            {
                _glasses[g].SetLifted(g == glass);
            }

            ShowFlipButton(showFlip ? glass : -1);
        }

        public void ClearSelection() => Select(-1, false);

        public void Shake(int glass)
        {
            if (glass >= 0 && glass < _glasses.Count)
            {
                _glasses[glass].Shake();
            }
        }

        public void SetHint(int glassA, int glassB)
        {
            for (int g = 0; g < _glasses.Count; g++)
            {
                _glasses[g].SetHighlighted(g == glassA || g == glassB);
            }
        }

        /// <summary>
        /// Animates a pour: the source glides over the target, tilts, sand streams across, both fills update,
        /// the source returns. <paramref name="onDone"/> fires when everything is back at rest.
        /// </summary>
        public void PlayPour(int from, int to, int sourceCountBefore, int targetCountBefore, int amount, int colorId, Action onDone)
        {
            ShowFlipButton(-1);
            GlassView source = _glasses[from];
            GlassView target = _glasses[to];
            Transform st = source.transform;
            // Tilt towards the target: clockwise (negative z) when the target is to the right.
            float tilt = target.transform.position.x >= st.position.x ? -PourTilt : PourTilt;
            Vector3 rotatedMouth = Quaternion.Euler(0f, 0f, tilt) * new Vector3(0f, GlassView.Height * 0.5f * source.Scale, 0f);
            Vector3 desiredMouth = target.MouthWorld + Vector3.up * (0.55f * target.Scale);
            Vector3 pourPosition = st.parent.InverseTransformPoint(desiredMouth - rotatedMouth);
            Color color = _config.SandColor(colorId);

            Tween.StopAll(onTarget: st);
            Tween.StopAll(onTarget: source.Body);
            _pourSequence = Sequence.Create()
                .Chain(Tween.LocalPosition(st, pourPosition, MoveToTargetDuration, Ease.OutQuad))
                .Group(Tween.LocalEulerAngles(source.Body, Vector3.zero, new Vector3(0f, 0f, tilt), MoveToTargetDuration, Ease.OutQuad))
                .ChainCallback(() =>
                {
                    ShowStream(source, target, color);
                    source.AnimateDrain(sourceCountBefore, amount, PourDuration);
                    target.AnimateFill(targetCountBefore, amount, colorId, PourDuration);
                    Burst(target.MouthWorld, color, 14);
                })
                .ChainDelay(PourDuration)
                .ChainCallback(() => _stream.enabled = false)
                .Chain(Tween.LocalEulerAngles(source.Body, new Vector3(0f, 0f, tilt), Vector3.zero, ReturnDuration, Ease.InOutQuad))
                .Group(Tween.LocalPosition(st, source.RestPosition, ReturnDuration, Ease.InOutQuad))
                .ChainCallback(() =>
                {
                    if (source != null)
                    {
                        source.SnapToRest();
                    }

                    onDone?.Invoke();
                });
        }

        public void PlayFlip(int glass, IReadOnlyList<int> flippedColors, Action onDone)
        {
            ShowFlipButton(-1);
            GlassView view = _glasses[glass];
            Burst(view.transform.position, new Color(1f, 0.92f, 0.7f), 10);
            view.AnimateFlip(flippedColors, FlipDuration, () =>
            {
                view.SetLifted(false);
                onDone?.Invoke();
            });
        }

        public void CelebrateGlass(int glass)
        {
            GlassView view = _glasses[glass];
            view.Celebrate();
            Burst(view.transform.position + Vector3.up * GlassView.Height * 0.3f * view.Scale, new Color(1f, 0.95f, 0.6f), 24);
        }

        /// <summary>End-of-level fanfare: every glass bounces in a wave.</summary>
        public void CelebrateAll()
        {
            for (int g = 0; g < _glasses.Count; g++)
            {
                GlassView view = _glasses[g];
                Tween.Delay(g * 0.07f, () =>
                {
                    if (view != null)
                    {
                        view.Celebrate();
                    }
                });
            }
        }

        public void Clear()
        {
            if (_pourSequence.isAlive)
            {
                _pourSequence.Stop(); // callers rebuild or leave the level; the presenter resets its busy flag
            }

            if (_stream != null)
            {
                _stream.enabled = false;
            }

            foreach (GlassView glass in _glasses)
            {
                if (glass != null)
                {
                    Destroy(glass.gameObject);
                }
            }

            _glasses.Clear();
            ShowFlipButton(-1);
        }

        private void Layout()
        {
            int count = _glasses.Count;
            int rows = count > MaxPerRow ? 2 : 1;
            int perRow = Mathf.CeilToInt(count / (float)rows);
            float slot = Mathf.Min(MaxSlotWidth * MaxScale, _area.width / perRow);
            float scale = Mathf.Min(MaxScale, slot / GlassSlotWidth);
            float rowHeight = (GlassView.Height + 0.6f) * scale;
            float totalHeight = rows * rowHeight + (rows - 1) * RowGap;
            if (totalHeight > _area.height)
            {
                scale *= _area.height / totalHeight;
                rowHeight = (GlassView.Height + 0.6f) * scale;
                totalHeight = rows * rowHeight + (rows - 1) * RowGap;
            }

            float top = _area.center.y + totalHeight * 0.5f;
            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int inRow = Mathf.Min(perRow, count - index);
                float rowWidth = inRow * slot;
                float y = top - rowHeight * 0.5f - r * (rowHeight + RowGap);
                for (int i = 0; i < inRow; i++, index++)
                {
                    float x = _area.center.x - rowWidth * 0.5f + slot * (i + 0.5f);
                    Vector3 local = transform.InverseTransformPoint(new Vector3(x, y, 0f));
                    _glasses[index].SetRestPosition(local, scale);
                }
            }
        }

        private void ShowStream(GlassView source, GlassView target, Color color)
        {
            Vector3 start = source.Body.TransformPoint(new Vector3(0f, GlassView.Height * 0.5f, 0f));
            Vector3 end = target.MouthWorld + Vector3.down * 0.4f * target.Scale;
            Vector3 mid = (start + end) * 0.5f;
            float length = Vector3.Distance(start, end);
            _stream.enabled = true;
            _stream.color = color;
            _stream.transform.position = mid;
            _stream.size = new Vector2(0.16f * target.Scale, length);
            float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg - 90f;
            _stream.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void Burst(Vector3 position, Color color, int count)
        {
            _particles.transform.position = position;
            var emit = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
            _particles.Emit(emit, count);
        }

        private ParticleSystem CreateParticles()
        {
            var go = new GameObject("SandParticles");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = 0.9f;
            main.maxParticles = 300;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 120;
            if (_config.ParticleMaterial != null)
            {
                // Instance, so the shared asset is never modified at runtime.
                renderer.material = new Material(_config.ParticleMaterial) { mainTexture = _sprites.Circle(32).texture };
            }

            ps.Play();
            return ps;
        }

        private Transform CreateFlipButton()
        {
            var root = new GameObject("FlipButton").transform;
            root.SetParent(transform, false);
            var disc = new GameObject("Disc").AddComponent<SpriteRenderer>();
            disc.transform.SetParent(root, false);
            disc.sprite = _sprites.Circle(96);
            disc.transform.localScale = Vector3.one * 1.05f;
            disc.color = new Color(1f, 0.85f, 0.35f);
            disc.sortingOrder = 200;
            var icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(root, false);
            icon.sprite = _sprites.Icon(IconKind.Flip);
            icon.transform.localScale = Vector3.one * 0.75f;
            icon.color = new Color(0.25f, 0.18f, 0.35f);
            icon.sortingOrder = 201;
            root.gameObject.SetActive(false);
            return root;
        }

        private void ShowFlipButton(int glass)
        {
            if (_flipButton == null)
            {
                return; // scene teardown
            }

            Tween.StopAll(onTarget: _flipButton);
            if (glass < 0 || glass >= _glasses.Count)
            {
                _flipButton.gameObject.SetActive(false);
                return;
            }

            GlassView view = _glasses[glass];
            _flipButton.gameObject.SetActive(true);
            _flipButton.position = FlipButtonPosition(view);
            _flipButton.localScale = Vector3.zero;
            Tween.Scale(_flipButton, Vector3.one * Mathf.Max(0.75f, view.Scale), 0.2f, Ease.OutBack);
        }

        /// <summary>Where the flip button sits above a glass (also used by the tutorial hand).</summary>
        public static Vector3 FlipButtonPosition(GlassView view) =>
            view.transform.position + new Vector3(0f, (GlassView.Height * 0.5f + 1.2f) * view.Scale, 0f);

        private void OnDestroy()
        {
            if (_flipButton != null)
            {
                Tween.StopAll(onTarget: _flipButton);
            }
        }
    }
}
