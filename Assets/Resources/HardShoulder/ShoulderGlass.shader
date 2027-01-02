// The truck's windows: hardly there, until the sun or the rain is on them, or a bullet has been through.
Shader "Arena/Shoulder Glass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "DisableBatching" = "True" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            float4 _Holes[6]; // where bullets went through: place, and how large the star round it is
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); o.normal = UnityObjectToWorldNormal(v.normal); return o; }

            /// The star a bullet leaves: rays, and rings between them.
            float Star(float2 p, float size, float seed)
            {
                float r = length(p) / size;
                if (r > 1.0) return 0.0;
                float a = atan2(p.y, p.x) / 6.28318 * 15.0, k = floor(a), f = frac(a) - 0.5, w = 0.011 / max(r, 0.04);
                float bend = (Hash(float2(k, seed)) - 0.5) * 0.6, far = 0.45 + 0.55 * Hash(float2(k, seed + 4.0));
                float c = (1.0 - smoothstep(w * 0.4, w, abs(f - bend * r))) * step(r, far) * (1.0 - r * 0.6);
                float ring = r * 6.5 + (Hash(float2(k, seed + 9.0)) - 0.5) * 0.35;
                c = max(c, (1.0 - smoothstep(0.05, 0.10, abs(frac(ring) - 0.5))) * step(Hash(float2(floor(ring), k + seed)), 0.75 - r * 0.6) * step(r, 0.7));
                return max(c, 1.0 - smoothstep(0.05, 0.10, r)) * step(0.022, r);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), w = i.world; if (dot(n, v) < 0.0) n = -n;
                float2 p = abs(n.x) > 0.7 ? w.zy : float2(w.x, w.y);
                float f = 0.03 + 0.6 * pow(1.0 - saturate(dot(n, v)), 5.0), a = 0.03;
                float3 c = Around(w, reflect(-v, n), 0.05) * f;
                float dust = Noise(p * 0.33).r * 0.6 + Noise(p * 1.3).g * 0.4;
                if (RAIN)
                {
                    // drops, and what runs down between them; at speed it runs back instead
                    float lit = 0.0; float2 q = p * float2(1.0, 1.0);
                    for (int s = 0; s < 3; s++)
                    {
                        float size = 34.0 + s * 27.0; float2 g = q * size + float2(s * 7.3, _ShNow.x * (s == 0 ? 1.4 : 0.0)), cell = floor(g), o = frac(g) - 0.5;
                        float h = Hash(cell + s * 31.0), life = frac(h * 13.0 + _ShNow.x * (0.15 + h * 0.3)); float2 at = float2(frac(h * 57.0) - 0.5, frac(h * 91.0) - 0.5) * 0.5; float r = (0.10 + 0.22 * frac(h * 7.0)) * step(h, 0.26) * smoothstep(1.0, 0.7, life);
                        float d = length(o - at) / max(r, 0.001); lit += step(d, 1.0) * (0.25 + 1.4 * saturate(dot((o - at) / max(r, 0.001), float2(0.3, 0.75))));
                    }
                    float3 wash = tex2Dlod(_ShWall, float4((w.z + 14.0 + _ShNow.y) / 144.0 + p.x * 0.05, w.x < 0.0 ? 0.2 : 0.7, 0.0, 4.5)).rgb;
                    c += (wash * 0.5 + float3(0.09, 0.045, 0.02)) * lit * 0.7; a = max(a, saturate(lit) * 0.25);
                }
                else
                {
                    float s = max(dot(-v, SunWay), 0.0);
                    c += SunLight * (0.0016 + 0.03 * pow(s, 14.0)) * (0.25 + 1.6 * dust * dust); a += 0.05 * dust;
                }
                float star = 0.0;
                for (int k = 0; k < 6; k++) if (_Holes[k].w > 0.0) { float3 d = w - _Holes[k].xyz; if (dot(d, d) < 0.4 && abs(dot(d, n)) < 0.1) star = max(star, Star(abs(n.x) > 0.7 ? d.zy : d.xy, _Holes[k].w, k * 3.0 + 1.0)); }
                c += (RAIN ? float3(0.12, 0.16, 0.2) : float3(1.1, 0.85, 0.62)) * star; a = max(a, star * 0.7);
                return Out(c, saturate(a));
            }
            ENDCG
        }
    }
}
