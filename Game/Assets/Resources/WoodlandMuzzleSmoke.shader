Shader "Woodland/MuzzleSmoke"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 1
        _Age ("Age", Float) = 0
        _Seed ("Seed", Float) = 0
        _Tint ("Tint", Color) = (0.28,0.27,0.25,0.88)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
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

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
                float _Age;
                float _Seed;
                float4 _Tint;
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

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                [unroll] for (int i=0; i<4; i++)
                {
                    v += a*Noise(p);
                    p = p*2.11+float2(7.1,3.9);
                    a *= 0.5;
                }
                return v;
            }

            Vary Vert(Attr v)
            {
                Vary o;
                o.position = TransformObjectToHClip(v.position.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Vary i) : SV_Target
            {
                float age = saturate(_Age);
                float2 p = i.uv*2.0-1.0;
                float n = Fbm(p*2.4+_Seed+age*0.6);
                float r = length(p)+(n-0.5)*0.28;
                float body = saturate(1.0-r);
                body = pow(body,1.55);
                float appear = saturate(age/0.08);
                float fade = appear*pow(saturate(1.0-age),1.15);
                float alpha = body*fade*_Tint.a*_Intensity;
                float3 col = _Tint.rgb*(0.78+0.18*n);
                // Residual warmth just after the flash, then cool gray smoke.
                col = lerp(float3(0.46,0.34,0.22),col,saturate(age*2.8));
                return half4(col,alpha);
            }
            ENDHLSL
        }
    }
}
