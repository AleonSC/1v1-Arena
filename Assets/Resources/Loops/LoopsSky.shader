// What is out there: a violet night with stars, a moon that is half lit, and something large with a ring on the other side.
Shader "Arena/LoopsSky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Loops.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.vertex.xyz * 60.0, 1));
                return o;
            }

            float2 Flat(float3 d) { float3 a = abs(d); return a.x > a.y && a.x > a.z ? d.zy / a.x : a.y > a.z ? d.xz / a.y + 2.3 : d.xy / a.z + 5.1; }

            float Stars(float2 u, float many, float size, float wide)
            {
                float2 c = floor(u * many), f = frac(u * many) - 0.5;
                float n = Hash(c.x * 7.13 + c.y * 31.7), m = Hash(n * 91.7 + 1.0);
                float2 off = (float2(m, Hash(n * 13.0 + 4.0)) - 0.5) * 0.7;
                float r = length(f - off) / many;
                return step(0.72, n) * saturate((size * (0.4 + m) - r) / wide + 0.5) * (0.55 + 0.45 * step(0.25, Hash(n * 7.0 + floor(_LoopsClock.y * 0.25))));
            }

            // On a ball that far off: where on it, and how far to its rim
            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                float2 u = Flat(d);
                float wide = length(fwidth(d)) * 0.8 + 1e-5;
                // From three sides, so that no edge shows where they meet
                float3 w = pow(abs(d), 5.0); w /= w.x + w.y + w.z;
                float3 a = tex2Dlod(_LoopsBrush, float4(d.zy * 0.62, 0, 1)).rgb * w.x + tex2Dlod(_LoopsBrush, float4(d.xz * 0.62 + 0.3, 0, 1)).rgb * w.y + tex2Dlod(_LoopsBrush, float4(d.xy * 0.62 + 0.7, 0, 1)).rgb * w.z;
                float3 b = tex2Dlod(_LoopsBrush, float4(d.yz * 0.27 + 0.4, 0, 1)).rgb * w.x + tex2Dlod(_LoopsBrush, float4(d.zx * 0.27 + 0.1, 0, 1)).rgb * w.y + tex2Dlod(_LoopsBrush, float4(d.yx * 0.27 + 0.8, 0, 1)).rgb * w.z;
                float cloud = saturate(b.b * 0.7 + a.b * 0.3 + (a.r - 0.5) * 0.10);
                float3 c = lerp(float3(0.075, 0.065, 0.225), float3(0.150, 0.115, 0.400), saturate(0.45 + 0.75 * d.y - 0.35 * d.x));
                c += float3(0.235, 0.110, 0.330) * smoothstep(0.46, 0.50, cloud) * 0.42 + float3(0.300, 0.150, 0.340) * smoothstep(0.62, 0.65, cloud) * 0.42 + float3(0.36, 0.20, 0.30) * smoothstep(0.77, 0.79, cloud) * 0.4;
                c += (a.r - 0.5) * 0.030;
                c += float3(1.0, 0.95, 0.86) * (Stars(u, 13.0, 0.0042, wide) + 0.85 * Stars(u + 3.7, 27.0, 0.0021, wide) + 0.6 * Stars(u.yx + 1.9, 46.0, 0.0012, wide));

                // The moon, up on the left
                float3 m = normalize(float3(-0.590, 0.165, 0.755)), right = normalize(cross(float3(0, 1, 0), m)), up = cross(m, right);
                float2 q = float2(dot(d, right), dot(d, up)) / 0.150;
                float r = length(q), in_ = step(0.0, dot(d, m));
                float disc = saturate((1.0 - r) / (wide / 0.150) + 0.5) * in_;
                float2 hole = tex2Dlod(_LoopsBrush, float4(q * 0.20 + 0.31, 0, 1)).rb;
                float phase = q.x * -0.42 + q.y * 0.86 + (hole.x - 0.5) * 0.02;
                float3 moon = float3(1.0, 0.94, 0.76) * (phase > 0.10 ? 1.0 : phase > -0.16 ? 0.78 : 0.34) * (1.0 - 0.11 * smoothstep(0.50, 0.52, hole.y) - 0.09 * smoothstep(0.66, 0.68, hole.y));
                c += float3(0.44, 0.36, 0.50) * exp(-max(0.0, r - 1.0) * 1.9) * in_ * 0.75;
                c = lerp(c, moon, disc);

                // The other one, on the right and further ahead
                m = normalize(float3(0.800, 0.270, -0.120)); right = normalize(cross(float3(0, 1, 0), m)); up = cross(m, right);
                float3 e = d;
                q = float2(dot(e, right), dot(e, up)) / 0.300;
                q = float2(q.x * 0.94 - q.y * 0.34, q.x * 0.34 + q.y * 0.94);
                r = length(q); in_ = step(0.0, dot(d, m));
                disc = saturate((1.0 - r) / (wide / 0.300) + 0.5) * in_;
                float band = tex2Dlod(_LoopsBrush, float4(q.x * 0.05, q.y * 0.42 + 0.2 + q.x * q.x * 0.03, 0, 1)).b;
                float3 giant = lerp(float3(0.93, 0.47, 0.34), float3(0.98, 0.72, 0.45), smoothstep(0.44, 0.48, band)) * (dot(q, float2(-0.55, 0.62)) > -0.18 + (a.r - 0.5) * 0.06 ? 1.0 : 0.46);
                float ring = length(float2(q.x, q.y * 4.6)), on = step(1.32, ring) * step(ring, 2.05) * (1.0 - 0.75 * step(1.62, ring) * step(ring, 1.70)) * in_;
                c = lerp(c, giant, disc);
                c = lerp(c, float3(0.98, 0.80, 0.62) * (r < 1.35 && q.y > 0.0 ? 0.5 : 0.9), on * (q.y < 0.0 || r > 1.0 ? 0.8 : 0.0));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
