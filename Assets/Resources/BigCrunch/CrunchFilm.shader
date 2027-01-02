// Makes the picture out of the film: the sky goes behind it, light bends round the black holes, what's bright spreads.
Shader "Hidden/Arena/Crunch/Film"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "Crunch.cginc"
        sampler2D _MainTex, _Sky, _Soft;
        float4 _Part;     // which part of the sky is seen: its size, and where from
        float4 _Step;     // one step of the blur, or half a dot of the film
        float4 _Out;      // how wide the picture is for its height, dots across, 1 where Unity wants real light, how dark it all is
        float4 _Holes[7]; // where, how large in heights of the picture, and how much of what it does to light is there

        // Light covers nothing of the sky, everything else does: see its alpha
        float3 Film(float2 u)
        {
            float4 f = tex2Dlod(_MainTex, float4(u, 0.0, 0.0));
            return f.rgb + tex2Dlod(_Sky, float4((u - 0.5) * _Part.xy + 0.5 + _Part.zw, 0.0, 0.0)).rgb * (1.0 - saturate(f.a));
        }
        ENDCG

        Pass // 0: the sky, once
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * float2(3.2, 2.0), q = p * 1.6;
                float w = Clouds(q + Clouds(q * 1.7 + 4.0) * 1.6), d = Clouds(q * 2.3 + w * 2.0 + 9.0), band = exp(-pow(abs(p.y * 0.9 + p.x * 0.35 + 0.12 - w * 0.25), 2.0) * 3.2);
                float3 c = float3(0.004, 0.006, 0.016) + band * (float3(0.16, 0.05, 0.10) * pow(w, 1.6) * 1.5 + float3(0.03, 0.06, 0.16) * d);
                c += band * pow(max(0.0, w - 0.42) * 2.2, 2.0) * float3(0.5, 0.2, 0.12) * 0.6;
                c *= 1.0 - 0.75 * smoothstep(0.48, 0.72, d) * band;
                for (int k = 0; k < 4; k++) // stars, the largest with the cross a telescope gives them
                {
                    float s = 26.0 + k * 38.0;
                    float2 g = p * s + k * 7.3, id = floor(g), f = frac(g) - 0.5;
                    float h = Hash(id + k);
                    float2 o = (float2(Hash(id + 3.1), Hash(id + 8.7)) - 0.5) * 0.7;
                    float r = length(f - o), there = step(0.72, h), much = there * pow(frac(h * 77.0), 5.0);
                    float3 t = lerp(float3(1.0, 0.72, 0.5), float3(0.65, 0.8, 1.0), frac(h * 31.0));
                    c += t * (much * 0.9 + 0.12 * there) * exp(-r * r * (300.0 - k * 40.0));
                    if (k == 0 && much > 0.35) { float2 u = abs(f - o); c += t * much * (exp(-u.x * 70.0) * exp(-u.y * 9.0) + exp(-u.y * 70.0) * exp(-u.x * 9.0)) * 0.8; }
                }
                float2 g2 = p * 6.5, f2 = frac(g2) - 0.5; // galaxies far away
                float h2 = Hash(floor(g2) + 50.0);
                if (h2 > 0.7)
                {
                    float a = h2 * 40.0, co = cos(a), si = sin(a);
                    float2 u = float2(co * f2.x + si * f2.y, -si * f2.x + co * f2.y);
                    u.y *= 2.0 + 4.0 * frac(h2 * 13.0);
                    float r = length(u);
                    c += lerp(float3(1.0, 0.7, 0.45), float3(0.5, 0.7, 1.0), frac(h2 * 91.0)) * (exp(-r * 34.0) * 0.55 + exp(-r * 12.0) * 0.08);
                }
                return float4(c, 1.0);
            }
            ENDCG
        }
        Pass // 1: only what's bright, smaller
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 o = _Step.xy;
                float3 c = (min(Film(i.uv + o), 6.0) + min(Film(i.uv - o), 6.0) + min(Film(i.uv + float2(o.x, -o.y)), 6.0) + min(Film(i.uv + float2(-o.x, o.y)), 6.0)) * 0.25;
                return float4(c * smoothstep(0.55, 1.3, max(c.r, max(c.g, c.b))), 1.0);
            }
            ENDCG
        }
        Pass // 2: spread
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = 0.0;
                float s = 0.0;
                for (int k = -7; k <= 7; k++) { float w = exp(-k * k / 16.0); c += w * tex2Dlod(_MainTex, float4(i.uv + _Step.xy * k, 0.0, 0.0)).rgb; s += w; }
                return float4(c / s, 1.0);
            }
            ENDCG
        }
        Pass // 3: the picture
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 u = i.uv, wide = float2(_Out.x, 1.0), q = (i.uv - 0.5) * wide * 1.15;
                float spared = 1.0; // it stays black in there
                for (int k = 0; k < 7; k++)
                {
                    float2 d = (i.uv - _Holes[k].xy) * wide;
                    float r = length(d), R = _Holes[k].z;
                    if (R <= 0.0) continue;
                    if (r > R * 0.98 && r < R * 7.0) u -= d / r * (R * R * 0.36 * _Holes[k].w / r * smoothstep(R * 7.0, R * 2.0, r)) / wide;
                    spared *= 1.0 - 0.88 * _Holes[k].w * (1.0 - smoothstep(R * 1.1, R * 1.34, r));
                }
                float3 c = Film(u) + tex2Dlod(_Soft, float4(i.uv, 0.0, 0.0)).rgb * spared * 0.85;
                c = 1.0 - exp(-c * 1.35);
                c *= 1.0 - 0.42 * dot(q, q);
                c += (Hash(floor(i.uv * float2(_Out.y, _Out.y / _Out.x)) + frac(_Clock) * 60.0) - 0.5) * 0.022;
                c = pow(max(c, 0.0), 0.92) * (1.0 - _Out.w);
                if (_Out.z > 0.5) c = c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
