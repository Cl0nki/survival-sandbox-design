Shader "Woodland/Muzzle"
{
    Properties
    {
        _Intensity ("Intensity", Float) = 1
        _Age ("Age", Float) = 0
        _Seed ("Seed", Float) = 0
        _Mode ("Mode", Float) = 0
        _Heat ("Heat", Float) = 1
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
                float _Intensity;
                float _Age;
                float _Seed;
                float _Mode;
                float _Heat;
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
                float a = Hash(i);
                float b = Hash(i+float2(1,0));
                float c = Hash(i+float2(0,1));
                float d = Hash(i+float2(1,1));
                return lerp(lerp(a,b,f.x),lerp(c,d,f.x),f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                [unroll] for (int i=0; i<4; i++)
                {
                    v += a*Noise(p);
                    p = p*2.07+float2(11.3,5.7);
                    a *= 0.5;
                }
                return v;
            }

            float3 FireRamp(float heat, float edge)
            {
                float3 white = float3(1.00,0.97,0.90);
                float3 gold = float3(1.00,0.84,0.32);
                float3 orange = float3(1.00,0.42,0.07);
                float3 red = float3(0.62,0.10,0.02);
                float3 col = lerp(white,gold,saturate(heat*0.55+edge*0.25));
                col = lerp(col,orange,saturate(heat*0.95+edge*0.55-0.18));
                col = lerp(col,red,saturate(edge*1.15+heat*0.35-0.62));
                return col;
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
                float fade = pow(saturate(1.0-age),1.65);
                float seed = _Seed;
                float2 uv = i.uv;
                float3 col = 0;
                float glow = 0;

                if (_Mode < 0.5)
                {
                    // Long forward tongue: white-hot spine, orange sheath, torn tip.
                    float2 nUv = float2(uv.x*5.4+seed, (uv.y-0.5)*3.8+seed*1.7+age*0.35);
                    float n = Fbm(nUv);
                    float n2 = Fbm(nUv*2.2+4.2);
                    float tear = Fbm(float2(uv.x*10.2+seed*1.3, uv.y*7.1-seed));
                    float y = (uv.y-0.5)*2.0;
                    y += (n-0.5)*0.34*(0.28+uv.x);
                    float width = lerp(0.34,0.68,saturate(uv.x*0.8))*(0.8+0.28*n2);
                    width *= saturate(1.14-uv.x*uv.x*0.92);
                    width *= 0.86+0.2*tear;
                    width = min(width,0.76);
                    float d = abs(y)/max(width,0.035);
                    float body = saturate(1.0-d);
                    body *= smoothstep(1.08,0.28,d+(n-0.5)*0.5+(tear-0.5)*0.28);
                    body *= smoothstep(1.0,0.78,abs(y));
                    body = pow(body,1.28);
                    float core = exp(-uv.x*1.7)*exp(-y*y*28.0);
                    float streak = pow(saturate(1.0-abs(y)*4.2),7.0)*exp(-uv.x*0.7)*(0.35+0.65*n);
                    glow = (body*1.05+core*1.95+streak*1.2)*fade;
                    col = FireRamp(0.04+uv.x*0.92+d*0.85+age*0.28, d);
                    col *= glow*_Intensity*(1.08+2.15*core)*_Heat;
                    col += float3(1.0,0.34,0.04)*pow(saturate(d),1.45)*body*0.55*fade*_Heat;
                }
                else if (_Mode < 1.5)
                {
                    // Compact overexposed crown at the muzzle.
                    float2 p = uv*2.0-1.0;
                    float r = length(p);
                    float n = Fbm(p*3.4+seed);
                    r += (n-0.5)*0.16;
                    float core = exp(-r*r*20.0);
                    float halo = exp(-r*r*4.6);
                    glow = (core*1.95+halo*0.7)*fade;
                    col = lerp(float3(1.0,0.97,0.88),float3(1.0,0.58,0.12),saturate(r*1.15+age*0.4));
                    col *= glow*_Intensity*(1.55+2.6*core)*_Heat;
                }
                else if (_Mode < 2.5)
                {
                    // Star petal: wide at the crown, pointed and torn toward the tip.
                    float2 nUv = float2(uv.x*3.4+seed*2.1, uv.y*3.8-seed);
                    float n = Fbm(nUv+age*0.5);
                    float tear = Fbm(nUv*2.4+2.7);
                    float y = (uv.y-0.5)*2.0+(n-0.5)*0.42;
                    float width = lerp(1.08,0.30,uv.x)*(0.78+0.36*n);
                    width *= 0.84+0.24*tear;
                    float d = abs(y)/max(width,0.045);
                    float body = pow(saturate(1.0-d),1.18)*saturate(1.1-uv.x);
                    body *= smoothstep(1.14,0.26,d+(n-0.5)*0.55+(tear-0.5)*0.22);
                    body *= smoothstep(1.0,0.72,abs(y));
                    glow = body*fade;
                    col = FireRamp(0.22+uv.x*0.95+d*0.62+age*0.28, d);
                    col *= glow*_Intensity*1.85*_Heat;
                    col += float3(1.0,0.36,0.05)*pow(saturate(d),1.3)*body*0.55*fade*_Heat;
                }
                else
                {
                    // Short-lived spark: white-yellow head, orange tail.
                    float y = abs(uv.y-0.5)*2.0;
                    float body = pow(saturate(1.0-y),3.2)*saturate(1.05-uv.x*0.15);
                    float head = exp(-uv.x*7.0)*exp(-y*y*10.0);
                    glow = (body*0.7+head*1.4)*fade;
                    col = lerp(float3(1.0,0.95,0.72),float3(1.0,0.38,0.06),uv.x);
                    col *= glow*_Intensity*2.2;
                }

                return half4(col,saturate(glow));
            }
            ENDHLSL
        }
    }
}
