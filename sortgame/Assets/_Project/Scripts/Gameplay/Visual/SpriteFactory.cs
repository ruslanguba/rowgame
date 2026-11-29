using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hourglass.Gameplay.Visual
{
    /// <summary>Icons drawn procedurally for the HUD and popups.</summary>
    public enum IconKind
    {
        Undo = 0,
        Plus = 1,
        Bulb = 2,
        Flip = 3,
        Heart = 4,
        Coin = 5,
        Star = 6,
        Lock = 7,
        Gear = 8,
        Play = 9,
        Close = 10,
        Retry = 11,
        Cart = 12,
        Drop = 13,
        Hand = 14,
        Check = 15
    }

    /// <summary>
    /// Generates every sprite the game uses from signed-distance shapes at startup. No texture files ship, which
    /// keeps the WebGL download small and the art editable as code. Sprites are cached by key.
    /// </summary>
    public sealed class SpriteFactory
    {
        public const float PixelsPerUnit = 100f;
        private const int IconSize = 96;

        private readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        /// <summary>Half-width of the hourglass body at normalised height t (0 bottom, 1 top), in 0..0.5.</summary>
        public static float HourglassHalfWidth(float t)
        {
            float d = Mathf.Abs(t - 0.5f) * 2f; // 0 at the neck, 1 at the ends
            return 0.5f * (0.58f + 0.42f * Mathf.Pow(d, 1.6f));
        }

        public Sprite White => Get("white", () => Build(4, 4, (x, y) => 1f, 0.5f, 0.5f));

        /// <summary>Dark edges for the background: transparent in the middle, opaque towards the corners.</summary>
        public Sprite Vignette => Get("vignette", () => Build(128, 128, (x, y) =>
        {
            float dx = (x - 64f) / 64f;
            float dy = (y - 64f) / 64f;
            float r = Mathf.Sqrt(dx * dx * 0.8f + dy * dy) / 1.25f;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, r));
        }, 0.5f, 0.5f));

        /// <summary>
        /// 9-sliced bevel for buttons: a light rim along the top edge and a soft shade along the bottom, colour
        /// baked in (tint it white). Laid over a <see cref="RoundedRect"/> of the same radius.
        /// </summary>
        public Sprite Bevel(int radius = 34)
        {
            int size = radius * 2 + 4;
            return Get("bevel" + radius, () =>
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float px = x + 0.5f;
                        float py = y + 0.5f;
                        float dx = Mathf.Max(Mathf.Abs(px - size * 0.5f) - (size * 0.5f - radius), 0f);
                        float dy = Mathf.Max(Mathf.Abs(py - size * 0.5f) - (size * 0.5f - radius), 0f);
                        float inside = Coverage(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                        float v = py / size;                                     // 0 bottom, 1 top
                        float light = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.98f, v)) * 0.30f;
                        float shade = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.02f, v)) * 0.22f;
                        byte rgb = (byte)(light >= shade ? 255 : 0);
                        pixels[y * size + x] = new Color32(rgb, rgb, rgb, (byte)(Mathf.Max(light, shade) * inside * 255f));
                    }
                }

                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0,
                    SpriteMeshType.FullRect, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
            });
        }

        /// <summary>Rounded rectangle for UI panels and buttons, 9-sliced.</summary>
        public Sprite RoundedRect(int radius = 28)
        {
            int size = radius * 2 + 4;
            return Get("rr" + radius, () =>
            {
                Sprite sprite = Build(size, size, (x, y) =>
                {
                    float dx = Mathf.Max(Mathf.Abs(x - size * 0.5f) - (size * 0.5f - radius), 0f);
                    float dy = Mathf.Max(Mathf.Abs(y - size * 0.5f) - (size * 0.5f - radius), 0f);
                    return Coverage(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                }, 0.5f, 0.5f, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
                return sprite;
            });
        }

        public Sprite Circle(int size = 64) => Get("circle" + size, () =>
            Build(size, size, (x, y) => Coverage(Vector2.Distance(new Vector2(x, y), new Vector2(size, size) * 0.5f) - size * 0.5f + 1f), 0.5f, 0.5f));

        /// <summary>Soft round blob for shadows and glows.</summary>
        public Sprite SoftCircle(int size = 64) => Get("soft" + size, () =>
            Build(size, size, (x, y) =>
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(size, size) * 0.5f) / (size * 0.5f);
                return Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
            }, 0.5f, 0.5f));

        /// <summary>
        /// Tileable sand grain, white with darker and lighter specks (tint it with the sand colour). Repeats, so an
        /// Image can tile it at a fixed grain size whatever the layer's size.
        /// </summary>
        public Sprite SandGrain => Get("sandgrain", () =>
        {
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[Size * Size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(GrainShade(i % Size, i / Size, 17) * 255f);
                pixels[i] = new Color32(v, v, v, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        });

        /// <summary>
        /// The top of a sand layer: an oval mound with a gently wavy edge, grain inside and a light rim along its
        /// upper arc, where the light from the upper left catches the sand. Tint it with the sand colour.
        /// </summary>
        public Sprite SandMound => Get("sandmound", () =>
        {
            const int Width = 256;
            const int Height = 64;
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float u = (x + 0.5f) / Width * 2f - 1f;                 // -1..1 across
                    float v = (y + 0.5f) / Height * 2f - 1f;                // -1..1 up
                    float wave = 1f + 0.06f * Mathf.Sin(u * 9.4f) + 0.03f * Mathf.Sin(u * 23f + 1.3f);
                    float r = Mathf.Sqrt(u * u + v * v) / wave;           // 1 on the (wavy) edge
                    float inside = Mathf.Clamp01((1f - r) * Height * 0.5f + 0.5f);
                    float rim = v > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.80f, 0.97f, r)) * Mathf.Clamp01(v * 2.5f) : 0f;
                    float light = Mathf.Lerp(GrainShade(x, y, 29), 1f, rim * 0.85f) + rim * 0.12f;
                    byte c = (byte)(Mathf.Clamp01(light) * 255f);
                    pixels[y * Width + x] = new Color32(c, c, c, (byte)(inside * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(0.5f, 0.5f), PixelsPerUnit);
        });

        /// <summary>Grain brightness 0.78..1 for a pixel: a stable hash, mostly mid tones, a few dark and light specks.</summary>
        private static float GrainShade(int x, int y, int seed)
        {
            uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
            h ^= h >> 13;
            h *= 0x5bd1e995;
            h ^= h >> 15;
            float n = (h & 0xFFFF) / 65535f;
            if (n < 0.06f) return 0.78f;      // dark speck
            if (n > 0.95f) return 1f;         // bright speck
            return 0.86f + n * 0.1f;
        }

        /// <summary>Vertical gradient for the background (top colour to bottom colour).</summary>
        public Sprite Gradient(Color top, Color bottom) => Get($"grad{top}{bottom}", () =>
        {
            const int Height = 256;
            var texture = new Texture2D(2, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < Height; y++)
            {
                Color c = Color.Lerp(bottom, top, y / (Height - 1f));
                texture.SetPixel(0, y, c);
                texture.SetPixel(1, y, c);
            }

            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 2, Height), new Vector2(0.5f, 0.5f), Height / 10f);
        });

        /// <summary>The hourglass body outline (glass), pivot at the centre.</summary>
        public Sprite HourglassGlass(int width, int height) => Get($"hg{width}x{height}", () =>
            Build(width, height, (x, y) =>
            {
                float t = y / (float)height;
                float half = HourglassHalfWidth(t) * width;
                float dx = Mathf.Abs(x - width * 0.5f);
                float edge = dx - half;
                float shell = Coverage(edge) - Coverage(edge + 7f) * 0.93f; // bright rim, faint interior keeps sand colours vivid
                float shine = x > width * 0.5f - half + 10f && x < width * 0.5f - half + 18f && t > 0.08f && t < 0.92f ? 0.25f : 0f;
                return Mathf.Clamp01(shell + shine * Coverage(edge + 7f));
            }, 0.5f, 0.5f));

        public Sprite Icon(IconKind kind) => Get("icon" + kind, () => Build(IconSize, IconSize, IconShape(kind), 0.5f, 0.5f));

        private Sprite Get(string key, Func<Sprite> create)
        {
            if (!_cache.TryGetValue(key, out Sprite sprite))
            {
                sprite = create();
                sprite.name = key;
                _cache[key] = sprite;
            }

            return sprite;
        }

        private static Sprite Build(int width, int height, Func<float, float, float> alpha, float pivotX, float pivotY, Vector4 border = default)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte a = (byte)(Mathf.Clamp01(alpha(x + 0.5f, y + 0.5f)) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, a);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(pivotX, pivotY), PixelsPerUnit,
                0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Antialiased coverage from a signed distance (negative inside).</summary>
        private static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

        private static float Segment(Vector2 p, Vector2 a, Vector2 b, float width)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return Coverage((pa - ba * h).magnitude - width);
        }

        private static float Ring(Vector2 p, Vector2 c, float radius, float width) =>
            Coverage(Mathf.Abs(Vector2.Distance(p, c) - radius) - width);

        private static float Disc(Vector2 p, Vector2 c, float radius) => Coverage(Vector2.Distance(p, c) - radius);

        private static float Box(Vector2 p, Vector2 c, Vector2 half, float round = 0f)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + Vector2.one * round;
            float outside = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude;
            return Coverage(outside + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - round);
        }

        private static float Max(params float[] values)
        {
            float m = 0f;
            foreach (float v in values)
            {
                m = Mathf.Max(m, v);
            }

            return m;
        }

        private static Func<float, float, float> IconShape(IconKind kind)
        {
            const float S = IconSize;
            Vector2 c = new Vector2(S * 0.5f, S * 0.5f);
            switch (kind)
            {
                case IconKind.Undo:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float angle = Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg;
                        float arc = angle > -150f && angle < 160f ? Ring(p, c + new Vector2(4, -4), 26f, 6f) : 0f;
                        float head = Max(Segment(p, new Vector2(22, 54), new Vector2(18, 78), 6f), Segment(p, new Vector2(22, 54), new Vector2(46, 56), 6f));
                        return Max(arc, head);
                    };
                case IconKind.Plus:
                    return (x, y) => Max(Box(new Vector2(x, y), c, new Vector2(30, 8), 4), Box(new Vector2(x, y), c, new Vector2(8, 30), 4));
                case IconKind.Bulb:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        return Max(Disc(p, c + new Vector2(0, 10), 24f), Box(p, c + new Vector2(0, -22), new Vector2(11, 10), 3),
                            Box(p, c + new Vector2(0, -36), new Vector2(8, 3), 2)) - Disc(p, c + new Vector2(-8, 18), 6f) * 0.5f;
                    };
                case IconKind.Flip:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float upper = Mathf.Atan2(p.y - c.y, p.x - c.x) > 0.3f ? Ring(p, c, 28f, 6f) : 0f;
                        float lower = Mathf.Atan2(p.y - c.y, p.x - c.x) < -0.3f && Mathf.Atan2(p.y - c.y, p.x - c.x) > -2.8f ? Ring(p, c, 28f, 6f) : 0f;
                        float head1 = Max(Segment(p, new Vector2(76, 50), new Vector2(64, 40), 6f), Segment(p, new Vector2(76, 50), new Vector2(86, 38), 6f));
                        float head2 = Max(Segment(p, new Vector2(20, 46), new Vector2(10, 58), 6f), Segment(p, new Vector2(20, 46), new Vector2(32, 56), 6f));
                        return Max(upper, lower, head1, head2);
                    };
                case IconKind.Heart:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float lobes = Max(Disc(p, c + new Vector2(-14, 10), 18f), Disc(p, c + new Vector2(14, 10), 18f));
                        float tip = (p.y < c.y + 12f && Mathf.Abs(p.x - c.x) < (p.y - (c.y - 32f)) * 0.95f) ? 1f : 0f;
                        return Max(lobes, tip);
                    };
                case IconKind.Coin:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        return Mathf.Clamp01(Disc(p, c, 36f) - Ring(p, c, 26f, 2.5f) * 0.45f - Box(p, c, new Vector2(4, 14), 2) * 0.45f);
                    };
                case IconKind.Star:
                    return (x, y) =>
                    {
                        // Five-pointed star: exact distance along the ray to the edge between an outer tip (R)
                        // and the neighbouring inner vertex (r).
                        const float Outer = 42f;
                        const float Inner = 18f;
                        const float Half = Mathf.PI / 5f;
                        Vector2 d = new Vector2(x, y) - c;
                        float a = Mathf.Repeat(Mathf.Atan2(d.y, d.x) - Mathf.PI / 2f + Half, 2f * Half) - Half;
                        float t = Mathf.Abs(a);
                        float edge = Outer * Inner * Mathf.Sin(Half) / (Outer * Mathf.Sin(t) + Inner * Mathf.Sin(Half - t));
                        return Coverage(d.magnitude - edge);
                    };
                case IconKind.Lock:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float shackle = p.y > c.y ? Ring(p, c + new Vector2(0, 6), 18f, 5f) : 0f;
                        return Max(Box(p, c + new Vector2(0, -12), new Vector2(26, 20), 5), shackle);
                    };
                case IconKind.Gear:
                    return (x, y) =>
                    {
                        Vector2 d = new Vector2(x, y) - c;
                        float a = Mathf.Atan2(d.y, d.x);
                        float teeth = Mathf.Cos(a * 8f) > 0.3f ? 38f : 30f;
                        return Mathf.Clamp01(Coverage(d.magnitude - teeth) - Disc(new Vector2(x, y), c, 12f));
                    };
                case IconKind.Play:
                    return (x, y) => (x > 30f && x < 74f && Mathf.Abs(y - c.y) < (74f - x) * 0.62f) ? 1f : 0f;
                case IconKind.Check:
                    return (x, y) => Max(Segment(new Vector2(x, y), new Vector2(20, 50), new Vector2(40, 30), 8f),
                        Segment(new Vector2(x, y), new Vector2(40, 30), new Vector2(76, 70), 8f));
                case IconKind.Close:
                    return (x, y) => Max(Segment(new Vector2(x, y), new Vector2(24, 24), new Vector2(72, 72), 7f),
                        Segment(new Vector2(x, y), new Vector2(24, 72), new Vector2(72, 24), 7f));
                case IconKind.Retry:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float angle = Mathf.Atan2(p.y - c.y, p.x - c.x) * Mathf.Rad2Deg;
                        float arc = angle < 60f || angle > 110f ? Ring(p, c, 28f, 6f) : 0f;
                        float head = Max(Segment(p, new Vector2(62, 76), new Vector2(50, 90), 6f), Segment(p, new Vector2(62, 76), new Vector2(46, 66), 6f));
                        return Max(arc, head);
                    };
                case IconKind.Cart:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        return Max(Box(p, c + new Vector2(4, 6), new Vector2(28, 16), 4), Segment(p, new Vector2(14, 70), new Vector2(26, 66), 5f),
                            Disc(p, c + new Vector2(-14, -22), 7f), Disc(p, c + new Vector2(20, -22), 7f));
                    };
                case IconKind.Drop:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        float top = (p.y > c.y - 4f && Mathf.Abs(p.x - c.x) < (c.y + 34f - p.y) * 0.55f) ? 1f : 0f;
                        return Max(Disc(p, c + new Vector2(0, -12), 22f), top);
                    };
                case IconKind.Hand:
                    return (x, y) =>
                    {
                        var p = new Vector2(x, y);
                        return Max(Box(p, c + new Vector2(0, -14), new Vector2(22, 22), 10), Box(p, c + new Vector2(-6, 18), new Vector2(7, 26), 6));
                    };
                default:
                    return (x, y) => 0f;
            }
        }
    }
}
