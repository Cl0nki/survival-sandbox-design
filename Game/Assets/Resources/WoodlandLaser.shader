Shader "Woodland/Laser"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 0.10, 0.08, 1)
        _Glow ("Glow", Float) = 0.42
        _Core ("Core", Float) = 1.55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Glow;
                float _Core;
            CBUFFER_END

            struct Attr
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Vary
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Vary Vert(Attr input)
            {
                Vary output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 Frag(Vary input) : SV_Target
            {
                float across = abs(input.uv.y*2.0-1.0);
                float glow = exp(-across*across*7.2)*_Glow;
                float core = exp(-across*across*62.0)*_Core;
                float3 rgb = _Color.rgb*glow + float3(1.0,0.82,0.78)*core;
                return half4(rgb,1);
            }
            ENDHLSL
        }
    }
}
