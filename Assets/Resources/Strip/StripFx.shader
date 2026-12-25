// Smoke, flames, sparks and glow: loose quads that face the viewer, or lie as they are.
// Colours come ready multiplied by their alpha: without alpha they are light, with it they are smoke.
Shader "Arena/StripFx"
{
    Properties { _Kind ("0 as it stands, 1 spots that face the viewer", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            float _Kind;

            // uv: from corner to corner, -1 to 1. uv1: how big a spot is, and its shape: 0 soft, 1 a glow with a bright middle, 2 a chip, 3 a flat strip, 4 and on smoke.
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; half3 light : TEXCOORD1; float each : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, eye = _WorldSpaceCameraPos;
                half4 c = v.color;
                c.rgb = Pick(c.rgb);
                float size = v.uv1.x;
                o.light = 1; o.each = 0;
                if (v.uv1.y > 3.5)
                {
                    // Smoke takes the light of where it is.
                    o.light = LitAt(p.xz, 3) * 0.9 + half3(0.12, 0.09, 0.16) + Moving(p, float3(0, 1, 0)) * 0.8 + SunGlow(normalize(p - eye)) * 0.35;
                    o.each = frac(v.uv1.y) * 40;
                }
                if (_Kind > 0.5)
                {
                    float3 to = p - eye;
                    float far = length(to);
                    c *= exp(-pow(far * 0.0008, 1.2));
                    if (v.uv1.y > 3.5) c *= saturate((far - size * 0.5) / (size + 0.3)); // never a wall right in front of the lens
                    size = max(size, far * 0.0011);
                    float3 side = normalize(cross(float3(0, 1, 0), to)), up = normalize(cross(to, side));
                    p += (side * v.uv.x + up * v.uv.y) * size;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.color = c;
                o.uv = float3(v.uv, v.uv1.y);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy);
                half k;
                if (i.uv.z > 3.5)
                {
                    float2 q = i.uv.xy * 1.7 + i.each;
                    float a = Noise(q * 1.3) * 0.6 + Noise(q * 3.1 + 5) * 0.4;
                    k = saturate(1 - r) * saturate(a * 2.1 - 0.45 + (1 - r) * 0.5);
                    k *= 1.25;
                }
                else if (i.uv.z > 2.5) k = saturate(1.6 - 1.6 * abs(i.uv.x));
                else if (i.uv.z > 1.5) k = saturate((1 - abs(i.uv.x) - abs(i.uv.y)) * 5);
                else if (i.uv.z > 0.5) k = saturate(1 - r) * saturate(1 - r) * (0.35 + 0.65 * exp(-r * r * 14)) + exp(-r * r * 160) * 1.2;
                else k = smoothstep(1, 0.15, r);
                clip(k - 0.002);
                half4 c = i.color * k;
                c.rgb *= i.light;
                #ifdef UNITY_COLORSPACE_GAMMA
                c.rgb = LinearToGammaSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
