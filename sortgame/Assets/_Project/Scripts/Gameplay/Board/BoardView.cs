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
        // Feel pass timings: a whole pour is ~0.4-0.5 s (was ~0.75 s); sand time scales with the amount poured.
        private const float PourBaseDuration = 0.12f;
        private const float PourPerUnit = 0.05f;
        public const float FlipDuration = 0.5f;
        private const float MoveToTargetDuration = 0.13f;
        private const float ReturnDuration = 0.13f;
        private const float LidCloseDuration = 0.1f;
        private const float GrainFlightTime = 0.22f;
        private const int GrainsPerTick = 3;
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
        private LineRenderer _ribbon;
        private ParticleSystem _particles;
        private ParticleSystem _grains;
        private Transform _flipButton;
        private Sequence _pourSequence;
        private Action _deferredDone;
        private Camera _camera;

        public IReadOnlyList<GlassView> Glasses => _glasses;

        /// <summary>A lid hinges open (true) or drops shut (false).</summary>
        public event Action<bool> LidMoved;

        /// <summary>Sand starts to leave the source's lip.</summary>
        public event Action StreamStarted;

        /// <summary>The stream has fallen onto the sand in the target.</summary>
        public event Action StreamLanded;

        /// <summary>After a flip, sand starts to run through the neck.</summary>
        public event Action NeckFlowStarted;

        // Tween target for timed cues, kept apart from `this`, which owns tweens nested in the pour sequence.
        private readonly object _cues = new object();

        public void Initialize(SpriteFactory sprites, GameConfig config, Camera worldCamera)
        {
            _sprites = sprites;
            _config = config;
            _camera = worldCamera;

            _ribbon = CreateRibbon();

            _particles = CreateParticles("SandParticles", 0.9f, new ParticleSystem.MinMaxCurve(0.35f, 0.7f));
            _grains = CreateParticles("SandGrains", GrainGravity, new ParticleSystem.MinMaxCurve(GrainFlightTime * 0.9f, GrainFlightTime * 1.15f));
            _flipButton = CreateFlipButton();
        }

        private const float GrainGravity = 1.6f;

        public static float PourDurationFor(int amount) => PourBaseDuration + PourPerUnit * amount;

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
        public void PlayPour(int from, int to, int sourceCountBefore, int targetCountBefore, int amount, int colorId, int landing,
            Action onDone)
        {
            ShowFlipButton(-1);
            GlassView source = _glasses[from];
            GlassView target = _glasses[to];
            Transform st = source.transform;
            // Tilt towards the target: clockwise (negative z) when the target is to the right.
            float tilt = target.transform.position.x >= st.position.x ? -PourTilt : PourTilt;
            // Sand leaves over the lower lip (the side facing the target), so that lip, not the mouth's centre,
            // is placed just above the target's mouth and the stream falls nearly straight in.
            int lipSide = tilt < 0f ? 1 : -1;
            Vector3 rotatedLip = Quaternion.Euler(0f, 0f, tilt) * (GlassView.LipLocal(lipSide) * source.Scale);
            Vector3 desiredLip = target.MouthWorld + Vector3.up * (0.6f * target.Scale);
            Vector3 pourPosition = st.parent.InverseTransformPoint(desiredLip - rotatedLip);
            Color color = _config.SandColor(colorId);
            float pourDuration = PourDurationFor(amount);
            // The sand in the target only starts to rise once the stream has fallen to it.
            float arrival = RibbonHeadTime + target.IncomingFallTime;

            Tween.StopAll(onTarget: st);
            Tween.StopAll(onTarget: source.Body);
            // Both lids open while the source glides over: sand cannot pass a closed hourglass. Each hinges on the
            // side away from the other glass, so neither lid hangs in the stream.
            bool targetOnRight = target.transform.position.x >= st.position.x;
            source.SetOnTop(true);
            source.SetLidOpen(true, MoveToTargetDuration, hingeRight: !targetOnRight);
            target.SetLidOpen(true, MoveToTargetDuration, hingeRight: targetOnRight);
            LidMoved?.Invoke(true);
            _pourSequence = Sequence.Create()
                .Chain(Tween.LocalPosition(st, pourPosition, MoveToTargetDuration, Ease.OutQuad))
                .Group(Tween.LocalEulerAngles(source.Body, Vector3.zero, new Vector3(0f, 0f, tilt), MoveToTargetDuration, Ease.OutQuad))
                .ChainCallback(() =>
                {
                    StartRibbon(source, target, color, lipSide, Hourglass.Core.Board.Materials.IsLiquid(colorId));
                    target.BeginIncomingStream(color, RibbonHeadTime, Hourglass.Core.Board.Materials.IsLiquid(colorId));
                    StreamStarted?.Invoke();
                    Tween.Delay(_cues, arrival, () => StreamLanded?.Invoke());
                    source.AnimateDrain(sourceCountBefore, amount, pourDuration);
                    target.AnimateFill(targetCountBefore, amount, colorId, pourDuration, arrival, landing);
                })
                // Loose grains peel off the sheet for as long as sand leaves the lip.
                .Chain(Tween.Custom(this, 0f, 1f, pourDuration, (view, _) => view.EmitGrains(source, target, color, lipSide)))
                .ChainCallback(() =>
                {
                    // The last sand leaves the lip: the sheet's tail falls after it, outside and then inside.
                    _ribbonEnd = Time.time;
                    target.EndIncomingStream(RibbonHeadTime);
                })
                .Chain(Tween.LocalEulerAngles(source.Body, new Vector3(0f, 0f, tilt), Vector3.zero, ReturnDuration, Ease.InOutQuad))
                .Group(Tween.LocalPosition(st, source.RestPosition, ReturnDuration, Ease.InOutQuad))
                .ChainCallback(() =>
                {
                    if (source != null)
                    {
                        source.SnapToRest();
                        source.SetOnTop(false);
                        source.SetLidOpen(false, LidCloseDuration);
                        Tween.Delay(_cues, LidCloseDuration, () => LidMoved?.Invoke(false));
                    }
                })
                // Wait until the last unit in the target is full (the stream's tail has landed by then too):
                // the next redraw would snap a unit that is still rising.
                .ChainDelay(PourTiming.HoldAfterReturn(arrival, amount, pourDuration, ReturnDuration))
                .ChainCallback(() =>
                {
                    if (target != null)
                    {
                        target.SetLidOpen(false, LidCloseDuration);
                        Tween.Delay(_cues, LidCloseDuration, () => LidMoved?.Invoke(false));
                    }

                    // Not here: onDone replays buffered taps, which stop tweens on glasses this sequence still
                    // owns ("nested" tweens). Fire it next frame, once the sequence is gone.
                    _deferredDone = onDone;
                });
        }

        private void Update()
        {
            if (_ribbonSource != null)
            {
                UpdateRibbon();
            }

            if (_deferredDone != null)
            {
                Action done = _deferredDone;
                _deferredDone = null;
                done();
            }
        }

        public void PlayFlip(int glass, IReadOnlyList<int> flippedColors, Action onDone)
        {
            ShowFlipButton(-1);
            GlassView view = _glasses[glass];
            Burst(view.transform.position, new Color(1f, 0.92f, 0.7f), 10);
            view.AnimateFlip(flippedColors, FlipDuration, onApex: () =>
            {
                // The hook moment: a beat of weight at the top of the turn.
                Burst(view.transform.position, new Color(1f, 0.95f, 0.75f), 18);
                Shake(0.25f);
            }, onFlowStart: () => NeckFlowStarted?.Invoke(), onDone: () =>
            {
                view.SetLifted(false);
                _deferredDone = onDone; // same reason as in PlayPour
            });
        }

        public void CelebrateGlass(int glass)
        {
            GlassView view = _glasses[glass];
            view.Celebrate();
            Burst(view.transform.position + Vector3.up * GlassView.Height * 0.3f * view.Scale, new Color(1f, 0.95f, 0.6f), 24);
        }

        /// <summary>End-of-level fanfare: glasses bounce in a wave and spray sand confetti in their colours.</summary>
        public void CelebrateAll(SandBoard board)
        {
            Shake(0.35f);
            for (int g = 0; g < _glasses.Count; g++)
            {
                GlassView view = _glasses[g];
                Color color = board != null && g < board.GlassCount && !board.IsEmpty(g)
                    ? _config.SandColor(board.TopColor(g))
                    : new Color(1f, 0.95f, 0.7f);
                Tween.Delay(this, g * 0.07f, board2 =>
                {
                    if (view != null)
                    {
                        view.Celebrate();
                        board2.Confetti(view.MouthWorld, color);
                    }
                });
            }
        }

        private void Confetti(Vector3 position, Color color)
        {
            _grains.transform.position = position;
            for (int i = 0; i < 26; i++)
            {
                var emit = new ParticleSystem.EmitParams
                {
                    position = position,
                    velocity = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(3.5f, 6.5f), 0f),
                    startColor = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.35f)),
                    startLifetime = UnityEngine.Random.Range(0.7f, 1.1f),
                    startSize = UnityEngine.Random.Range(0.07f, 0.14f)
                };
                _grains.Emit(emit, 1);
            }
        }

        private void EmitGrains(GlassView source, GlassView target, Color color, int lipSide)
        {
            if (source == null || target == null)
            {
                return;
            }

            // Stray grains peel off the edges of the sheet coming over the lip.
            Vector3 start = source.Body.TransformPoint(GlassView.LipLocal(lipSide)
                + new Vector3(-lipSide * UnityEngine.Random.Range(0f, 0.18f), 0f, 0f));
            Vector3 end = target.MouthWorld + Vector3.down * 0.25f * target.Scale;
            float g = Physics.gravity.y * GrainGravity;
            float t = GrainFlightTime;
            for (int i = 0; i < GrainsPerTick; i++)
            {
                Vector3 jitter = new Vector3(UnityEngine.Random.Range(-0.08f, 0.08f), 0f, 0f) * target.Scale;
                // Velocity that lands at 'end' after t seconds under gravity g.
                Vector3 velocity = (end + jitter - start) / t - 0.5f * g * t * Vector3.up;
                var emit = new ParticleSystem.EmitParams
                {
                    position = start,
                    velocity = velocity,
                    startColor = Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.25f)),
                    startLifetime = t * UnityEngine.Random.Range(0.95f, 1.05f),
                    startSize = UnityEngine.Random.Range(0.05f, 0.09f) * target.Scale
                };
                _grains.Emit(emit, 1);
            }
        }

        private void Shake(float strength)
        {
            if (_camera != null)
            {
                Tween.ShakeCamera(_camera, strength, 0.25f);
            }
        }

        public void Clear()
        {
            _deferredDone = null;
            Tween.StopAll(onTarget: _cues);
            if (_pourSequence.isAlive)
            {
                _pourSequence.Stop(); // callers rebuild or leave the level; the presenter resets its busy flag
            }

            StopRibbon();

            foreach (GlassView glass in _glasses)
            {
                if (glass != null)
                {
                    Destroy(glass.gameObject);
                }
            }

            _glasses.Clear();
            foreach (SpriteRenderer shelf in _shelves)
            {
                shelf.gameObject.SetActive(false); // an empty board shows no shelves behind the hub
            }

            ShowFlipButton(-1);
        }

        /// <summary>Distance from a glass's centre down to where its bottom cap meets the shelf, in glass units.</summary>
        private const float ShelfContactY = 1.81f;
        private const float ShelfOverhang = 0.5f; // the plank reaches past the outer glasses by this much each side
        private const int ShelfOrder = -5;        // behind every glass, in front of the background
        private readonly List<SpriteRenderer> _shelves = new List<SpriteRenderer>();

        private void PlaceShelf(int row, float centerX, float y, float rowWidth, float scale)
        {
            Sprite sprite = _config.HourglassArt != null ? _config.HourglassArt.Shelf : null;
            if (sprite == null)
            {
                return;
            }

            while (_shelves.Count <= row)
            {
                var shelf = new GameObject("Shelf" + _shelves.Count).AddComponent<SpriteRenderer>();
                shelf.transform.SetParent(transform, false);
                shelf.sprite = sprite;
                shelf.drawMode = SpriteDrawMode.Sliced;
                shelf.sortingOrder = ShelfOrder;
                _shelves.Add(shelf);
            }

            SpriteRenderer plank = _shelves[row];
            plank.gameObject.SetActive(true);
            plank.transform.localPosition = transform.InverseTransformPoint(new Vector3(centerX, y - ShelfContactY * scale, 0f));
            plank.transform.localScale = Vector3.one * scale;
            plank.size = new Vector2(rowWidth / scale + ShelfOverhang * 2f, sprite.bounds.size.y);
        }

        private void Layout()
        {
            foreach (SpriteRenderer shelf in _shelves)
            {
                shelf.gameObject.SetActive(false);
            }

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
                PlaceShelf(r, _area.center.x, y, rowWidth - (slot - GlassView.Width * scale), scale);
                for (int i = 0; i < inRow; i++, index++)
                {
                    float x = _area.center.x - rowWidth * 0.5f + slot * (i + 0.5f);
                    Vector3 local = transform.InverseTransformPoint(new Vector3(x, y, 0f));
                    _glasses[index].SetRestPosition(local, scale);
                }
            }
        }

        private const int RibbonPoints = 16;
        private const float RibbonWidth = 0.26f; // at the lip; the falling sheet narrows as it speeds up
        /// <summary>Seconds the sheet's head (and later its tail) takes from the lip to the target's mouth.</summary>
        private const float RibbonHeadTime = 0.09f;
        private static readonly int LengthId = Shader.PropertyToID("_Length");

        private GlassView _ribbonSource;
        private GlassView _ribbonTarget;
        private int _ribbonLip;
        private float _ribbonStart;
        private float _ribbonEnd = float.MaxValue;
        private MaterialPropertyBlock _ribbonBlock;
        private bool _ribbonLiquid;
        private Vector3 _ribbonFrom;
        private Vector3 _ribbonVelocity;
        private static readonly int LiquidId = Shader.PropertyToID("_Liquid");
        private readonly Gradient _ribbonGradient = new Gradient();
        private readonly GradientColorKey[] _ribbonColors = new GradientColorKey[2];
        private static readonly GradientAlphaKey[] RibbonAlphas = { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };

        /// <summary>The sheet of sand between glasses: a ribbon along the grains' ballistic arc (Hourglass/SandStream).</summary>
        private LineRenderer CreateRibbon()
        {
            var ribbon = new GameObject("SandRibbon").AddComponent<LineRenderer>();
            ribbon.transform.SetParent(transform, false);
            ribbon.sharedMaterial = _config.StreamMaterial != null ? _config.StreamMaterial : _config.ParticleMaterial;
            ribbon.useWorldSpace = true;
            ribbon.positionCount = RibbonPoints;
            ribbon.textureMode = LineTextureMode.Stretch;
            ribbon.numCapVertices = 0;
            ribbon.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 0.62f), new Keyframe(1f, 0.4f));
            ribbon.sortingOrder = 100;
            ribbon.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ribbon.receiveShadows = false;
            ribbon.enabled = false;
            _ribbonBlock = new MaterialPropertyBlock();
            return ribbon;
        }

        private void StartRibbon(GlassView source, GlassView target, Color color, int lipSide, bool liquid)
        {
            _ribbonLiquid = liquid;
            _ribbonColors[0] = new GradientColorKey(Color.Lerp(color, Color.white, 0.1f), 0f);
            _ribbonColors[1] = new GradientColorKey(color, 1f);
            _ribbonGradient.SetKeys(_ribbonColors, RibbonAlphas);
            _ribbon.colorGradient = _ribbonGradient;
            _ribbonSource = source;
            _ribbonTarget = target;
            _ribbonLip = lipSide;
            _ribbonStart = Time.time;
            _ribbonEnd = float.MaxValue;
            UpdateRibbon();
        }

        private void StopRibbon()
        {
            _ribbonSource = null;
            _ribbonTarget = null;
            _ribbonEnd = float.MaxValue;
            if (_ribbon != null)
            {
                _ribbon.enabled = false;
            }
        }

        /// <summary>
        /// Traces the visible part of the arc every frame: the head grows from the lip to the target's mouth, and
        /// after the pour the tail follows it in. The source is still tilting, so the arc is re-solved each time.
        /// </summary>
        private void UpdateRibbon()
        {
            GlassView source = _ribbonSource;
            GlassView target = _ribbonTarget;
            if (source == null || target == null)
            {
                StopRibbon();
                return;
            }

            float now = Time.time;
            float head = Mathf.Clamp01((now - _ribbonStart) / RibbonHeadTime);
            float tail = Mathf.Clamp01((now - _ribbonEnd) / RibbonHeadTime);
            if (tail >= 1f)
            {
                StopRibbon();
                return;
            }

            // The sheet's centre sits a little inside the lip, so its wide head covers the rim; it ends in the
            // middle of the target's mouth, where the stream inside the glass takes over. Once the pour stops, the
            // arc freezes where the sand left: the source glides home while the tail is still falling.
            float g = Physics.gravity.y * GrainGravity;
            float flight = GrainFlightTime;
            if (tail <= 0f)
            {
                _ribbonFrom = source.Body.TransformPoint(GlassView.LipLocal(_ribbonLip) + new Vector3(-_ribbonLip * 0.08f, 0f, 0f));
                Vector3 end = target.transform.TransformPoint(new Vector3(0f, GlassView.Height * 0.5f, 0f));
                _ribbonVelocity = (end - _ribbonFrom) / flight - 0.5f * g * flight * Vector3.up;
            }

            Vector3 start = _ribbonFrom;
            Vector3 velocity = _ribbonVelocity;
            float length = 0f;
            Vector3 previous = start;
            for (int i = 0; i < RibbonPoints; i++)
            {
                float t = Mathf.Lerp(tail, head, i / (RibbonPoints - 1f)) * flight;
                Vector3 point = start + velocity * t + 0.5f * g * t * t * Vector3.up;
                _ribbon.SetPosition(i, point);
                length += i > 0 ? Vector3.Distance(previous, point) : 0f;
                previous = point;
            }

            _ribbon.enabled = head > tail;
            _ribbon.widthMultiplier = RibbonWidth * target.Scale * (1f + 0.06f * Mathf.Sin(now * 40f));
            _ribbonBlock.SetFloat(LengthId, Mathf.Max(length, 0.01f));
            _ribbonBlock.SetFloat(LiquidId, _ribbonLiquid ? 1f : 0f);
            _ribbon.SetPropertyBlock(_ribbonBlock);
        }

        private void Burst(Vector3 position, Color color, int count)
        {
            _particles.transform.position = position;
            var emit = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
            _particles.Emit(emit, count);
        }

        private ParticleSystem CreateParticles(string name, float gravity, ParticleSystem.MinMaxCurve lifetime)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.gravityModifier = gravity;
            main.maxParticles = 600;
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
            if (_pourSequence.isAlive)
            {
                _pourSequence.Stop(); // before the glasses' own OnDestroy touches tweens nested in it
            }

            Tween.StopAll(onTarget: _cues); // a plain object: PrimeTween cannot see that the board is gone

            if (_flipButton != null)
            {
                Tween.StopAll(onTarget: _flipButton);
            }
        }
    }
}
