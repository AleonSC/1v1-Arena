// Sumo Ring, the last of three: the lake behind what SumoSolid.shader has drawn, with the night sky upside down in it, the outlines
// round everything, and then the paper it is all printed on. Between those two SumoMarks.shader adds dust, foam and petals.
Shader "Hidden/Sumo/Paint"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Sumo.cginc"

        sampler2D _MainTex, _SumoDrawn;
        sampler2D_float _SumoShape;
        float4 _SumoRight, _SumoUp; // from the middle of the picture to its edges, a metre in front of the eye
        float4 _SumoRipples[6];     // on the water: x and z, how far they have got (0 to 1), how strong

        // What stands in the lake: x and z, how wide it is there. The same as in Art/SumoRing/things.py
        static const float4 Stands[13] =
        {
            float4(-17.5, 13.5, 3.2, 2.2), float4(-15.2, 11.6, 1.8, 1.4), float4(-20.4, 12.0, 1.9, 1.6), float4(19.5, 9.5, 1.6, 1.2), float4(18.0, 8.3, 0.85, 0.75), float4(-9.2, -6.4, 1.15, 0.85), float4(9.8, -5.6, 0.95, 0.75),
            float4(3.15, 13.79, 0.52, 0.52), float4(8.05, 15.21, 0.52, 0.52), float4(-11.8, 7.6, 0.75, 0.75), float4(11.8, 7.6, 0.75, 0.75), float4(-12.9, -1.6, 0.75, 0.75), float4(12.9, -1.6, 0.75, 0.75)
        };

        float4 Shape(float2 uv) { return tex2Dlod(_SumoShape, float4(uv, 0, 0)); }

        /// The lake where that ray meets it. All that is in the sky is in there upside down.
        float3 Lake(float3 v)
        {
            float t = _SumoTime;
            float3 w = _SumoEye.xyz + v * ((Water - _SumoEye.y) / min(v.y, -0.05)), m = float3(v.x, -v.y, v.z);
            float d = length(w - _SumoEye.xyz), steep = m.y / max(length(m.xz), 1e-3), turn = atan2(m.x, m.z);
            // Rows of waves, straight across the picture
            float2 p = w.xz;
            float bend = Fbm(p * float2(0.16, 0.42) + float2(t * 0.02, 0)) - 0.48, sway = Fbm(float2(p.x * 0.30, p.y * 1.9 + t * 0.10)) - 0.48;
            float rows = sin(p.y * 4.6 + bend * 15 + 0.30 * sin(p.x * 1.7 + bend * 9) - t * 0.35);
            float jag = sway * 0.7 + rows * 0.10;

            float3 deep = float3(0.060, 0.135, 0.300), pale = float3(0.215, 0.400, 0.560);
            float3 c = lerp(pale, deep, smoothstep(0.42, 1.25, steep + jag * 0.16));
            c *= 0.95 + 0.10 * Fbm(float2(p.x * 0.35, p.y * 5)); // the grain of the block

            // Fuji hangs from the far shore
            float side = clamp(abs(turn + 0.15 + jag * 0.03) - 0.012, 0, 0.38), hill = 0.645 - side * 2.0 + 2.6 * side * side - steep + jag * 0.03;
            float snow = steep - 0.572 + 0.040 * abs(frac(turn * 17 + 0.3) * 2 - 1) + jag * 0.03;
            c = lerp(c, lerp(float3(0.105, 0.205, 0.390), float3(0.80, 0.85, 0.87), smoothstep(-0.006, 0.006, snow)), smoothstep(-0.008, 0.008, hill) * 0.80);

            // The moon, cut to pieces by the waves
            float2 q = float2(turn + 0.40 + jag * 0.03, (steep - 0.50 + jag * 0.02) * 0.80);
            float disc = length(q);
            c = lerp(c, Cream, smoothstep(0.052, 0.049, disc) * (0.72 + 0.28 * step(-0.55, rows)));
            c = lerp(c, Cream, smoothstep(0.45, 0.70, rows) * smoothstep(0.06, 0.02, abs(q.x) - 0.03 * (steep - 0.5)) * smoothstep(0.56, 0.60, steep) * smoothstep(1.5, 0.7, steep) * 0.7);

            // Stars
            float2 cell = p * 0.62, at = floor(cell);
            float any = Grain(at + 71), sparkle = length(frac(cell) - 0.5 - 0.3 * float2(Grain(at + 5) - 0.5, Grain(at + 9) - 0.5));
            c = lerp(c, Cream, step(0.86, any) * smoothstep(0.085, 0.055, sparkle) * (0.45 + 0.35 * sin(t * 1.7 + any * 90)) * smoothstep(0.5, 0.8, steep));

            // The waves themselves: pale crests, and dark ones under them, that come and go
            float where1 = Fbm(p * float2(0.20, 0.55) + float2(-t * 0.03, 3));
            c = lerp(c, float3(0.52, 0.68, 0.76), smoothstep(0.80, 0.93, rows) * smoothstep(0.47, 0.60, where1) * 0.62);
            c = lerp(c, float3(0.040, 0.095, 0.225), smoothstep(-0.78, -0.93, rows) * smoothstep(0.44, 0.60, where1) * 0.55);

            // Every light has a long one below it, and warms the water around
            float shine = 0, pool = 0;
            for (int i = 0; i < 18; i++)
            {
                float3 l = _SumoLamps[i].xyz;
                float2 to = l.xz - w.xz;
                float along = dot(to, m.xz) / max(dot(m.xz, m.xz), 1e-4), size = 0.22 + 0.36 * saturate(_SumoLamps[i].w);
                float off = length(to - m.xz * along) * (along > 0 ? 1 : 9), up = w.y + m.y * along - l.y, tall = 1.1 + 2.2 * saturate(_SumoLamps[i].w);
                shine = max(shine, smoothstep(size, size * 0.75, off + abs(jag) * 1.4 + 0.25 * abs(up) / tall) * smoothstep(tall, tall * 0.4, abs(up)) * step(-0.35 - 0.9 * saturate(1 - abs(up) / tall), rows));
                pool += _SumoLamps[i].w / (1 + dot(to, to) * 0.55);
            }
            c = lerp(c, float3(0.36, 0.45, 0.50), smoothstep(0.33, 0.38, pool + jag * 0.5) * 0.32);
            c = lerp(c, float3(1.0, 0.76, 0.36), saturate(shine) * 0.92);

            // What stands in it: the ring's own column upside down, and its shadow
            float R = _SumoRing.x, r = length(p), foot = R * 0.90 + 0.12;
            float2 to0 = -p;
            float along0 = dot(to0, m.xz) / max(dot(m.xz, m.xz), 1e-4), off0 = length(to0 - m.xz * along0) + jag * 0.5, near0 = along0 * length(m.xz) - sqrt(max(R * R - off0 * off0, 0)), up0 = w.y + m.y / max(length(m.xz), 1e-3) * near0;
            c = lerp(c, float3(0.085, 0.095, 0.185), smoothstep(R * 0.92, R * 0.92 - 0.10, off0) * step(0, along0) * smoothstep(0.2, -0.2, up0 + jag) * 0.72);
            float3 map = mul(_SumoMap, float4(w, 1)).xyz;
            if (map.x > 0.002 && map.y > 0.002 && map.x < 0.998 && map.y < 0.998) c *= lerp(float3(0.62, 0.66, 0.78), 1, step(map.z - 0.2, tex2Dlod(_SumoShade, float4(map.xy + jag * 0.004, 0, 0)).r));

            // Foam with fingers, round everything: near is how far away the nearest edge is
            float near = r - foot, round1 = atan2(p.x, p.y) * R;
            for (int s = 0; s < 13; s++)
            {
                float2 e = p - Stands[s].xy; float2 k = e / Stands[s].zw; float l = length(k), n0 = (l - 1) * min(Stands[s].z, Stands[s].w);
                if (n0 < near) { near = n0; round1 = atan2(k.x, k.y) * Stands[s].z + s * 3; }
            }
            float finger = abs(frac(round1 * 0.85 + 0.6 * sin(round1 * 0.31)) * 2 - 1), lap = 0.5 + 0.5 * sin(t * 0.8 + round1 * 0.25);
            float foam = 0.16 + 0.17 * finger * (0.5 + 0.5 * lap) + (Fbm(p * 1.6 + t * 0.05) - 0.48) * 0.30;
            c = lerp(c, float3(0.10, 0.22, 0.42), smoothstep(foam + 0.10, foam + 0.07, near) * 0.9);
            c = lerp(c, float3(0.93, 0.95, 0.93), smoothstep(foam + 0.02, foam - 0.02, near));
            float out1 = near - 0.75 - 0.35 * lap - 0.10 * finger;
            c = lerp(c, float3(0.72, 0.82, 0.86), smoothstep(0.045, 0.02, abs(out1)) * smoothstep(0.42, 0.52, Fbm(float2(round1 * 0.5, t * 0.1))) * 0.8);

            for (int n = 0; n < 6; n++)
            {
                float2 e = p - _SumoRipples[n].xy; float l = length(e) + (Fbm(e * 1.2 + n) - 0.48) * 0.35, u = _SumoRipples[n].z, big = _SumoRipples[n].w * (1 - u);
                float ring = max(smoothstep(0.22, 0.10, abs(l - 0.6 - u * 5.2)), 0.8 * smoothstep(0.14, 0.06, abs(l - 0.4 - u * 3.4)));
                c = lerp(c, float3(0.93, 0.95, 0.93), saturate(ring * big * 1.4));
            }
            // Mist far out
            return lerp(c, float3(0.42, 0.56, 0.64), smoothstep(44, 90, d) * 0.65);
        }

        float4 fragPicture(v2f_img i) : SV_Target
        {
            float2 uv = i.uv, px = uv * _SumoSize.xy / _SumoSize.z, one = _SumoSize.z / _SumoSize.xy;
            // The colours were printed a hair beside the lines
            float4 drawn = tex2Dlod(_SumoDrawn, float4(uv + float2(-0.55, 0.40) * one, 0, 0));
            float3 c = drawn.rgb;
            if (drawn.a < 0.999) c += Lake(normalize(_SumoAhead.xyz + _SumoRight.xyz * (uv.x * 2 - 1) + _SumoUp.xyz * (uv.y * 2 - 1))) * (1 - drawn.a);

            // The lines: cut with a knife, so they swell and get thin again
            float thick = Fbm(px / 46);
            float2 off = (float2(Soft(px / 23), Soft(px / 23 + 40)) - 0.5) * 1.1 * one;
            float4 here = Shape(uv + off);
            float z0 = here.w <= 0 ? 300 : here.w, wide = lerp(0.75, 1.75, smoothstep(0.34, 0.62, thick)) * clamp(26 / min(z0, 60), 0.6, 1.5), e = 0;
            for (int n = 0; n < 12; n++)
            {
                float s, k;
                sincos(n * 0.5236 + 0.2, s, k);
                float4 q = Shape(uv + off + float2(k, s) * wide * (n % 2 == 0 ? 1 : 0.55) * one);
                float z = q.w <= 0 ? 300 : q.w;
                float edge = smoothstep(0.008, 0.022, (z0 - z) / min(z0, z)); // something nearer begins here
                if (here.w > 0 && q.w > 0)
                {
                    float other = smoothstep(0.0015, 0.0028, abs(q.z - here.z)), crease = smoothstep(0.62, 1.05, length(q.xy - here.xy));
                    edge = max(edge, max(other * 0.62, crease * 0.50));
                }
                e += edge;
            }
            e = smoothstep(0.13, 0.40, e / 12);
            return float4(lerp(c, Ink, e * 0.94 * lerp(1, 0.72, smoothstep(26, 50, z0) * step(z0, 200))), 1);
        }

        float4 fragPaper(v2f_img i) : SV_Target
        {
            float2 px = i.uv * _SumoSize.xy / _SumoSize.z;
            float3 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)).rgb;
            // Paper made of mulberry, that the colour doesn't cover evenly, and the grain of the wood it was printed with
            float fibre = (Fbm(float2(px.x / 50, px.y / 2.6)) + Fbm(float2(px.x / 2.6, px.y / 40))) * 0.5, speck = Fbm(px / 2.1);
            float grain = Fbm(float2(px.x / 210, px.y / 5 + 2.4 * Fbm(float2(px.x / 260, px.y / 90))));
            float3 paper = lerp(float3(1.0, 0.985, 0.945), float3(0.965, 0.935, 0.870), smoothstep(0.30, 0.72, Fbm(px / 240))) * (0.965 + 0.07 * fibre);
            float dark = 1 - dot(c, float3(0.3, 0.59, 0.11));
            c = lerp(c, 1, dark * (0.050 * smoothstep(0.50, 0.66, speck) + 0.060 * smoothstep(0.50, 0.64, grain)));
            c *= paper;
            // The print has an edge, and it isn't quite straight
            float2 size = _SumoSize.xy / _SumoSize.z, m = min(px, size - px);
            float rough = (Fbm(px / 34) - 0.48) * 5 + (Fbm(px / 7) - 0.48) * 2.2, rim = min(m.x, m.y) - 5.5 + rough;
            c = lerp(Cream * paper, c, smoothstep(-0.8, 0.8, rim));
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            return float4(c, 1);
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragPicture
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragPaper
            ENDCG
        }
    }
}
