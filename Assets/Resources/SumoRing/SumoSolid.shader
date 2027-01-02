// Sumo Ring, first of three: the wrestlers, the ring and everything in the lake, in flat colours as they are printed one after
// another, and next to it which way everything faces, what it belongs to and how far away it is, for the outlines. SumoPaint.shader
// makes the picture of it, with the lake around.
Shader "Hidden/Sumo/Solid"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "Sumo.cginc"

        float4 _Bones[72];  // three rows for each bone
        float4 _Who;        // x: what it belongs to, for the outlines; y: 1 while it hurts; z: 1 for what belongs to the fight, and is kept bright
        float4 _SumoFeet[2];  // where they stand (x and z), how large they are, how firmly they are planted (0 to 1)
        float4 _SumoGuard[2]; // which way they look (x and z), and 1 as long as they are on the ring
        float4 _SumoOwn[2];   // their colours
        float4x4 _SumoPicture, _SumoMoonPicture;

        struct Corner { float4 at : POSITION; float3 facing : NORMAL; float4 color : COLOR; float4 more : TEXCOORD0; float4 bone : TEXCOORD1; float4 much : TEXCOORD2; };
        struct Way { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 facing : TEXCOORD1; float3 made : TEXCOORD2; float4 more : TEXCOORD3; float warm : TEXCOORD4; float4 color : COLOR; };
        struct Dark { float4 pos : SV_POSITION; float far : TEXCOORD0; };
        struct Both { float4 ink : SV_Target0; float4 shape : SV_Target1; };

        // ------------------------------------------------ where everything is

        void Bend(Corner v, out float3 at, out float3 facing)
        {
            float4 a = 0, b = 0, c = 0;
            for (int i = 0; i < 4; i++)
            {
                int k = (int)(v.bone[i] + 0.5) * 3;
                a += _Bones[k] * v.much[i]; b += _Bones[k + 1] * v.much[i]; c += _Bones[k + 2] * v.much[i];
            }
            float4 p = float4(v.at.xyz, 1);
            at = float3(dot(a, p), dot(b, p), dot(c, p));
            facing = float3(dot(a.xyz, v.facing), dot(b.xyz, v.facing), dot(c.xyz, v.facing));
        }

        /// The ring is made round a circle of 1. more.z: how many metres further out, more.w: how much of the ring's size.
        /// Things that are tied to it have in bone.x how many centimetres to the side they are.
        float3 Round(Corner v)
        {
            float2 d = v.at.xz;
            return float3(d.x, 0, d.y) * (_SumoRing.x * v.more.w + v.more.z) + float3(d.y, 0, -d.x) * ((v.bone.x - 128) * 0.01) + float3(0, v.at.y, 0);
        }

        float Warm(float3 at)
        {
            float s = 0;
            for (int i = 0; i < 18; i++) { float3 d = at - _SumoLamps[i].xyz; s += _SumoLamps[i].w / (1 + dot(d, d) * 0.30); }
            return s;
        }

        Way Made(Corner v, float3 world, float3 facing)
        {
            Way o;
            o.world = world; o.facing = facing; o.made = v.at.xyz; o.more = v.more; o.color = v.color;
            o.warm = _Who.z > 0.5 ? 0 : Warm(world);
            o.pos = mul(_SumoPicture, float4(world, 1));
            return o;
        }

        Way vertBody(Corner v)
        {
            float3 at, facing;
            Bend(v, at, facing);
            float kind = floor(v.color.a * 255 + 0.5);
            // Those who watch hop up and down; a banner is moved by the wind, the more the further down
            if (_Who.z < 0.5 && (kind == 17 || kind == 2 || kind == 14 || kind == 10) && v.more.w > 0.5) at.y += 0.16 * abs(sin(_SumoTime * (4.2 + v.more.z) + v.more.z * 40));
            if (_Who.z < 0.5 && kind == 14 && v.more.w < 0.5) at.xz += float2(0.10, 0.22) * v.more.z * sin(_SumoTime * 2.6 - v.more.z * 4 + v.at.x);
            Way o = Made(v, at, facing);
            if (v.more.y > 1.5 ? _Who.y < 0.5 : v.more.y > 0.5 && _Who.y > 0.5) o.pos = float4(9, 9, 9, 1); // two faces in one: 1 is there while they are well, 2 while it hurts
            return o;
        }
        Way vertStill(Corner v) { return Made(v, v.at.xyz, v.facing); }
        Way vertRound(Corner v)
        {
            Way o = Made(v, Round(v), v.facing);
            o.made = float3((v.bone.x - 128) * 0.01, v.at.y, v.more.z);
            return o;
        }

        Dark Shade(float3 at) { Dark o; o.pos = mul(_SumoMoonPicture, float4(at, 1)); o.far = mul(_SumoMap, float4(at, 1)).z; return o; }
        Dark vertBodyDark(Corner v) { float3 at, facing; Bend(v, at, facing); return Shade(at); }
        Dark vertRoundDark(Corner v) { return Shade(Round(v)); }
        float4 fragDark(Dark i) : SV_Target { return i.far; }

        // ------------------------------------------------ and its colours

        /// How much of the moon gets there.
        float Lit(float3 at, float2 pix)
        {
            float3 m = mul(_SumoMap, float4(at, 1)).xyz;
            if (m.x < 0.002 || m.y < 0.002 || m.x > 0.998 || m.y > 0.998) return 1;
            float s, c, l = 0;
            sincos(Grain(pix) * 6.283, s, c);
            for (int i = 0; i < 6; i++)
            {
                float r = sqrt((i + 0.5) / 6) * 0.0016, t = i * 2.39996, x = cos(t) * r, y = sin(t) * r;
                l += step(m.z - 0.05 - r * 12, tex2Dlod(_SumoShade, float4(m.xy + float2(x * c - y * s, x * s + y * c), 0, 0)).r);
            }
            return l / 6;
        }

        Both Out(float3 c, float3 n, float id, float3 w)
        {
            Both o;
            o.ink = float4(c, 1);
            o.shape = float4(n.xy, id, Far(w));
            return o;
        }

        float3 Clay(float3 w, float light)
        {
            float2 p = w.xz;
            float R = _SumoRing.x, r = length(p), edge = R - r, cloud = Fbm(p * 0.55), fine = Fbm(p * 5);
            float3 c = lerp(float3(0.955, 0.850, 0.655), float3(0.880, 0.700, 0.460), smoothstep(0.30, 1.0, r / R + (cloud - 0.48) * 0.25));
            c *= 0.97 + 0.06 * fine;
            // Swept with a broom, round and round
            float sweep = sin(r * 21 + (Fbm(p * 0.42 + 7) - 0.48) * 16);
            c *= 1 - 0.11 * smoothstep(0.72, 0.94, sweep) * smoothstep(0.40, 0.56, Fbm(p * float2(1.1, 1.3) + 21));
            // Where they start
            float2 q = float2(abs(p.x) - 1.6, p.y);
            float brush = (Fbm(p * float2(3, 9)) - 0.48) * 0.05;
            c = lerp(c, Cream * 1.02, smoothstep(0.012, -0.012, max(abs(q.x) - 0.075 + brush, abs(q.y) - 0.70 + brush * 2)) * smoothstep(0.30, 0.42, Fbm(p * float2(9, 2.2) + 4)));
            // It cracks near the edge, further in as the round goes on, and glows red when there isn't much left
            float turn = atan2(p.x, p.y), reach = 0.35 + 1.1 * _SumoRing.z;
            float crack = min(abs(Fbm(float2(turn * 5.0929, r * 0.55)) - 0.48), abs(Fbm(p * 1.1 + 31) - 0.47) * 1.3);
            c = lerp(c, float3(0.42, 0.25, 0.19), smoothstep(0.016, 0.006, crack) * smoothstep(reach, reach * 0.4, edge) * 0.8);
            c = lerp(c, float3(0.86, 0.22, 0.13), _SumoRing.y * smoothstep(1.15, 0.1, edge + (cloud - 0.48) * 0.8) * 0.72);
            for (int i = 0; i < 2; i++)
            {
                float2 d = p - _SumoFeet[i].xy;
                float size = _SumoFeet[i].z, l = length(d) / size, firm = _SumoFeet[i].w, there = _SumoGuard[i].z, dry = Fbm(float2(atan2(d.x, d.y) * 2.5465, l * 9) + i * 5);
                // Their own colour round their feet, and all of it when they stand firm
                float wide = 0.045 + 0.02 * dry;
                float stroke = smoothstep(wide + 0.018, wide, abs(l - 0.80)) * smoothstep(0.24, 0.36, dry + firm);
                c = lerp(c, _SumoOwn[i].rgb, there * max(stroke * 0.92, firm * 0.62 * smoothstep(0.80, 0.77, l)));
                // The side they guard: a white stroke in front, edged with their colour
                float ahead = dot(d / max(length(d), 1e-3), _SumoGuard[i].xy), arc = smoothstep(0.560, 0.585, ahead);
                float band = abs(l - 1.18);
                c = lerp(c, _SumoOwn[i].rgb * 0.8, there * firm * arc * smoothstep(0.150, 0.135, band));
                c = lerp(c, Cream * 1.04, there * firm * smoothstep(0.585, 0.605, ahead) * smoothstep(0.095, 0.080, band));
                c *= 1 - 0.20 * there * smoothstep(0.75, 0.15, l);
            }
            return c * lerp(float3(0.60, 0.50, 0.60), 1, light);
        }

        /// Three strands twisted together, and tighter as the ring gets smaller.
        float3 Rope(float3 w, float3 n, float light)
        {
            float2 d = normalize(w.xz);
            float along = atan2(d.x, -d.y) * _SumoRing.x, over = atan2(n.y, dot(n.xz, d)), strand = frac(along * 1.55 + over * 0.36);
            float3 c = lerp(float3(0.985, 0.915, 0.690), float3(0.860, 0.720, 0.440), smoothstep(0.55, 0.95, strand));
            float hairs = Fbm(float2(along * 3 + over * 1.4, strand * 11));
            c *= 0.90 + 0.18 * smoothstep(0.40, 0.55, hairs);
            c = lerp(c, float3(0.93, 0.25, 0.15) * (0.75 + 0.35 * strand), _SumoRing.y * 0.9);
            c *= lerp(float3(0.66, 0.60, 0.70), 1, light);
            return lerp(c, Ink * 1.4, smoothstep(0.090, 0.055, min(strand, 1 - strand)) * 0.9);
        }

        Both frag(Way i)
        {
            clip(i.world.y - Water - 0.03);
            float3 n = normalize(i.facing);
            float kind = floor(i.color.a * 255 + 0.5);
            if (kind == 14 && dot(n, _SumoEye.xyz - i.world) < 0) n = -n; // paper has two sides
            float2 pix = i.pos.xy / _SumoSize.w;
            float wet = Fbm(pix / _SumoSize.z / 30 + i.made.xy * 2) - 0.48;
            float falls = dot(n, _SumoMoon.xyz), shade = Lit(i.world + n * 0.03, i.pos.xy);
            float light = smoothstep(0.02, 0.10, falls - 0.12 + wet * 0.20) * smoothstep(0.35, 0.65, shade);
            float3 c = i.color.rgb, w = i.world;
            float id = _Who.x + kind * 0.003;

            if (kind == 30) return Out(Clay(w, smoothstep(0.35, 0.65, shade)), mul((float3x3)_SumoLook, n), 0.500, w);
            if (kind == 18) return Out(Rope(w, n, light), mul((float3x3)_SumoLook, n) * 0.3, 0.520, w);
            if (kind == 31 || kind == 32)
            {
                // The sides of the ring: cut with a chisel, and lost in the blue of the lake further down
                float turn = atan2(w.x, w.z) * 5.0929;
                float cut = Fbm(float2(turn * 2, w.y * 0.35)), seam = Fbm(float2(turn * 0.6, w.y * 1.6 + 9));
                c = lerp(float3(0.36, 0.22, 0.23), float3(0.68, 0.45, 0.30), light) * (0.90 + 0.25 * seam);
                c = lerp(c, c * 0.52, smoothstep(0.56, 0.62, cut));
                c = lerp(c, float3(0.10, 0.17, 0.31), smoothstep(-2.4, -6.4, w.y + wet * 1.5) * 0.72);
                return Out(c, mul((float3x3)_SumoLook, n) * 0.6, 0.510, w);
            }

            float open = smoothstep(0.15, 0.80, i.more.x + wet * 0.3);
            if (kind == 13)
            {
                // Paper with a light in it. more: how tall it is, and where its middle is
                float up = (i.made.y - i.more.w) / max(i.more.z, 0.1), rib = abs(frac(up * 8) - 0.5);
                c = lerp(lerp(c, float3(1.0, 0.95, 0.72), 0.75), c * 0.92, smoothstep(0.12, 0.52, abs(up) + wet * 0.2));
                c = lerp(c, c * 0.66, smoothstep(0.10, 0.04, rib) * 0.8);
                return Out(c, mul((float3x3)_SumoLook, n) * 0.5, id, w);
            }
            if (_Who.z > 0.5)
            {
                // The two of them, and the rice: bright, with one flat shade
                float3 dark = kind == 0 ? float3(0.80, 0.62, 0.60) : kind == 3 ? float3(0.58, 0.52, 0.66) : kind == 19 ? float3(0.78, 0.80, 0.90) : float3(0.66, 0.60, 0.72);
                if (kind == 5) light = open = 1;
                if (kind == 7 || kind == 2) dark = 0.75;
                if (kind == 2) c = lerp(c, float3(0.30, 0.33, 0.45), smoothstep(0.60, 0.74, falls + wet * 0.4) * 0.8); // hair with oil in it
                if (kind == 0) c = lerp(c, c * float3(0.93, 0.80, 0.76), smoothstep(0.75, 0.35, open)); // a blush where skin meets skin
                c *= lerp(dark, 1, light) * lerp(0.86, 1, open);
                if (kind == 3) c *= 0.94 + 0.12 * step(0.5, frac(i.made.y * 22)); // woven
                return Out(c, mul((float3x3)_SumoLook, n), id, w);
            }

            // All the rest is out in the night
            if (kind == 10) c *= 0.80 + 0.35 * Fbm(float2(i.made.x + i.made.z, i.made.y * 0.3) * 9);
            if (kind == 16) c = lerp(c, c * 0.55, smoothstep(0.50, 0.58, Fbm(float2(i.made.x * 7, i.made.y * 3 + i.made.z * 7)))); // needles
            if (kind == 15) c = lerp(c, c * 0.62, smoothstep(0.54, 0.60, Fbm(float2(i.made.x + i.made.z * 0.6, i.made.y * 2.2) * 2.4)));
            float3 night = lerp(float3(0.40, 0.45, 0.70), float3(0.74, 0.80, 0.98), light);
            if (kind == 11) night = lerp(float3(0.52, 0.42, 0.60), float3(0.94, 0.86, 0.92), light); // the gate keeps its red
            float glow = i.warm * 1.7;
            glow = floor(glow * 3 + 0.5 + wet) / 3;
            c = c * night * lerp(0.75, 1, open) + c * float3(1.0, 0.66, 0.30) * min(glow, 1.0) * 0.85;
            c = lerp(c, float3(0.17, 0.30, 0.47), smoothstep(24, 62, Far(w)) * 0.55);
            return Out(c, mul((float3x3)_SumoLook, n), id, w);
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertBody
            #pragma fragment frag
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertStill
            #pragma fragment frag
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertRound
            #pragma fragment frag
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertBodyDark
            #pragma fragment fragDark
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertRoundDark
            #pragma fragment fragDark
            ENDCG
        }
    }
}
