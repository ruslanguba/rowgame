// Contents of one hourglass, drawn on a single quad in glass-local space (1 unit = 1 world unit at scale 1).
// Layers come from GlassView through a MaterialPropertyBlock: _Tops[k] is the top height of layer k
// (cumulative, from the sand floor), _Colors[k] its colour (alpha 0 = empty). The shader reproduces the 2.5D
// camera of the Blender renders (looking down TILT degrees): layer boundaries are the front arcs of tilted
// circles, the top layer shows its top ellipse, and the side shading follows the hourglass profile.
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

            float _Count;
            float _Tops[MAX_LAYERS];
            float4 _Colors[MAX_LAYERS];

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

            // Shading is authored as an sRGB brightness; colours arrive in the project's colour space.
            float3 Shade(float3 color, float brightness)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                return color * brightness;
                #else
                return color * pow(max(brightness, 0.0), 2.2);
                #endif
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float x = input.local.x;
                float y = input.local.y;
                int count = (int)_Count;

                // Top of the stack and the topmost non-empty layer.
                float top = FLOOR_Y;
                int topLayer = -1;
                float lower = FLOOR_Y;
                [unroll] for (int k = 0; k < MAX_LAYERS; k++)
                {
                    if (k < count && _Tops[k] > lower + 1e-4)
                    {
                        top = _Tops[k];
                        topLayer = k;
                    }
                    lower = k < count ? max(lower, _Tops[k]) : lower;
                }

                if (topLayer < 0)
                {
                    return 0;
                }

                float r = Radius(y);
                float2 fw = max(fwidth(input.local), 1e-5);
                float frontTop = top - ArcOffset(top, x);
                float backTop = top + ArcOffset(top, x);
                float frontFloor = FLOOR_Y - ArcOffset(FLOOR_Y, x);

                float alpha = saturate((r - abs(x)) / fw.x);       // glass wall
                alpha *= saturate((backTop - y) / fw.y + 0.5);    // back edge of the top surface
                alpha *= saturate((y - frontFloor) / fw.y + 0.5); // sand floor
                if (alpha <= 0.0)
                {
                    return 0;
                }

                float grainNoise = Hash(floor(input.local * 110.0));
                float grain = (grainNoise - 0.5) * 0.08;
                grain += grainNoise > 0.975 ? 0.09 : (grainNoise < 0.025 ? -0.11 : 0.0);

                float3 color;
                float brightness;
                if (y >= frontTop)
                {
                    // Top surface: flat, lit from above, slightly darker towards the back and the right,
                    // with a soft rim where it meets the glass.
                    float rt = Radius(top);
                    float depth = saturate((y - frontTop) / max(backTop - frontTop, 1e-4));
                    float2 e = float2(x / rt, (y - top) / (rt * TILT_SIN));
                    brightness = 1.0 - 0.07 * depth - 0.10 * saturate(x / rt);
                    brightness *= lerp(1.0, 0.86, smoothstep(0.75, 1.0, length(e)));
                    color = _Colors[topLayer].rgb;
                }
                else
                {
                    // Side of the stack: find the layer between two front arcs.
                    int layer = topLayer;
                    float layerTop = top;
                    float below = FLOOR_Y;
                    bool found = false;
                    [unroll] for (int k = 0; k < MAX_LAYERS; k++)
                    {
                        if (!found && k < count && _Tops[k] > below + 1e-4)
                        {
                            float fl = below - ArcOffset(below, x);
                            float fu = _Tops[k] - ArcOffset(_Tops[k], x);
                            if (y >= fl && y < fu)
                            {
                                layer = k;
                                layerTop = _Tops[k];
                                found = true;
                            }
                        }
                        below = k < count ? max(below, _Tops[k]) : below;
                    }

                    // Cylinder light from the upper left, following the local radius of the hourglass.
                    float nx = clamp(x / r, -1.0, 1.0);
                    float nz = sqrt(1.0 - nx * nx);
                    brightness = 0.58 + 0.42 * max(0.0, -0.45 * nx + 0.89 * nz);

                    // Seams under the arc of the layer above: a soft contact shadow between colours, a hairline
                    // between units of the same colour (so units stay countable).
                    if (layer != topLayer)
                    {
                        float dist = (layerTop - ArcOffset(layerTop, x)) - y;
                        bool sameColor = all(abs(_Colors[min(layer + 1, MAX_LAYERS - 1)].rgb - _Colors[layer].rgb) < 0.001);
                        float width = sameColor ? 0.012 : 0.05;
                        float strength = sameColor ? 0.12 : 0.22;
                        brightness *= 1.0 - strength * (1.0 - saturate(dist / width));
                    }

                    color = _Colors[layer].rgb;
                }

                return half4(Shade(color, saturate(brightness + grain)), alpha);
            }
            ENDHLSL
        }
    }
}
