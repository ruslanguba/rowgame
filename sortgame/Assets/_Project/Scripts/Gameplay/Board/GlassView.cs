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
        private const float UnitGap = 0.02f;
        private const int BackCapOrder = 0;
        private const int SandOrder = 1;
        private const int GlassOrder = 5;
        private const int CapOrder = 6;

        private static readonly Color CapColor = new Color(0.55f, 0.35f, 0.22f);
        private static readonly Color CapLockedColor = new Color(0.30f, 0.33f, 0.40f);
        private static readonly Color GlassTint = new Color(1f, 1f, 1f, 0.85f);

        private readonly List<SpriteRenderer> _units = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _shines = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _caps = new List<SpriteRenderer>();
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

            var group = gameObject.AddComponent<SortingGroup>();
            group.sortingOrder = index;
            var collider = gameObject.AddComponent<BoxCollider2D>();
            // Generous hit zone: the whole column above and below the glass counts as the glass.
            collider.size = new Vector2(Width + 0.4f, Height + 1.0f); // stays below the two-row spacing

            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);

            _glow = CreateRenderer("Glow", sprites.SoftCircle(), -1, _body);
            _glow.transform.localScale = new Vector3(Width * 1.9f, Height * 1.25f, 1f);
            _glow.color = new Color(1f, 0.95f, 0.6f, 0f);

            HourglassArt art = config.HourglassArt;
            var mask = new GameObject("Mask").AddComponent<SpriteMask>();
            mask.transform.SetParent(_body, false);
            mask.sprite = art != null ? art.Mask : sprites.HourglassMask(150, 340);

            for (int i = 0; i < capacity; i++)
            {
                Sprite sand = sprites.SandBlock;
                SpriteRenderer unit = CreateRenderer("Unit" + i, sand, SandOrder, _body);
                unit.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                unit.transform.localPosition = UnitCenter(i);
                unit.transform.localScale = new Vector3(Width / sand.bounds.size.x, (_unitHeight - UnitGap) / sand.bounds.size.y, 1f);
                _units.Add(unit);

                // Lit top edge: the top fifth of the unit (unit-local space is the 1 x 1 sand sprite).
                SpriteRenderer shine = CreateRenderer("Shine" + i, sprites.SandShine, SandOrder + 1, unit.transform);
                shine.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                shine.transform.localPosition = new Vector3(0f, 0.4f, 0f);
                shine.transform.localScale = new Vector3(1f, 0.2f, 1f);
                _shines.Add(shine);
            }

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
                _lockMark = CreateRenderer("WetMark", sprites.Icon(IconKind.Drop), CapOrder + 1, _body);
                _lockMark.transform.localPosition = new Vector3(0f, -Height * 0.5f, 0f);
                _lockMark.transform.localScale = Vector3.one * 0.32f;
                _lockMark.color = new Color(0.55f, 0.85f, 1f);
            }
        }

        /// <summary>Blender renders: glass shell, posts over it, one cap sprite drawn twice.</summary>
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
            // behind the sand and glass (the renders cut away whatever a cap hides), the top cap in front.
            foreach (float y in new[] { Height * 0.5f, -Height * 0.5f })
            {
                SpriteRenderer plate = CreateRenderer("Cap", art.Cap, y > 0f ? CapOrder : BackCapOrder, _body);
                plate.transform.localPosition = new Vector3(0f, y, 0f);
                plate.color = _capRestColor;
                _caps.Add(plate);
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
            for (int i = 0; i < _units.Count; i++)
            {
                SpriteRenderer unit = _units[i];
                Tween.StopAll(onTarget: unit.transform);
                bool filled = i < colors.Count;
                unit.enabled = filled;
                _shines[i].enabled = filled;
                unit.transform.localPosition = UnitCenter(i);
                unit.transform.localScale = new Vector3(unit.transform.localScale.x, BaseUnitScaleY, 1f);
                if (filled)
                {
                    Color color = _config.SandColor(colors[i]);
                    unit.color = color;
                    _shines[i].color = Color.Lerp(color, Color.white, 0.35f);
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
            _lifted = false;
            Tween.StopAll(onTarget: transform);
            Tween.StopAll(onTarget: _body);
            transform.localPosition = _restPosition;
            _body.localRotation = Quaternion.identity;
            _body.localScale = Vector3.one;
        }

        /// <summary>Shrinks the top <paramref name="count"/> of <paramref name="filled"/> units away.</summary>
        public void AnimateDrain(int filled, int count, float duration)
        {
            for (int i = filled - count; i < filled; i++)
            {
                if (i < 0 || i >= _units.Count)
                {
                    continue;
                }

                Transform unit = _units[i].transform;
                Vector3 pos = UnitCenter(i);
                float baseY = BaseUnitScaleY;
                float height = _unitHeight - UnitGap;
                Tween.Custom(unit, 1f, 0f, duration, (t, k) =>
                {
                    t.localScale = new Vector3(t.localScale.x, baseY * k, 1f);
                    t.localPosition = pos - new Vector3(0f, height * (1f - k) * 0.5f, 0f);
                }, Ease.InQuad);
            }
        }

        /// <summary>Grows <paramref name="count"/> units of <paramref name="colorId"/> on top of <paramref name="filled"/>.</summary>
        public void AnimateFill(int filled, int count, int colorId, float duration)
        {
            Color color = _config.SandColor(colorId);
            for (int i = filled; i < filled + count && i < _units.Count; i++)
            {
                SpriteRenderer unit = _units[i];
                unit.enabled = true;
                _shines[i].enabled = true;
                unit.color = color;
                _shines[i].color = Color.Lerp(color, Color.white, 0.35f);
                Transform unitTransform = unit.transform;
                Vector3 pos = UnitCenter(i);
                float baseY = BaseUnitScaleY;
                float height = _unitHeight - UnitGap;
                float delay = (i - filled) * duration / Mathf.Max(1, count) * 0.6f;
                unitTransform.localScale = new Vector3(unitTransform.localScale.x, 0f, 1f);
                Tween.Custom(unitTransform, 0f, 1f, duration, (t, k) =>
                {
                    t.localScale = new Vector3(t.localScale.x, baseY * k, 1f);
                    t.localPosition = pos - new Vector3(0f, height * (1f - k) * 0.5f, 0f);
                }, Ease.OutQuad, startDelay: delay);
            }
        }

        /// <summary>
        /// Turns the glass over with a short hang at 90 degrees (the moment the player should feel), then snaps
        /// back to upright showing <paramref name="flipped"/>.
        /// </summary>
        public void AnimateFlip(IReadOnlyList<int> flipped, float duration, Action onApex, Action onDone)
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
                    Show(flipped);
                    onDone?.Invoke();
                });
        }

        /// <summary>Little shake for an illegal tap.</summary>
        public void Shake()
        {
            Tween.StopAll(onTarget: _body);
            _body.localRotation = Quaternion.identity;
            Tween.PunchLocalRotation(_body, new Vector3(0f, 0f, 8f), 0.3f, frequency: 6);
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

        private float BaseUnitScaleY => (_unitHeight - UnitGap) / _units[0].sprite.bounds.size.y;

        private Vector3 UnitCenter(int index) =>
            new Vector3(0f, -SandHeight * 0.5f + _unitHeight * (index + 0.5f), 0f);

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

            foreach (SpriteRenderer unit in _units)
            {
                if (unit != null)
                {
                    Tween.StopAll(onTarget: unit.transform);
                }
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
