// Prints a show bill from what TrainSolid wrote down (_MainTex: see Train.cginc): flat inks with crayon between them, dark lines
// where one thing ends and another begins, an evening sky with the sun's rays in it, and paper that shows wherever ink didn't take.
Shader "Arena/Train Page"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Train.cginc"

            sampler2D _MainTex, _Inks;
            float4 _MainTex_TexelSize;
            float4 _Page;   // how many of _MainTex's points go into one of a screen that's 1080 high, and into one of this one; the time; 0
            float4 _Ahead, _Aside, _Above; // which way the camera looks, and from the middle of the picture to its right and upper edge
            float4 _Low;    // where the sun goes down, and how large the picture is, one step ahead

            #define INK half3(0.122, 0.106, 0.227)
            #define PAPER half3(0.965, 0.902, 0.741)

            float4 At(float2 uv) { return tex2Dlod(_MainTex, float4((floor(uv * _MainTex_TexelSize.zw) + 0.5) * abs(_MainTex_TexelSize.xy), 0, 0)); }
            half3 Tone(float row, float which) { return tex2Dlod(_Inks, float4((which + 0.5) / 4, (row + 0.5) / 32, 0, 0)).rgb; }
            float Speck(float2 at, float wide, float seed) { return Noise(float3(float2(at.x * 0.8 - at.y * 0.6, at.x * 0.6 + at.y * 0.8) / wide, seed)); } // askew, or it looks like a grid
            float Part(float from, float to, float v) { return saturate((v - from) / (to - from)); }

            // Colours are the painter's here, and only become light at the very end.
            half4 Paint(float4 key, half grain)
            {
                if (key.g < 0.5) return 0;
                bool person = key.g > PERSON - 0.5;
                float row = person ? key.g - PERSON : key.g;
                half light = key.r + grain;
                half3 c = lerp(lerp(Tone(row, 2), Tone(row, 1), Part(0.33, 0.365, light)), Tone(row, 0), Part(0.655, 0.69, light));
                if (!person) c = lerp(c, half3(0.953, 0.643, 0.353), Part(0.32, 0.9, 1 - exp(-exp2(key.b) / 420)) * 0.38);
                return half4(lerp(c, INK, Part(0.12, 0.09, light)), 1);
            }

            half3 Sky(float3 way, float2 at)
            {
                half t = 1 - way.y / 0.27 + (Speck(at, 2.6, 24) - 0.5) * 0.10;
                half3 c = lerp(half3(0.122, 0.541, 0.573), half3(0.965, 0.776, 0.361), smoothstep(0.15, 0.74, t));
                c = lerp(c, half3(0.941, 0.478, 0.227), smoothstep(0.74, 1.15, t));
                // Rays, and in the middle of them the sun
                float3 side = normalize(cross(float3(0, 1, 0), _Low.xyz)), up = cross(_Low.xyz, side);
                float ahead = dot(way, _Low.xyz);
                float2 off = float2(dot(way, side), dot(way, up)) / max(abs(ahead), 0.05) / _Low.w;
                float far = ahead > 0 ? length(off) : 9, ray = Part(-0.12, 0.12, cos(atan2(off.y, off.x) * 26 + _Page.z * 0.25));
                half3 pale = half3(1, 0.941, 0.769);
                c = lerp(c, pale, 0.62 * ray * step(0, ahead));
                c = lerp(c, pale, Part(0.2015, 0.1995, far));
                c = lerp(c, half3(0.886, 0.224, 0.122), Part(0.166, 0.164, far));
                // Clouds, darker underneath
                float2 drift = float2(cos(_Page.z * 0.002), sin(_Page.z * 0.002)), round_ = normalize(way.xz) * 3.2;
                float3 spot = float3(round_.x * drift.x - round_.y * drift.y, way.y * 21, round_.x * drift.y + round_.y * drift.x + 31);
                float cloud = Rough(spot), under = Rough(spot + float3(0, 0.16, 0));
                float there = Part(0.045, 0.05, way.y) * Part(0.205, 0.21, far);
                c = lerp(c, half3(0.984, 0.914, 0.741), Part(0.575, 0.582, cloud) * there * 0.95);
                return lerp(c, half3(0.914, 0.627, 0.353), Part(0.575, 0.582, under) * Part(0.585, 0.578, cloud) * there * 0.9);
            }

            half3 Facing(float code) { float y = floor(code / 32); float2 n = float2(code - y * 32, y) / 31 * 2 - 1; return half3(n, sqrt(saturate(1 - dot(n, n)))); }
            // How far away, the other way round: along anything flat that goes up evenly.
            float Near(float4 key) { return key.g < 0.5 ? 0 : exp2(-key.b); }
            // How thick a line is round something, in points of a screen that's 1080 high.
            float Pen(float4 key) { return key.g < 0.5 || abs(key.g - STREAK) < 0.5 ? 0 : key.g > PERSON - 0.5 ? 2.7 : clamp(3.3 * pow(3.2 * Near(key), 0.42), 1.25, 3.0); }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw, px = abs(_MainTex_TexelSize.xy), at = i.uv * size / _Page.x, all = size / _Page.x;
                float2 look = i.uv * 2 - 1;
                half grain = (Speck(at, 1.7, 14) - 0.5) * 0.24 + (Speck(at, 34, 15) - 0.5) * 0.07;

                // What colour, from four points for each one on the screen
                half4 c = 0;
                float o = _Page.y > 1.2 ? 0.5 * _Page.y * 0.5 : 0;
                c += Paint(At(i.uv + px * float2(o, o)), grain) + Paint(At(i.uv + px * float2(-o, o)), grain) + Paint(At(i.uv + px * float2(o, -o)), grain) + Paint(At(i.uv - px * float2(o, o)), grain);
                c *= 0.25;
                if (c.a < 1) c.rgb += (1 - c.a) * Sky(normalize(_Ahead.xyz + _Aside.xyz * look.x + _Above.xyz * look.y), at);

                // How thick a line is: that's up to whatever is nearest here
                float4 mid = At(i.uv);
                float pen = Pen(mid), reach = 3 * _Page.x; int k;
                for (k = 0; k < 6; k++) { float a = k * 1.0472; pen = max(pen, Pen(At(i.uv + float2(cos(a), sin(a)) * px * reach * 0.55))); }
                pen *= 0.8 + 0.4 * Speck(at, 22, 9);
                // And then in how many directions something ends. Two points across from each other tell what's flat from what isn't.
                float round_ = 0, fold = 0, here = Near(mid), r = max(pen * _Page.x * 0.72, 1.0);
                half3 faces = Facing(mid.a);
                for (k = 0; k < 11; k++)
                {
                    float a = k * 2.39996, d = sqrt((k + 0.7) / 11.0);
                    float2 to = float2(cos(a), sin(a)) * d * r * px;
                    float4 p = At(i.uv + to), q = At(i.uv - to);
                    if (abs(p.g - STREAK) < 0.5) p = mid;
                    if (abs(q.g - STREAK) < 0.5) q = mid;
                    float np = Near(p), nq = Near(q), most = max(here, max(np, nq));
                    float other = max(abs(p.g - mid.g), abs(q.g - mid.g)), sand = step(abs(p.g - SAND) + abs(q.g - SAND) + abs(mid.g - SAND), 0.5);
                    float edge = step(0.040 + 0.03 * most, abs(np + nq - 2 * here) / max(most, 1e-5)) * (1 - sand);
                    // Somebody, and what isn't; or something, and the sky
                    edge = max(edge, step(PERSON * 0.5, other) + step(min(p.g, min(q.g, mid.g)), 0.5) * step(0.5, other));
                    round_ += saturate(edge);
                    float bent = step(min(dot(faces, Facing(p.a)), dot(faces, Facing(q.a))), 0.72) * step(0.005, most) * (1 - sand);
                    fold += step(d, 0.62) * (1 - saturate(edge)) * max(bent, step(0.5, other));
                }
                half ink = max(smoothstep(0.6, 3.6, round_), 0.92 * smoothstep(0.5, 2.6, fold)) * step(0.5, abs(mid.g - STREAK));

                // The paper: cloudy, folded, and worn where the ink didn't take
                half3 paper = PAPER * (1 + (Speck(at, 130, 3) - 0.5) * 0.10 + (Speck(at, 2.2, 4) - 0.5) * 0.07);
                float2 crease = abs(float2(abs(at.x / all.x - 0.5) - 0.1667, at.y / all.y - 0.5)) * all + (Speck(at.yx, 60, 5) - 0.5) * 3;
                paper *= 1 - 0.13 * exp(-crease.x * crease.x / 3) - 0.13 * exp(-crease.y * crease.y / 3);
                float bare = Speck(at, 1.8, 16) + 0.34 * Speck(at, 60, 17);
                half took = 1 - (0.40 + 0.45 * smoothstep(0.1, 0.5, dot(c.rgb, half3(0.30, 0.59, 0.11)))) * Part(1.08, 1.18, bare); // it shows most on something dark
                c.rgb = lerp(paper, c.rgb * (0.80 + 0.20 * paper / PAPER), 0.97 * took);
                c.rgb = lerp(c.rgb, INK, ink * 0.97 * (1 - 0.8 * Part(1.10, 1.20, bare)));

                // Its edge
                float rim = min(min(at.x, all.x - at.x), min(at.y, all.y - at.y));
                c.rgb = lerp(paper, c.rgb, Part(21, 21.7, rim));
                c.rgb = lerp(c.rgb, half3(0.847, 0.196, 0.122), max(Part(4.3, 3.7, abs(rim - 16)), Part(1.4, 0.8, abs(rim - 7))) * took);
                c.rgb = saturate(c.rgb);
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return half4(c.rgb, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
