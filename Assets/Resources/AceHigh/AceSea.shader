// The sea: turquoise over the sand round the islands, deep blue between them, foam along the rocks and the sun all over it.
Shader "Arena/Ace Sea"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ace.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            float2 Slope(float2 p, float2 e, float far)
            {
                float t = _AceSun.w;
                float2 a = p * 0.045 + float2(t * 0.05, t * 0.032), b = p * 0.16 + float2(-t * 0.11, t * 0.09), c = p * 0.62 + float2(t * 0.35, -t * 0.27);
                float w = saturate(1.3 - far / 420), h = Noise(a) * 2.4 + Noise(b) + 0.32 * w * Noise(c);
                return float2(Noise(a + float2(0.02, 0)) * 2.4 + Noise(b + float2(0.07, 0)) + 0.32 * w * Noise(c + float2(0.28, 0)) - h,
                              Noise(a + float2(0, 0.02)) * 2.4 + Noise(b + float2(0, 0.07)) + 0.32 * w * Noise(c + float2(0, 0.28)) - h) / 0.45;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, to = p - _WorldSpaceCameraPos;
                float far = length(to), t = _AceSun.w;
                float3 way = to / far;
                float2 at = p.xz / SPAN + 0.5, rim = saturate((0.5 - abs(at - 0.5)) * 12);
                half4 map = tex2D(_AceShore, at);
                float away = lerp(1, map.r * map.r, rim.x * rim.y) * 90, sun = lerp(1, map.g, rim.x * rim.y) * CloudShade(p);

                float2 slope = Slope(p.xz, 0, far) * (0.34 / (1 + far * 0.004));
                float3 n = normalize(float3(-slope.x, 1, -slope.y)), back = reflect(way, n);
                back.y = abs(back.y) + 0.004;

                // What lies under it
                float patches = Heaps(p.xz * 0.012 + 3.1), depth = away + (patches - 0.5) * 34;
                half3 under = lerp(half3(0.42, 0.62, 0.44), half3(0.03, 0.42, 0.42), smoothstep(-6, 16, depth));
                under = lerp(under, half3(0.012, 0.20, 0.30), smoothstep(12, 62, depth));
                under = lerp(under, half3(0.008, 0.105, 0.215), smoothstep(48, 100, depth + (patches - 0.5) * 60));
                half reef = smoothstep(0.52, 0.66, Heaps(p.xz * 0.05)) * smoothstep(60, 12, depth) * smoothstep(-2, 10, depth);
                under = lerp(under, under * half3(0.35, 0.5, 0.45), reef * 0.7);
                half3 c = under * (SUNLIGHT * (0.18 + 0.62 * sun) + 0.22);
                c *= 1 + (Noise(p.xz * 0.045 + float2(t * 0.05, t * 0.032)) - 0.5) * 0.35;

                half fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(-way, n)), 5) * 0.72;
                c = lerp(c, Day(normalize(back)), fresnel);
                float close = saturate(dot(back, _AceSun.xyz));
                c += SUNLIGHT * (pow(close, 420) * 5 + pow(close, 40) * 0.12) * sun;

                // Foam: rings that come in and break, and a lace of it at the foot of the rocks. A crest here and there.
                float lace = Heaps(p.xz * 0.22 + float2(t * 0.12, -t * 0.09)), come = sin(away * 0.55 + t * 1.1 + patches * 9);
                float foam = smoothstep(5.5, 0.5, away + lace * 7 - 2) + smoothstep(0.62, 1, come) * smoothstep(17, 4, away) * smoothstep(0.42, 0.62, lace) * 0.8;
                foam += smoothstep(0.735, 0.80, Heaps(p.xz * 0.07 + float2(t * 0.09, t * 0.05))) * smoothstep(0.35, 0.6, lace) * 0.45 * saturate(1.4 - far / 600);
                c = lerp(c, half3(0.88, 0.94, 0.95) * (0.42 + 0.62 * sun), saturate(foam) * 0.9);
                return Out(Haze(c, p), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
