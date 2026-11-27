// Contents of one hourglass, drawn on a single quad in glass-local space (1 unit = 1 world unit at scale 1).
// GlassView feeds it through a MaterialPropertyBlock every frame:
//   _Tops[k]    top height of lower-stack layer k (cumulative from the sand floor)
//   _UpTops[k]  top height of upper-stack layer k (cumulative from _UpBase); the upper stack only exists while
//               sand flows through the neck after a flip
//   _Colors[k]  colour of unit k (shared by both stacks); alpha 1 = sand, 0.5 = liquid (spec 08), 0 = empty
//   _Heap       0..1, raises the lower stack's surface into a cone while sand lands on it
//   _StreamOn/_StreamTop/_StreamBottom/_StreamHalf/_StreamColor  a falling stream inside the glass: through
//               the neck after a flip, or from the mouth down to the sand while the glass is poured into
//   _Slump      slope of the lower stack's free surface in a tilted glass (local dy/dx; the sand slides
//               towards the lower wall, never steeper than the angle of repose)
//   _Spill/_SpillSide/_SpillFrom/_SpillColor  the tongue of sand running along the lower wall to the lip
//               while the glass pours
// The shader reproduces the 2.5D camera of the Blender renders (looking down TILT degrees): layer boundaries are
// the front arcs of tilted circles, a stack's top shows as an ellipse, side light follows the hourglass profile.
Shader "Hourglass/SandContent"
{
    Properties
    {
        [HideInInspector] _Count ("Layer count", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_LAYERS 8
            // Must match GlassView (Height 3.4, Width 1.5, SandHeight 3.0) and tools/blender/render_hourglass.py.
            #define GLASS_HEIGHT 3.4
            #define GLASS_HALF 0.75
            #define INSET 0.055
            #define FLOOR_Y -1.5
            #define TILT_SIN 0.1392
            #define HEAP_HEIGHT 0.22
            #define MOUTH_Y 1.68

            float _Count;
            float _Tops[MAX_LAYERS];
            float _UpTops[MAX_LAYERS];
            float _UpBase;
            float4 _Colors[MAX_LAYERS];
            float _Heap;
            float _StreamOn;
            float _StreamTop;
            float _StreamBottom;
            float _StreamHalf;
            float4 _StreamColor;
            float _Slump;
            float _Spill;
            float _SpillSide;
            float _SpillFrom;
            float4 _SpillColor;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 local : TEXCOORD0; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.local = input.positionOS.xy;
                return output;
            }

            // Inner radius of the glass at height y (same curve as SpriteFactory.HourglassHalfWidth).
            float Radius(float y)
            {
                float t = saturate((y + GLASS_HEIGHT * 0.5) / GLASS_HEIGHT);
                float d = abs(t - 0.5) * 2.0;
                return GLASS_HALF * (0.58 + 0.42 * pow(d, 1.6)) - INSET;
            }

            // Screen-space offset of the circle at height h, at horizontal position x: front arc = h - e, back = h + e.
            float ArcOffset(float h, float x)
            {
                float r = Radius(h);
                float q = saturate(1.0 - (x * x) / (r * r));
                return r * TILT_SIN * sqrt(q);
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float x)
            {
                float i = floor(x);
                float f = frac(x);
                float a = Hash(float2(i, 3.1));
                float b = Hash(float2(i + 1.0, 3.1));
                return lerp(a, b, f * f * (3.0 - 2.0 * f));
            }

            // Shading is authored as an sRGB brightness; colours arrive in the project's colour space.
            float3 Shade(float3 color, float brightness)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                return color * brightness;
                #else
                return color * pow(max(brightness, 0.0), 2.2);
                #endif
            }

            float LayerTop(bool upper, int k) { return upper ? _UpTops[k] : _Tops[k]; }

            // Shades one stack (lower: from the floor; upper: from _UpBase). Returns coverage in alpha; 0 = miss.
            float Stack(float x, float y, float fwy, bool upper, int count, float heap, float slump, out float3 color,
                out float brightness, out float liquid)
            {
                color = 0;
                brightness = 0;
                liquid = 0;
                float base = upper ? _UpBase : FLOOR_Y;

                // Colours are read inside the unrolled loops, where the index is a constant: WebGL builds read
                // only element 0 when a uniform array is indexed by a loop-computed variable.
                float top = base;
                int topLayer = -1;
                float3 topColor = 0;
                float topLiquid = 0;
                float lower = base;
                [unroll] for (int k = 0; k < MAX_LAYERS; k++)
                {
                    float t = LayerTop(upper, k);
                    if (k < count && t > lower + 1e-4)
                    {
                        top = t;
                        topLayer = k;
                        topColor = _Colors[k].rgb;
                        topLiquid = _Colors[k].a < 0.75 ? 1.0 : 0.0;
                    }
                    lower = k < count ? max(lower, t) : lower;
                }

                if (topLayer < 0)
                {
                    return 0;
                }

                float rt = Radius(top);
                float cone = heap * HEAP_HEIGHT * saturate(1.0 - abs(x) / rt);
                float surface = top - slump * x; // free surface, slanted while the glass is tilted
                float frontTop = surface - ArcOffset(top, x);
                float backTop = surface + ArcOffset(top, x) + cone;
                float frontBase = base - ArcOffset(base, x);
                float alpha = saturate((backTop - y) / fwy + 0.5) * saturate((y - frontBase) / fwy + 0.5);
                if (alpha <= 0.0)
                {
                    return 0;
                }

                if (y >= frontTop)
                {
                    // Top surface: flat (or a cone while sand lands), lit from the upper left, a soft rim at the glass.
                    float depth = saturate((y - frontTop) / max(backTop - frontTop, 1e-4));
                    float2 e = float2(x / rt, (y - surface) / (rt * TILT_SIN));
                    brightness = 1.0 - 0.07 * depth - 0.10 * saturate(x / rt) - 0.16 * heap * clamp(x / rt, -1.0, 1.0);
                    brightness *= lerp(1.0, 0.86, smoothstep(0.75, 1.0, length(e)) * (1.0 - heap));
                    if (topLiquid > 0.5)
                    {
                        // A liquid's surface: brighter, with a light meniscus rim and a soft sky reflection.
                        brightness = 1.02 - 0.05 * depth + 0.14 * smoothstep(0.8, 1.0, length(e)) + 0.06 * saturate(1.0 - abs(x / rt + 0.35) * 3.0);
                    }

                    color = topColor;
                    liquid = topLiquid;
                    return alpha;
                }

                // Side of the stack: the layer between two front arcs.
                int layer = topLayer;
                float layerTop = top;
                float3 layerColor = topColor;
                float3 nextColor = topColor;
                float layerLiquid = topLiquid;
                float below = base;
                bool found = false;
                [unroll] for (int j = 0; j < MAX_LAYERS; j++)
                {
                    float tj = LayerTop(upper, j);
                    if (!found && j < count && tj > below + 1e-4)
                    {
                        if (y >= below - ArcOffset(below, x) && y < tj - ArcOffset(tj, x))
                        {
                            layer = j;
                            layerTop = tj;
                            layerColor = _Colors[j].rgb;
                            layerLiquid = _Colors[j].a < 0.75 ? 1.0 : 0.0;
                            nextColor = _Colors[min(j + 1, MAX_LAYERS - 1)].rgb;
                            found = true;
                        }
                    }
                    below = j < count ? max(below, tj) : below;
                }

                float r = Radius(y);
                float nx = clamp(x / r, -1.0, 1.0);
                float nz = sqrt(1.0 - nx * nx);
                brightness = 0.58 + 0.42 * max(0.0, -0.45 * nx + 0.89 * nz);

                // Seams under the arc of the layer above: a soft contact shadow between colours, a hairline
                // between units of the same colour (so units stay countable).
                if (layer != topLayer)
                {
                    float dist = (layerTop - ArcOffset(layerTop, x)) - y;
                    bool sameColor = all(abs(nextColor - layerColor) < 0.001);
                    float width = sameColor ? 0.012 : 0.05;
                    float strength = sameColor ? 0.12 : 0.22;
                    brightness *= 1.0 - strength * (1.0 - saturate(dist / width));
                }

                if (layerLiquid > 0.5)
                {
                    // Glossy body: softer shading and a vertical highlight where the glass curves towards the key light.
                    brightness = 0.74 + 0.26 * max(0.0, -0.45 * nx + 0.89 * nz) + 0.22 * exp(-(nx + 0.55) * (nx + 0.55) / 0.012);
                }

                color = layerColor;
                liquid = layerLiquid;
                return alpha;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.local.x;
                float y = input.local.y;
                int count = (int)_Count;
                float2 fw = max(fwidth(input.local), 1e-5);

                float wall = saturate((Radius(y) - abs(x)) / fw.x);
                if (wall <= 0.0)
                {
                    return 0;
                }

                float3 color;
                float brightness;
                float liquid;
                float alpha = Stack(x, y, fw.y, true, count, 0.0, 0.0, color, brightness, liquid);
                if (alpha <= 0.0)
                {
                    alpha = Stack(x, y, fw.y, false, count, _Heap, _Slump, color, brightness, liquid);
                }

                // While pouring, a tongue of sand runs from the slumped surface along the lower wall to the lip,
                // where the stream outside the glass takes over.
                if (alpha <= 0.0 && _Spill > 0.5 && y < MOUTH_Y && y > _SpillFrom - _Slump * x - 0.03)
                {
                    float toWall = Radius(y) - x * _SpillSide; // distance from the lower wall
                    float width = 0.11 + 0.025 * sin(y * 23.0 - _Time.y * 40.0);
                    float tongue = saturate((width - toWall) / fw.x);
                    if (tongue > 0.0)
                    {
                        alpha = tongue;
                        color = _SpillColor.rgb;
                        liquid = _SpillColor.a < 0.75 ? 1.0 : 0.0;
                        brightness = 0.80 + 0.14 * frac(y * 7.0 - _Time.y * 9.0) - 0.12 * saturate(toWall / width);
                    }
                }

                // The stream through the neck: a thin wavering column from the upper stack down to the lower one.
                bool falling = false;
                if (alpha <= 0.0 && _StreamOn > 0.5 && y < _StreamTop && y > _StreamBottom)
                {
                    // Same look as the sheet outside (SandStream.shader): frayed edges that run down with the sand.
                    float scroll = y + fmod(_Time.y, 64.0) * 6.0;
                    float fray = ValueNoise(scroll * 9.0) * 0.35 + ValueNoise(scroll * 23.0 + 7.0) * 0.15;
                    float wobble = 0.012 * (ValueNoise(scroll * 3.0 + 11.0) - 0.5);
                    float halfWidth = _StreamHalf * (1.0 - 0.6 * fray);
                    float column = saturate((halfWidth - abs(x - wobble)) / fw.x);
                    if (column > 0.0)
                    {
                        alpha = column;
                        color = _StreamColor.rgb;
                        liquid = _StreamColor.a < 0.75 ? 1.0 : 0.0;
                        float across = (x - wobble) / halfWidth;
                        brightness = 0.70 + 0.30 * sqrt(saturate(1.0 - across * across)) - 0.10 * across;
                        falling = true;
                    }
                }

                if (alpha <= 0.0)
                {
                    return 0;
                }

                // Grains in a falling stream run downwards; everything else stays put.
                float2 grainPos = falling ? float2(x, y + fmod(_Time.y, 64.0) * 6.0) : input.local;
                float grainNoise = Hash(floor(grainPos * 110.0));
                float grain = (grainNoise - 0.5) * 0.08;
                grain += grainNoise > 0.975 ? 0.09 : (grainNoise < 0.025 ? -0.11 : 0.0);
                // Liquids have no grain and let a little of the glass's depth through.
                grain *= 1.0 - liquid;
                alpha *= lerp(1.0, 0.9, liquid);
                return half4(Shade(color, saturate(brightness + grain)), alpha * wall);
            }
            ENDHLSL
        }
    }
}
