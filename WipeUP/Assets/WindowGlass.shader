Shader "Wipe Up/Window Glass"
{
    Properties
    {
        [MainTexture] _BaseMap ("Window texture and polish mask", 2D) = "white" {}
        _SparkleEnabled ("Completion sparkle", Float) = 0
        _SparkleOffset ("Sparkle phase offset", Float) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            // Both faces sample the same pane texture and polish mask.
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float _SparkleEnabled;
                float _SparkleOffset;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half Sparkle(float2 uv, float2 center, float phase)
            {
                float age = frac(phase);
                half pulse = smoothstep(0.0, 0.05, age) * (1.0 - smoothstep(0.07, 0.24, age));
                float2 distanceFromCenter = abs(uv - center) * float2(1.35 / 1.02, 1.0);
                distanceFromCenter /= lerp(0.024, 0.061, pulse);

                // Taper each arm toward its tip and feather a small halo around the center.
                float arm = max(distanceFromCenter.x, distanceFromCenter.y)
                    + 5.0 * min(distanceFromCenter.x, distanceFromCenter.y);
                float feather = max(0.12, fwidth(arm));
                half star = 1.0 - smoothstep(0.88 - feather, 0.88 + feather, arm);
                half halo = 1.0 - smoothstep(0.07, 0.41, length(distanceFromCenter));
                return saturate(star + halo * 0.3) * pulse;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half4 surface = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                // The texture alpha is the buffed-area mask. Leave a slight tint on polished glass.
                half alpha = lerp(1.0h, 0.08h, surface.a);
                if (_SparkleEnabled > 0.5)
                {
                    float phase = _Time.y * 0.39 + _SparkleOffset;
                    half glint = Sparkle(input.uv, float2(0.18, 0.79), phase);
                    glint = max(glint, Sparkle(input.uv, float2(0.78, 0.69), phase + 0.33));
                    glint = max(glint, Sparkle(input.uv, float2(0.65, 0.24), phase + 0.66));

                    surface.rgb = lerp(surface.rgb, half3(1.0, 0.98, 0.87), glint);
                    alpha = max(alpha, glint);
                }

                return half4(surface.rgb, alpha);
            }
            ENDHLSL
        }
    }
}
