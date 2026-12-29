// Post Haste, first of three: the masters, their posts and the lake, as ink that is laid on by a brush, and next to it which way
// everything faces, whose it is and how far away, for the outlines. PostsPaint.shader makes the picture of it.
Shader "Hidden/Posts/Body"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "PostsInk.cginc"

        float4 _Bones[57];  // three rows for each of the 19 bones
        float4 _Who;        // x: whose it is, for the outlines; y: 1 while it hurts
        float4 _Lit;        // how brightly left arm, right arm, left leg and right leg light up
        float4 _Hooks;      // the same, but once for jade and twice for plum
        float4x4 _PostsPicture, _PostsSunPicture, _PostsMap;
        sampler2D_float _PostsShade;
        float4 _PostsSun;   // towards the light
        float4 _PostsAhead; // which way the eye looks
        float4 _Stakes[10]; // the posts: x and z, how far up they go, how thick
        float4 _Men[2];     // the same for the masters; negative: one in white
        float4 _Rings[4];   // on the water: x and z, how far they have got (0 to 1), how strong

        struct Skinned { float4 at : POSITION; float3 facing : NORMAL; float4 color : COLOR; float4 more : TEXCOORD0; float4 bone : TEXCOORD1; float4 much : TEXCOORD2; };
        struct Still { float4 at : POSITION; float3 facing : NORMAL; float4 color : COLOR; float4 more : TEXCOORD0; };
        struct Way { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 facing : TEXCOORD1; float3 made : TEXCOORD2; float4 more : TEXCOORD3; float2 lit : TEXCOORD4; float4 color : COLOR; };
        struct Dark { float4 pos : SV_POSITION; float far : TEXCOORD0; };
        struct Both { float4 ink : SV_Target0; float4 shape : SV_Target1; };

        /// How far away, for the outlines and for whatever flies about.
        float Far(float3 w) { return dot(w - _PostsEye.xyz, _PostsAhead.xyz); }

        void Bend(Skinned v, out float3 at, out float3 facing)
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

        /// Two faces in one: 1 is only there while they are well, 2 only while it hurts.
        bool Gone(float face) { return face > 1.5 ? _Who.y < 0.5 : face > 0.5 && _Who.y > 0.5; }

        /// How much of that there is here, and what colour (see _Hooks). The bones of the four: 5 to 7, 8 to 10, 11 to 13, 14 to 16.
        float2 Lights(Skinned v)
        {
            float2 l = 0;
            for (int i = 0; i < 4; i++)
            {
                float4 limb = step(abs(v.bone[i] - float4(6, 9, 12, 15)), 1.25) * v.much[i];
                l += float2(dot(limb, _Lit), dot(limb, _Hooks));
            }
            return l;
        }

        Way vertBody(Skinned v)
        {
            Way o;
            Bend(v, o.world, o.facing);
            o.lit = Lights(v);
            o.made = v.at.xyz; o.more = v.more; o.color = v.color;
            o.pos = mul(_PostsPicture, float4(o.world, 1));
            if (Gone(v.more.y)) o.pos = float4(9, 9, 9, 1);
            return o;
        }

        Way vertStill(Still v)
        {
            Way o;
            o.world = o.made = v.at.xyz; o.lit = 0; o.facing = v.facing; o.more = v.more; o.color = v.color;
            o.pos = mul(_PostsPicture, float4(v.at.xyz, 1));
            return o;
        }

        Dark vertBodyDark(Skinned v)
        {
            Dark o;
            float3 at, facing;
            Bend(v, at, facing);
            o.pos = mul(_PostsSunPicture, float4(at, 1));
            o.far = mul(_PostsMap, float4(at, 1)).z;
            return o;
        }

        Dark vertStillDark(Still v)
        {
            Dark o;
            o.pos = mul(_PostsSunPicture, float4(v.at.xyz, 1));
            o.far = mul(_PostsMap, float4(v.at.xyz, 1)).z;
            return o;
        }

        float4 fragDark(Dark i) : SV_Target { return i.far; }

        /// How much of the light gets there.
        float Lit(float3 at, float2 pix)
        {
            float3 m = mul(_PostsMap, float4(at, 1)).xyz;
            if (m.x < 0.002 || m.y < 0.002 || m.x > 0.998 || m.y > 0.998) return 1;
            float s, c, l = 0;
            sincos(Grain(pix) * 6.283, s, c);
            for (int i = 0; i < 8; i++)
            {
                float r = sqrt((i + 0.5) / 8) * 0.0042, t = i * 2.39996, x = cos(t) * r, y = sin(t) * r;
                l += step(m.z - 0.028 - r * 4, tex2Dlod(_PostsShade, float4(m.xy + float2(x * c - y * s, x * s + y * c), 0, 0)).r);
            }
            return l / 8;
        }

        Both Out(float3 c, float3 n, float id, float far)
        {
            Both o;
            o.ink = float4(c, 1);
            o.shape = float4(n.xy, id, far);
            return o;
        }

        static const float3 Black = float3(0.075, 0.08, 0.10);

        Both frag(Way i)
        {
            float3 n = normalize(i.facing);
            float kind = floor(i.color.a * 255 + 0.5), lum = dot(i.color.rgb, float3(0.3, 0.59, 0.11)), dark = 1 - lum;
            float2 pix = i.pos.xy / _PostsSize.w; // of the picture that is shown
            float light = (dot(n, _PostsSun.xyz) * 0.5 + 0.5) * lerp(0.62, 1, Lit(i.world + n * 0.014, i.pos.xy)) * lerp(0.70, 1, i.more.x);
            float wet = Fbm(pix / _PostsSize.z / 38 + i.made.xy * 2);
            float side = smoothstep(0.35, 0.65, abs(n.x));
            float cloth = lerp(Fbm(i.made.xy * float2(26, 5) + i.made.z * 3), Fbm(i.made.zy * float2(26, 5) + i.made.x * 3), side);
            float a;
            if (dark > 0.6)
            {
                // A loaded brush, that runs dry where the light falls
                float hair = lerp(Fbm(i.made.xy * float2(60, 7) + 5), Fbm(i.made.zy * float2(60, 7) + 5), side);
                a = 0.86 + 0.14 * smoothstep(0.8, 0.3, light) - 0.62 * smoothstep(0.58, 0.84, light + (cloth - 0.48) * 0.8 + (wet - 0.48) * 0.25) * smoothstep(0.30, 0.52, hair + 0.05);
            }
            else a = dark * 0.42 + (0.34 * smoothstep(0.60, 0.44, light + (wet - 0.48) * 0.32) + 0.40 * smoothstep(0.42, 0.24, light + (wet - 0.48) * 0.2)) * 0.66 + 0.34 * smoothstep(0.62, 0.20, i.more.x + (cloth - 0.48) * 0.5);

            if (kind == 2) a = lerp(a, dark > 0.5 ? 0.92 : 0.10 + 0.45 * smoothstep(0.45, 0.62, cloth), 0.75); // hair
            if (kind == 5) a = 0.02; // the white of an eye
            if (kind == 7) a = 1; // the black of one, and the lines of a face
            if (kind == 9)
            {
                // Wood, that gets lost in the mist over the water
                float grain = Fbm(float2(atan2(n.x, n.z) * 2.4, i.world.y * 1.1 + i.more.z));
                a = n.y > 0.7 ? 0.16 + 0.5 * smoothstep(0.42, 0.62, Fbm(float2(length(i.more.zw) * 60 + wet * 5, 3))) + (light < 0.5 ? 0.3 : 0) : 0.34 + 0.60 * smoothstep(0.62, 0.30, light * 0.8 + (grain - 0.48) * 1.3);
                a *= smoothstep(_PostsLake - 0.1, _PostsLake + 1.7, i.world.y + (wet - 0.48) * 1.4);
            }
            float3 c = lerp(1, Black, saturate(a));
            if (kind == 8) c = lerp(1, i.color.r > i.color.b ? float3(0.80, 0.11, 0.07) : float3(0.08, 0.24, 0.56), 0.70 + 0.42 * smoothstep(0.8, 0.3, light + (wet - 0.48) * 0.4)); // the only colours there are
            if (kind == 0) c = lerp(c, float3(0.93, 0.80, 0.70), 0.38); // skin
            float what = i.lit.y / max(i.lit.x, 1e-4);
            float3 next = lerp(lerp(float3(1.0, 0.72, 0.12), float3(0.08, 0.80, 0.54), saturate(what)), float3(0.74, 0.26, 0.82), saturate(what - 1));
            c = lerp(c, next * (0.70 + 0.45 * light), saturate(i.lit.x) * 0.85); // this is what comes next: gold, jade for what a duck gets under, and plum for an uppercut
            float3 seen = mul((float3x3)_PostsLook, n);
            return Out(c, seen, kind == 5 ? 0 : _Who.x + kind * 0.02, Far(i.world));
        }

        /// How dark the water is from one thing above it: a post or a master (x and z, how far up it goes, how thick).
        float Mirrored(float4 k, float strong, float3 at, float3 way, float shaky)
        {
            float2 q = k.xy - at.xz;
            float along = dot(q, way.xz) / max(dot(way.xz, way.xz), 1e-4);
            float off = length(q - way.xz * along + shaky * 0.16), y = at.y + way.y * along, r = abs(k.w);
            return along > 0 ? strong * smoothstep(r + 0.03, r - 0.03, off) * smoothstep(k.z + 0.12, k.z - 0.12, y + shaky * 0.8) : 0;
        }

        /// How dark it is from all of them. Two loops: Direct3D reads both sides of a ?:, and so past the end of an array.
        float Mirror(float3 at, float3 way, float shaky)
        {
            float s = 0;
            for (int i = 0; i < 10; i++) s = max(s, Mirrored(_Stakes[i], 0.62, at, way, shaky));
            for (int m = 0; m < 2; m++) s = max(s, Mirrored(_Men[m], _Men[m].w > 0 ? 0.50 : 0.16, at, way, shaky));
            return s;
        }

        Both fragLake(Way i)
        {
            float3 w = i.world, v = w - _PostsEye.xyz;
            float d = length(v);
            v /= d;
            // Long strokes across, wherever one looks from
            float2 a = normalize(_PostsAhead.xz), p = float2(w.x * a.y - w.z * a.x, w.x * a.x + w.z * a.y);
            float2 q = p * float2(0.45, 3.4);
            float s = smoothstep(0.58, 0.72, Fbm(q + float2(_PostsTime * 0.05, 0))) * smoothstep(3, 9, d) * 0.34;
            float shaky = Fbm(p * float2(1.3, 7) + float2(_PostsTime * 0.35, 0)) - 0.48;
            s = max(s, Mirror(w, float3(v.x, -v.y, v.z), shaky) * (0.72 + 0.9 * (Fbm(p * float2(2, 16)) - 0.35)));
            for (int m = 0; m < 2; m++)
            {
                // Around the posts it never is quite still
                float2 e = w.xz - _Men[m].xy; float r = length(e);
                float ring = smoothstep(0.70, 0.98, sin(r * 15 - _PostsTime * 2.4 + Fbm(e * 1.5) * 5)) * smoothstep(2, 0.3, r) * 0.5 * smoothstep(0.38, 0.6, Fbm(e * 1.7 + 3));
                s = max(s, ring);
            }
            for (int k = 0; k < 4; k++)
            {
                float2 e = w.xz - _Rings[k].xy; float r = length(e) + (Fbm(e * 1.4 + k) - 0.48) * 0.12, u = _Rings[k].z;
                s = max(s, _Rings[k].w * (1 - u) * (smoothstep(0.12, 0.02, abs(r - u * 3.2)) + 0.6 * smoothstep(0.08, 0.01, abs(r - u * 2.1))));
            }
            s *= smoothstep(26, 8, d);
            // Far out it is the same mist as the hills stand in
            Both o = Out(lerp(1, Black, saturate(s)), float3(0, 1, 0), 0.9, Far(w));
            o.ink *= smoothstep(24, 7, d);
            return o;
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
            #pragma vertex vertStill
            #pragma fragment fragLake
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
            #pragma vertex vertStillDark
            #pragma fragment fragDark
            ENDCG
        }
    }
}
