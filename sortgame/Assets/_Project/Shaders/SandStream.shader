// The falling sheet of sand between two glasses, drawn on a LineRenderer (texture mode Stretch: u runs 0..1
// from the lip to the head, v 0..1 across). BoardView passes the drawn length in world units as _Length.
// Grains scroll down the sheet, its edges fray, and it is shaded round like the sand inside the glass.
Shader "Hourglass/SandStream"
{
    Properties
    {
        [HideInInspector] _Length ("Length", Float) = 1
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

            #define FALL_SPEED 6.0   // world units per second the grains scroll down the sheet
            #define GRAIN_SCALE 70.0

            float _Length;
            float _Liquid; // 1 = a liquid: smooth, glossy, no loose grains

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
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

            half4 Frag(Varyings input) : SV_Target
            {
                float along = input.uv.x * _Length;                 // world units from the lip
                float across = input.uv.y * 2.0 - 1.0;              // -1..1 across the sheet
                float scroll = along - fmod(_Time.y, 64.0) * FALL_SPEED; // small numbers keep the hash precise

                // Frayed edges: the sheet's half-width wavers along its length and over time.
                float fray = ValueNoise(scroll * 9.0) * 0.35 + ValueNoise(scroll * 23.0 + 7.0) * 0.15;
                float edge = 1.0 - fray;
                float aa = max(fwidth(across), 1e-4);
                float alpha = saturate((edge - abs(across)) / aa);

                // Loose grains just outside the edge.
                fray *= 1.0 - 0.75 * _Liquid;
                edge = 1.0 - fray;
                alpha = saturate((edge - abs(across)) / aa);
                float grain = Hash(floor(float2(across * 8.0, scroll * GRAIN_SCALE)));
                if (_Liquid < 0.5 && abs(across) > edge && abs(across) < 1.0 && grain > 0.86)
                {
                    alpha = 1.0;
                }

                // Round shading lit from the upper left, moving grain, rare light and dark speckles.
                float brightness = 0.70 + 0.30 * sqrt(saturate(1.0 - across * across)) - 0.10 * across;
                float speck = Hash(floor(float2(across * 14.0, scroll * GRAIN_SCALE * 1.3)));
                brightness += ((speck - 0.5) * 0.12 + (speck > 0.97 ? 0.12 : 0.0) - (speck < 0.03 ? 0.14 : 0.0)) * (1.0 - _Liquid);
                brightness += _Liquid * 0.25 * exp(-(across + 0.45) * (across + 0.45) / 0.02); // a glossy streak

                // A soft head and tail so the sheet does not end in a hard cut.
                alpha *= saturate(input.uv.x * _Length / 0.04) * saturate((1.0 - input.uv.x) * _Length / 0.05);
                alpha *= input.color.a;

                #if defined(UNITY_COLORSPACE_GAMMA)
                float3 rgb = input.color.rgb * brightness;
                #else
                float3 rgb = input.color.rgb * pow(max(brightness, 0.0), 2.2);
                #endif
                return half4(rgb, alpha);
            }
            ENDHLSL
        }
    }
}
