Shader "Wipe Up/Spray Particles"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }

        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 offset = input.uv * 2.0 - 1.0;
                half softEdge = 1.0 - smoothstep(0.11, 1.0, dot(offset, offset));
                half highlight = 1.0 - smoothstep(0.02, 0.46, length(offset + float2(0.21, -0.22)));
                half3 tint = lerp(input.color.rgb, half3(1.0, 1.0, 1.0), highlight * 0.25);
                return half4(tint, input.color.a * softEdge);
            }
            ENDHLSL
        }
    }
}
