using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using PrimeTween;
using UnityEngine;
using UnityEngine.Rendering;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// One hourglass on screen: glass, wooden caps, sand units masked to the glass interior, and its animations.
    /// Passive view: it shows what it is told and never reads the model.
    /// </summary>
    public sealed class GlassView : MonoBehaviour
    {
        public const float Width = 1.5f;
        public const float Height = 3.4f;
        public const float SandHeight = 3.0f;
        private const float LiftHeight = 0.45f;
        private const int BackCapOrder = 0;
        private const int SandOrder = 1;
        private const int GlassOrder = 5;
        private const int CapOrder = 6;
        // Centres of the top collar and lid; must match COLLAR_Z and LID_Z in tools/blender/render_hourglass.py.
        private const float CollarY = 1.63f;
        private const float LidY = 1.76f;

        private static readonly Color CapColor = new Color(0.55f, 0.35f, 0.22f);
        private static readonly Color CapLockedColor = new Color(0.30f, 0.33f, 0.40f);
        private static readonly Color GlassTint = new Color(1f, 1f, 1f, 0.85f);

        /// <summary>Must match MAX_LAYERS in Hourglass/SandContent.shader.</summary>
        public const int MaxLayers = 8;

        private static readonly int CountId = Shader.PropertyToID("_Count");
        private static readonly int TopsId = Shader.PropertyToID("_Tops");
        private static readonly int ColorsId = Shader.PropertyToID("_Colors");
        private static readonly int UpTopsId = Shader.PropertyToID("_UpTops");
        private static readonly int UpBaseId = Shader.PropertyToID("_UpBase");
        private static readonly int HeapId = Shader.PropertyToID("_Heap");
        private static readonly int StreamOnId = Shader.PropertyToID("_StreamOn");
        private static readonly int StreamTopId = Shader.PropertyToID("_StreamTop");
        private static readonly int StreamBottomId = Shader.PropertyToID("_StreamBottom");
        private static readonly int StreamHalfId = Shader.PropertyToID("_StreamHalf");
        private const float MouthY = 1.68f;           // where a stream enters the glass (shader MOUTH_Y)
        private const float InnerFallSpeed = 15f;     // units per second a stream head or tail falls inside
        private const float IncomingHalfWidth = 0.055f;
        private const float NeckHalfWidth = 0.035f;
        private static readonly int StreamColorId = Shader.PropertyToID("_StreamColor");
        private static readonly int SlumpId = Shader.PropertyToID("_Slump");
        private static readonly int SpillId = Shader.PropertyToID("_Spill");
        private static readonly int SpillSideId = Shader.PropertyToID("_SpillSide");
        private static readonly int SpillFromId = Shader.PropertyToID("_SpillFrom");
        private static readonly int SpillColorId = Shader.PropertyToID("_SpillColor");
        private const float ReposeAngle = 34f;   // dry sand never stands steeper than this
        private const float MaxSlumpAngle = 50f; // keeps the slanted surface inside the glass
        private const float LiquidMaxSlope = 66f; // a level surface in a 72-degree tilt, kept inside the glass
        /// <summary>Inner radius of the glass at the mouth (shader Radius(1.7)).</summary>
        private const float MouthRadius = 0.69f;
        private const float HeapSettleSpeed = 4f; // per second, so the cone settles in about 0.25 s
        private static Mesh s_contentQuad;

        /// <summary>
        /// One unit of sand. <see cref="Amount"/> (0..1) is the part resting in the lower stack, tweened by pours;
        /// <see cref="Upper"/> (0..1) is the part still above the neck while it flows down after a flip.
        /// </summary>
        private sealed class SandSlot
        {
            public Color Color;
            public float Amount;
            public float Upper;
            public bool Liquid;
        }

        /// <summary>
        /// Tween target for the neck flow after a flip, so the flow can be stopped on its own (Show, OnDestroy).
        /// It holds no state the view reads.
        /// </summary>
        private sealed class FlowState
        {
        }

        private readonly List<SandSlot> _slots = new List<SandSlot>();
        private readonly FlowState _flow = new FlowState();
        private readonly float[] _tops = new float[MaxLayers];
        private readonly float[] _upTops = new float[MaxLayers];
        private float _heap;
        private float _heapFrom;
        private float _heapUntil;
        private float _spillUntil;
        private SpriteRenderer _shadow;
        private const int ShadowOrder = -2;
        private const float ShadowAlpha = 0.45f;
        private const float ShadowContactY = 1.81f; // BoardView.ShelfContactY
        private bool _incoming;
        private Color _incomingColor;
        private bool _incomingLiquid;
        private float _incomingStart;
        private float _incomingEnd = float.MaxValue;
        private SortingGroup _group;
        private const int OnTopOrder = 50; // above every glass at rest, below the stream ribbon (100)
        private Color _spillColor;
        private bool _spillLiquid;
        private readonly Vector4[] _colors = new Vector4[MaxLayers];
        private readonly List<SpriteRenderer> _caps = new List<SpriteRenderer>();
        // The lid hinges on one edge and swings past upright (like a flip-top jar), so it stands clear of the
        // mouth and of the stream: rotate about the centre by LidOpenAngle, then shift the centre so the hinge edge
        // stays put (plus a small lift). At 100 degrees the lid stands almost vertical just outside its hinge, so
        // it barely reaches into the next column. Values are for a hinge on the right edge; a left hinge mirrors them.
        private const float LidOpenAngle = -100f;
        private const float LidHalfWidth = 0.92f; // cap radius in tools/blender/render_hourglass.py
        private static readonly Vector3 LidOpenOffset = new Vector3(
            LidHalfWidth * (1f - Mathf.Cos(-LidOpenAngle * Mathf.Deg2Rad)),
            LidHalfWidth * Mathf.Sin(-LidOpenAngle * Mathf.Deg2Rad) + 0.06f, 0f);
        private Transform _lid;
        private Vector3 _lidRest;
        private MeshRenderer _content;
        private MaterialPropertyBlock _block;
        private Transform _body;
        private SpriteRenderer _glass;
        private SpriteRenderer _glow;
        private SpriteRenderer _lockMark;
        private GameConfig _config;
        private Color _capRestColor;
        private int _capacity;
        private float _unitHeight;
        private Vector3 _restPosition;
        private bool _lifted;
        private Sequence _flipSequence;

        public int Index { get; private set; }
        public Transform Body => _body;
        public Vector3 RestPosition => _restPosition;
        public float Scale => transform.localScale.x;

        /// <summary>World position of the glass mouth (top centre) at rest.</summary>
        public Vector3 MouthWorld => transform.TransformPoint(new Vector3(0f, Height * 0.5f, 0f));

        public void Build(int index, int capacity, bool flippable, SpriteFactory sprites, GameConfig config)
        {
            Index = index;
            _config = config;
            _capacity = capacity;
            _unitHeight = SandHeight / capacity;

            _group = gameObject.AddComponent<SortingGroup>();
            _group.sortingOrder = index;
            var collider = gameObject.AddComponent<BoxCollider2D>();
            // Generous hit zone: the whole column above and below the glass counts as the glass.
            collider.size = new Vector2(Width + 0.4f, Height + 1.0f); // stays below the two-row spacing

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            // A soft contact shadow on the shelf; it stays on the shelf when the glass lifts or flies, and fades.
            _shadow = CreateRenderer("Shadow", sprites.SoftCircle(), ShadowOrder, transform);
            _shadow.transform.localPosition = new Vector3(0f, -ShadowContactY, 0f);
            _shadow.transform.localScale = new Vector3(2.5f, 0.42f, 1f);
            _shadow.color = new Color(0.12f, 0.05f, 0.08f, ShadowAlpha);

            _glow = CreateRenderer("Glow", sprites.SoftCircle(), -1, _body);
            _glow.transform.localScale = new Vector3(Width * 1.9f, Height * 1.25f, 1f);
            _glow.color = new Color(1f, 0.95f, 0.6f, 0f);

            BuildContent(capacity);

            HourglassArt art = config.HourglassArt;
            if (art != null)
            {
                BuildRenderedShell(art, flippable);
            }
            else
            {
                BuildProceduralShell(sprites, flippable);
            }

            if (!flippable)
            {
                _lockMark = CreateRenderer("WetMark", sprites.Icon(IconKind.Drop), CapOrder + 2, _body);
                _lockMark.transform.localPosition = new Vector3(0f, -Height * 0.5f, 0f);
                _lockMark.transform.localScale = Vector3.one * 0.32f;
                _lockMark.color = new Color(0.55f, 0.85f, 1f);
            }
        }

        /// <summary>
        /// The sand: one quad drawn by Hourglass/SandContent, which reads the layer heights and colours that
        /// <see cref="LateUpdate"/> pushes every frame. The shader clips to the glass profile itself.
        /// </summary>
        private void BuildContent(int capacity)
        {
            if (capacity > MaxLayers)
            {
                Debug.LogError($"[GlassView] Capacity {capacity} exceeds the shader limit of {MaxLayers} layers.");
            }

            if (_config.SandMaterial == null)
            {
                Debug.LogError("[GlassView] GameConfig has no sand material; run Hourglass > Setup > 2 Create Config Assets.");
            }

            var content = new GameObject("Content");
            content.transform.SetParent(_body, false);
            content.AddComponent<MeshFilter>().sharedMesh = ContentQuad;
            _content = content.AddComponent<MeshRenderer>();
            _content.sharedMaterial = _config.SandMaterial;
            _content.sortingOrder = SandOrder;
            _content.shadowCastingMode = ShadowCastingMode.Off;
            _content.receiveShadows = false;
            _block = new MaterialPropertyBlock();
            for (int i = 0; i < Mathf.Min(capacity, MaxLayers); i++)
            {
                _slots.Add(new SandSlot());
            }
        }

        /// <summary>Quad in glass-local units covering the interior plus the top ellipse.</summary>
        private static Mesh ContentQuad
        {
            get
            {
                if (s_contentQuad == null)
                {
                    const float HalfX = Width * 0.5f + 0.05f;
                    const float HalfY = SandHeight * 0.5f + 0.25f;
                    s_contentQuad = new Mesh
                    {
                        name = "SandContentQuad",
                        vertices = new[]
                        {
                            new Vector3(-HalfX, -HalfY), new Vector3(HalfX, -HalfY),
                            new Vector3(HalfX, HalfY), new Vector3(-HalfX, HalfY)
                        },
                        triangles = new[] { 0, 2, 1, 0, 3, 2 }
                    };
                    s_contentQuad.RecalculateBounds();
                }

                return s_contentQuad;
            }
        }

        private void LateUpdate()
        {
            if (_shadow != null)
            {
                Vector3 rest = transform.parent != null ? transform.parent.TransformPoint(_restPosition) : _restPosition;
                _shadow.transform.position = rest + Vector3.down * (ShadowContactY * Scale);
                float lift = Vector3.Distance(transform.position, rest) / Mathf.Max(0.01f, Scale);
                _shadow.color = new Color(0.12f, 0.05f, 0.08f, ShadowAlpha * Mathf.Clamp01(1f - lift * 0.9f));
            }

            if (_content == null)
            {
                return;
            }

            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            float y = -SandHeight * 0.5f;
            float upperTotal = 0f;
            int streamUnit = -1;
            bool topLiquid = false;
            for (int i = 0; i < MaxLayers; i++)
            {
                if (i < _slots.Count)
                {
                    SandSlot slot = _slots[i];
                    y += Mathf.Clamp01(slot.Amount) * _unitHeight;
                    upperTotal += Mathf.Clamp01(slot.Upper) * _unitHeight;
                    if (streamUnit < 0 && slot.Upper > 0f)
                    {
                        streamUnit = i;
                    }

                    Color c = linear ? slot.Color.linear : slot.Color;
                    float kind = slot.Liquid ? 0.5f : 1f; // the shader draws liquids glossy and grain-free
                    _colors[i] = new Vector4(c.r, c.g, c.b, slot.Amount > 0f || slot.Upper > 0f ? kind : 0f);
                    if (slot.Amount > 0f)
                    {
                        topLiquid = slot.Liquid;
                    }
                }
                else
                {
                    _colors[i] = Vector4.zero;
                }

                _tops[i] = y;
            }

            // The upper stack hangs from the ceiling and drains from its bottom, unit 0 first.
            float upBase = SandHeight * 0.5f - upperTotal;
            float up = upBase;
            for (int i = 0; i < MaxLayers; i++)
            {
                up += i < _slots.Count ? Mathf.Clamp01(_slots[i].Upper) * _unitHeight : 0f;
                _upTops[i] = up;
            }

            float heapTarget = Time.time >= _heapFrom && Time.time < _heapUntil ? 1f : 0f;
            _heap = Mathf.MoveTowards(_heap, heapTarget, HeapSettleSpeed * Time.deltaTime);

            // A tilted glass: the free surface slumps towards the lower wall, up to the angle of repose; past
            // ~100 degrees (mid-flip) it fades out, the flow after the flip takes over.
            Vector3 upLocal = _body.InverseTransformDirection(Vector3.up);
            float tilt = Mathf.Atan2(upLocal.x, upLocal.y) * Mathf.Rad2Deg; // +: turned anticlockwise
            // Sand slumps to its angle of repose; a liquid's surface stays (nearly) level.
            float slumpAngle = (topLiquid ? Mathf.Min(Mathf.Abs(tilt), LiquidMaxSlope)
                    : Mathf.Clamp(Mathf.Abs(tilt) - ReposeAngle, 0f, MaxSlumpAngle))
                * Mathf.InverseLerp(140f, 100f, Mathf.Abs(tilt));
            float slump = Mathf.Tan(slumpAngle * Mathf.Deg2Rad) * Mathf.Sign(tilt);
            bool spilling = Time.time < _spillUntil && Mathf.Abs(tilt) > 30f;
            Color spill = linear ? _spillColor.linear : _spillColor;

            // Two kinds of stream: sand poured in from above (mouth down to the sand), or the neck flow after a
            // flip. The poured stream's head falls from the mouth, and once the pour stops its tail follows.
            bool streaming = streamUnit >= 0 && upBase > y + 0.01f;
            float streamTop = upBase;
            float streamBottom = y - 0.05f; // a little into the heap, under its tip
            float streamHalf = NeckHalfWidth;
            Vector4 streamColor = streaming ? _colors[streamUnit] : Vector4.zero;
            if (_incoming)
            {
                float now = Time.time;
                float head = MouthY - Mathf.Max(0f, now - _incomingStart) * InnerFallSpeed;
                float tail = MouthY - Mathf.Max(0f, now - _incomingEnd) * InnerFallSpeed;
                if (tail <= y)
                {
                    _incoming = false;
                }
                else if (now >= _incomingStart)
                {
                    Color c = linear ? _incomingColor.linear : _incomingColor;
                    c.a = _incomingLiquid ? 0.5f : 1f;
                    streaming = true;
                    streamTop = tail;
                    streamBottom = Mathf.Max(head, y - 0.05f);
                    streamHalf = IncomingHalfWidth;
                    streamColor = new Vector4(c.r, c.g, c.b, c.a);
                }
            }
            _block ??= new MaterialPropertyBlock(); // not serialized: lost on a script reload during Play Mode
            _block.SetFloat(CountId, _slots.Count);
            _block.SetFloatArray(TopsId, _tops);
            _block.SetFloatArray(UpTopsId, _upTops);
            _block.SetFloat(UpBaseId, upBase);
            _block.SetVectorArray(ColorsId, _colors);
            _block.SetFloat(HeapId, _heap);
            _block.SetFloat(StreamOnId, streaming ? 1f : 0f);
            _block.SetFloat(StreamTopId, streamTop);
            _block.SetFloat(StreamBottomId, streamBottom);
            _block.SetFloat(StreamHalfId, streamHalf);
            _block.SetVector(StreamColorId, streamColor);
            _block.SetFloat(SlumpId, slump);
            _block.SetFloat(SpillId, spilling ? 1f : 0f);
            _block.SetFloat(SpillSideId, tilt > 0f ? -1f : 1f); // the lower wall: local -x when turned anticlockwise
            _block.SetFloat(SpillFromId, y);
            _block.SetVector(SpillColorId, new Vector4(spill.r, spill.g, spill.b, _spillLiquid ? 0.5f : 1f));
            _content.SetPropertyBlock(_block);
        }

        /// <summary>Blender renders: glass shell, posts over it, a collar and lid on top, a cap at the bottom.</summary>
        private void BuildRenderedShell(HourglassArt art, bool flippable)
        {
            _capRestColor = flippable ? Color.white : art.WetTint;
            _glass = CreateRenderer("Glass", art.Glass, GlassOrder, _body);
            Color glassTint = flippable ? Color.white : Color.Lerp(Color.white, art.WetTint, 0.6f);
            _glass.color = new Color(glassTint.r, glassTint.g, glassTint.b, art.GlassOpacity);
            if (art.Posts != null)
            {
                SpriteRenderer posts = CreateRenderer("Posts", art.Posts, GlassOrder + 1, _body);
                posts.color = _capRestColor;
            }

            // The camera looks down, so the bottom cap's top face shows through the glass foot: that cap goes
            // behind the sand and glass (the renders cut away whatever a cap hides). On top, a fixed collar
            // frames the mouth and a lid rests on it; the lid alone hinges open for a pour.
            if (art.HasCollarAndLid)
            {
                SpriteRenderer collar = CreateRenderer("Collar", art.Collar, CapOrder, _body);
                collar.transform.localPosition = new Vector3(0f, CollarY, 0f);
                collar.color = _capRestColor;
                _caps.Add(collar);

                SpriteRenderer lid = CreateRenderer("Lid", art.Lid, CapOrder + 1, _body);
                lid.transform.localPosition = new Vector3(0f, LidY, 0f);
                lid.color = _capRestColor;
                _caps.Add(lid);
                _lid = lid.transform;
                _lidRest = _lid.localPosition;

                SpriteRenderer bottom = CreateRenderer("Cap", art.Cap, BackCapOrder, _body);
                bottom.transform.localPosition = new Vector3(0f, -Height * 0.5f, 0f);
                bottom.color = _capRestColor;
                _caps.Add(bottom);
                return;
            }

            foreach (float y in new[] { Height * 0.5f, -Height * 0.5f })
            {
                SpriteRenderer plate = CreateRenderer("Cap", art.Cap, y > 0f ? CapOrder : BackCapOrder, _body);
                plate.transform.localPosition = new Vector3(0f, y, 0f);
                plate.color = _capRestColor;
                _caps.Add(plate);
                if (y > 0f)
                {
                    _lid = plate.transform;
                    _lidRest = _lid.localPosition;
                }
            }
        }

        /// <summary>Procedural fallback: SDF glass and flat rounded caps.</summary>
        private void BuildProceduralShell(SpriteFactory sprites, bool flippable)
        {
            _glass = CreateRenderer("Glass", sprites.HourglassGlass(150, 340), GlassOrder, _body);
            _glass.color = GlassTint;
            _capRestColor = flippable ? CapColor : CapLockedColor;
            foreach (float y in new[] { Height * 0.5f, -Height * 0.5f })
            {
                SpriteRenderer plate = CreateRenderer("Cap", sprites.RoundedRect(12), CapOrder, _body);
                plate.drawMode = SpriteDrawMode.Sliced;
                plate.size = new Vector2(Width + 0.3f, 0.26f);
                plate.transform.localPosition = new Vector3(0f, y, 0f);
                plate.color = _capRestColor;
                _caps.Add(plate);
                if (y > 0f)
                {
                    _lid = plate.transform;
                    _lidRest = _lid.localPosition;
                }
            }
        }

        public void SetRestPosition(Vector3 localPosition, float scale)
        {
            _restPosition = localPosition;
            transform.localPosition = localPosition;
            transform.localScale = Vector3.one * scale;
        }

        /// <summary>Shows the colours bottom to top immediately.</summary>
        public void Show(IReadOnlyList<int> colors)
        {
            _incoming = false;
            Tween.StopAll(onTarget: _flow);
            for (int i = 0; i < _slots.Count; i++)
            {
                SandSlot slot = _slots[i];
                Tween.StopAll(onTarget: slot);
                bool filled = i < colors.Count;
                slot.Amount = filled ? 1f : 0f;
                slot.Upper = 0f;
                if (filled)
                {
                    slot.Color = _config.SandColor(colors[i]);
                    slot.Liquid = Hourglass.Core.Board.Materials.IsLiquid(colors[i]);
                }
            }
        }

        public void SetLifted(bool lifted, bool animate = true)
        {
            if (_lifted == lifted)
            {
                return;
            }

            _lifted = lifted;
            Vector3 target = _restPosition + (lifted ? Vector3.up * LiftHeight * Scale : Vector3.zero);
            Tween.StopAll(onTarget: transform);
            if (animate)
            {
                Tween.LocalPosition(transform, target, 0.1f, Ease.OutBack);
            }
            else
            {
                transform.localPosition = target;
            }
        }

        /// <summary>
        /// Puts the glass back at rest without stopping tweens. For use from inside a sequence callback, where
        /// stopping the sequence's own nested tweens is not allowed.
        /// </summary>
        public void SnapToRest()
        {
            _lifted = false;
            transform.localPosition = _restPosition;
            _body.localRotation = Quaternion.identity;
            _body.localScale = Vector3.one;
        }

        public void ResetPose()
        {
            CloseLidNow();
            _lifted = false;
            Tween.StopAll(onTarget: transform);
            Tween.StopAll(onTarget: _body);
            transform.localPosition = _restPosition;
            _body.localRotation = Quaternion.identity;
            _body.localScale = Vector3.one;
        }

        /// <summary>Draws this glass above the others while it flies over them to pour.</summary>
        public void SetOnTop(bool onTop)
        {
            if (_group != null)
            {
                _group.sortingOrder = onTop ? OnTopOrder : Index;
            }
        }

        /// <summary>
        /// Point on the mouth's rim, glass-local: <paramref name="side"/> -1 = left lip, +1 = right lip. A pour
        /// leaves over the lower lip of the tilted glass.
        /// </summary>
        public static Vector3 LipLocal(int side) => new Vector3(side * MouthRadius, Height * 0.5f - 0.03f, 0f);

        /// <summary>Lowers the top <paramref name="count"/> of <paramref name="filled"/> units away.</summary>
        public void AnimateDrain(int filled, int count, float duration)
        {
            if (filled > 0 && filled <= _slots.Count)
            {
                _spillColor = _slots[filled - 1].Color;
                _spillLiquid = _slots[filled - 1].Liquid;
                _spillUntil = Time.time + duration;
            }

            for (int i = Mathf.Max(0, filled - count); i < filled && i < _slots.Count; i++)
            {
                SandSlot slot = _slots[i];
                Tween.StopAll(onTarget: slot);
                Tween.Custom(slot, 1f, 0f, duration, (t, k) => t.Amount = k, Ease.InQuad);
            }
        }

        /// <summary>Raises <paramref name="count"/> units of <paramref name="colorId"/> on top of <paramref name="filled"/>.</summary>
        public void AnimateFill(int filled, int count, int colorId, float duration, float startDelay = 0f, int landing = -1)
        {
            Color color = _config.SandColor(colorId);
            bool liquid = Hourglass.Core.Board.Materials.IsLiquid(colorId);
            int at = landing < 0 || landing > filled ? filled : landing;
            if (at < filled)
            {
                // A heavier liquid slides under lighter ones (spec 08): the lighter layers move up by `count` slots
                // and the new units grow in the gap, so the oil visibly floats up while the water comes in below.
                for (int i = Mathf.Min(filled - 1, _slots.Count - 1 - count); i >= at; i--)
                {
                    SandSlot from = _slots[i];
                    SandSlot to = _slots[i + count];
                    Tween.StopAll(onTarget: from);
                    to.Color = from.Color;
                    to.Liquid = from.Liquid;
                    to.Amount = from.Amount;
                    to.Upper = 0f;
                }
            }

            for (int i = at; i < at + count && i < _slots.Count; i++)
            {
                SandSlot slot = _slots[i];
                Tween.StopAll(onTarget: slot);
                slot.Color = color;
                slot.Liquid = liquid;
                slot.Amount = 0f;
                float delay = startDelay + PourTiming.UnitDelay(i - at, count, duration);
                Tween.Custom(slot, 0f, 1f, duration, (t, k) => t.Amount = k, Ease.OutQuad, startDelay: delay);
            }

            // Landing sand piles into a cone, then settles; nothing piles up before the stream arrives. Liquids
            // never heap.
            _heapFrom = Time.time + startDelay;
            _heapUntil = liquid || at < filled ? _heapFrom : _heapFrom + duration * 1.6f;
        }

        /// <summary>Seconds a stream entering the mouth needs to fall to the current sand surface.</summary>
        public float IncomingFallTime
        {
            get
            {
                float top = -SandHeight * 0.5f;
                foreach (SandSlot slot in _slots)
                {
                    top += Mathf.Clamp01(slot.Amount) * _unitHeight;
                }

                return Mathf.Max(0f, MouthY - top) / InnerFallSpeed;
            }
        }

        /// <summary>A stream poured in from above enters the mouth after <paramref name="enterDelay"/> and falls to the sand.</summary>
        public void BeginIncomingStream(Color color, float enterDelay, bool liquid = false)
        {
            _incoming = true;
            _incomingColor = color;
            _incomingLiquid = liquid;
            _incomingStart = Time.time + enterDelay;
            _incomingEnd = float.MaxValue;
        }

        /// <summary>The poured stream's tail passes the mouth after <paramref name="leaveDelay"/> and falls after the rest.</summary>
        public void EndIncomingStream(float leaveDelay)
        {
            if (_incoming)
            {
                _incomingEnd = Time.time + leaveDelay;
            }
        }

        /// <summary>Seconds the sand needs to run through the neck after a flip.</summary>
        public static float FlowDuration(int units) => units <= 0 ? 0f : 0.12f + 0.07f * units;

        /// <summary>
        /// After the turn the sand sits upside down at the top; it runs through the neck unit by unit, so the
        /// order ends up as <paramref name="flipped"/>. A full glass has nowhere to flow and just settles.
        /// </summary>
        private void StartFlow(IReadOnlyList<int> flipped, Action onFlowStart, Action onDone)
        {
            Show(flipped);
            int units = Mathf.Min(flipped.Count, _slots.Count);
            if (units == 0 || units >= _capacity)
            {
                onDone?.Invoke();
                return;
            }

            for (int i = 0; i < units; i++)
            {
                _slots[i].Amount = 0f;
                _slots[i].Upper = 1f;
            }

            _heapFrom = Time.time;
            _heapUntil = _heapFrom + FlowDuration(units);
            onFlowStart?.Invoke();
            Tween.Custom(_flow, 0f, units, FlowDuration(units), (_, p) =>
                {
                    for (int i = 0; i < units; i++)
                    {
                        float share = Mathf.Clamp01(p - i);
                        _slots[i].Amount = share;
                        _slots[i].Upper = 1f - share;
                    }
                }, Ease.InOutSine)
                .OnComplete(() => onDone?.Invoke());
        }

        /// <summary>
        /// Turns the glass over with a short hang at 90 degrees (the moment the player should feel), then snaps
        /// back to upright showing <paramref name="flipped"/>.
        /// </summary>
        public void AnimateFlip(IReadOnlyList<int> flipped, float duration, Action onApex, Action onFlowStart, Action onDone)
        {
            Tween.StopAll(onTarget: _body);
            _flipSequence = Sequence.Create()
                .Chain(Tween.Scale(_body, new Vector3(1.1f, 0.92f, 1f), duration * 0.12f, Ease.OutQuad))
                .Chain(Tween.LocalEulerAngles(_body, Vector3.zero, new Vector3(0f, 0f, 90f), duration * 0.3f, Ease.InQuad))
                .Group(Tween.Scale(_body, Vector3.one * 1.06f, duration * 0.3f, Ease.OutQuad))
                .ChainCallback(() => onApex?.Invoke())
                .ChainDelay(duration * 0.14f)
                .Chain(Tween.LocalEulerAngles(_body, new Vector3(0f, 0f, 90f), new Vector3(0f, 0f, 180f), duration * 0.34f, Ease.OutBack))
                .Group(Tween.Scale(_body, Vector3.one, duration * 0.34f, Ease.OutQuad))
                .ChainCallback(() =>
                {
                    _body.localRotation = Quaternion.identity;
                    StartFlow(flipped, onFlowStart, onDone);
                });
        }

        /// <summary>Little shake for an illegal tap.</summary>
        public void Shake()
        {
            Tween.StopAll(onTarget: _body);
            _body.localRotation = Quaternion.identity;
            Tween.PunchLocalRotation(_body, new Vector3(0f, 0f, 8f), 0.3f, frequency: 6);
        }

        /// <summary>
        /// Lifts the top cap on a hinge and swings it open so sand can go in or out, or drops it back with a small
        /// bump. The lid is a child of the body, so it stays with a tilted glass. Callers put the hinge on the side
        /// away from the other glass: the source's lid then swings up off its pouring lip, the target's lid stands
        /// behind its mouth instead of in the incoming stream.
        /// </summary>
        public void SetLidOpen(bool open, float duration, bool hingeRight = true)
        {
            if (_lid == null)
            {
                return;
            }

            Tween.StopAll(onTarget: _lid);
            _lid.localScale = Vector3.one; // a close-bump may have been cut short
            Ease ease = open ? Ease.OutBack : Ease.InQuad;
            float side = hingeRight ? 1f : -1f;
            Vector3 offset = new Vector3(LidOpenOffset.x * side, LidOpenOffset.y, 0f);
            Tween.LocalPosition(_lid, open ? _lidRest + offset : _lidRest, duration, ease);
            Tween.LocalRotation(_lid, Quaternion.Euler(0f, 0f, open ? LidOpenAngle * side : 0f), duration, ease);
            if (!open)
            {
                Tween.Scale(_lid, new Vector3(1.08f, 0.82f, 1f), Vector3.one, 0.16f, Ease.OutBack, startDelay: duration);
            }
        }

        private void CloseLidNow()
        {
            if (_lid == null)
            {
                return;
            }

            Tween.StopAll(onTarget: _lid);
            _lid.localPosition = _lidRest;
            _lid.localRotation = Quaternion.identity;
            _lid.localScale = Vector3.one;
        }

        public void Celebrate()
        {
            // Two standalone tweens instead of a Sequence, so StopAll on the glow (hints, a second celebrate)
            // can always cancel them; tweens nested in a Sequence cannot be stopped individually.
            Tween.StopAll(onTarget: _glow);
            _glow.color = new Color(1f, 0.95f, 0.6f, 0f);
            Tween.Alpha(_glow, 0.65f, 0.15f);
            Tween.Alpha(_glow, 0.65f, 0f, 0.6f, Ease.InQuad, startDelay: 0.15f);
            if (!_flipSequence.isAlive)
            {
                Tween.PunchScale(_body, new Vector3(0.12f, 0.12f, 0f), 0.35f, frequency: 5);
            }

            // Caps "snap shut": a squash and a flash of gold.
            foreach (SpriteRenderer cap in _caps)
            {
                Tween.StopAll(onTarget: cap);
                Tween.StopAll(onTarget: cap.transform);
                if (cap.transform == _lid)
                {
                    CloseLidNow(); // a completing pour may still be closing it
                }

                cap.color = CapGold;
                Tween.Color(cap, CapGold, _capRestColor, 0.45f, Ease.InQuad);
                cap.transform.localScale = new Vector3(1.15f, 0.6f, 1f);
                Tween.Scale(cap.transform, Vector3.one, 0.3f, Ease.OutBack);
            }
        }

        private static readonly Color CapGold = new Color(1f, 0.82f, 0.35f);

        /// <summary>Pulsing highlight for hints and the tutorial.</summary>
        public void SetHighlighted(bool on)
        {
            Tween.StopAll(onTarget: _glow);
            if (on)
            {
                _glow.color = new Color(1f, 0.95f, 0.6f, 0.15f);
                Tween.Alpha(_glow, 0.55f, 0.5f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo);
            }
            else
            {
                _glow.color = new Color(1f, 0.95f, 0.6f, 0f);
            }
        }

        private static SpriteRenderer CreateRenderer(string name, Sprite sprite, int order, Transform parent)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }

        private void OnDestroy()
        {
            if (_flipSequence.isAlive)
            {
                _flipSequence.Stop(); // stop the parent; its nested tweens cannot be stopped one by one
            }

            Tween.StopAll(onTarget: transform);
            if (_body != null)
            {
                Tween.StopAll(onTarget: _body);
            }

            Tween.StopAll(onTarget: _flow);
            foreach (SandSlot slot in _slots)
            {
                Tween.StopAll(onTarget: slot);
            }

            foreach (SpriteRenderer cap in _caps)
            {
                if (cap != null)
                {
                    Tween.StopAll(onTarget: cap);
                    Tween.StopAll(onTarget: cap.transform);
                }
            }

            if (_glow != null)
            {
                Tween.StopAll(onTarget: _glow);
            }
        }
    }
}
