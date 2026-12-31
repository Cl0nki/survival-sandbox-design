Shader "Woodland/MuzzleHeat"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 1
        _Age ("Age", Float) = 0
        _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float _Age;
                float _Seed;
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
                float4 screen : TEXCOORD1;
            };

            float Hash(float2 p)
            {
                return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f*f*(3.0-2.0*f);
                return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+float2(1,1)),f.x),f.y);
            }

            Vary Vert(Attr v)
            {
                Vary o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                o.screen = ComputeScreenPos(o.position);
                return o;
            }

            half4 Frag(Vary i) : SV_Target
            {
                float age = saturate(_Age);
                float fade = pow(saturate(1.0-age),1.35)*_Intensity;
                float2 p = i.uv*2.0-1.0;
                float r = length(p);
                float mask = saturate(1.0-r);
                mask = pow(mask,1.35)*fade;
                float2 screen = i.screen.xy/max(i.screen.w,1e-5);
                float n1 = Noise(p*7.0+_Seed+age*3.0);
                float n2 = Noise(p*9.5-_Seed*1.3+age*2.2+4.7);
                float2 warp = (float2(n1,n2)-0.5)*0.034*mask;
                float3 scene = SampleSceneColor(screen+warp);
                return half4(scene,mask);
            }
            ENDHLSL
        }
    }
}
