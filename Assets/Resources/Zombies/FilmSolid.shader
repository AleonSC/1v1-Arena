// Zombie Survival's intro: everything solid in it. Look() is Grit.cginc for this film: the same weathering, but wetter, with bricks, and all of its
// light worked out here, so that a street can have more lamps than Unity would give it. Everything is drawn many at a time, from a list.
Shader "Hidden/ZombieFilmSolid"
{
    CGINCLUDE
        #include "Film.cginc"
        struct Corner { float3 at : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float2 kind : TEXCOORD0; };
        struct Seen
        {
            float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 local : TEXCOORD2; float3 flatNormal : TEXCOORD3;
            float4 colour : TEXCOORD4; nointerpolation float4 tint : TEXCOORD5; nointerpolation float4 fx : TEXCOORD6; float2 kind : TEXCOORD7;
        };
        struct Shape { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 now : TEXCOORD2; float4 was : TEXCOORD3; nointerpolation float4 fx : TEXCOORD4; };

        float3 Turned(float4 a, float4 b, float4 c, float3 v)
        {
            float3 x = float3(a.x, b.x, c.x), y = float3(a.y, b.y, c.y), z = float3(a.z, b.z, c.z);
            return (cross(y, z) * v.x + cross(z, x) * v.y + cross(x, y) * v.z) * sign(dot(cross(x, y), z));
        }

        /// The backs of things aren't there: there are holes in walls to look through. Told from the shape itself, because pictures may be drawn upside down.
        void Backs(float3 world, float3 normal)
        {
            float3 flat = cross(ddx(world), ddy(world)), to = _ZFilmEye.xyz - world;
            clip(dot(flat, normal) * dot(flat, to) < 0.0 ? -1.0 : 1.0);
        }
        /// What can't all be made out yet is only partly drawn.
        void Hidden(float2 p, float hidden) { clip(hidden > 0.001 && 1.0 - hidden < Speckle(p) * 0.98 + 0.01 ? -1.0 : 1.0); }
    ENDCG

    SubShader
    {
        Cull Off

        Pass // 0: what there is
        {
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            Seen vert(Corner v, uint id : SV_InstanceID)
            {
                float n = Which(id); float4 a = Dot(n), b = Dot(n + 1.0), c = Dot(n + 2.0), p = float4(v.at, 1.0);
                Seen o; o.world = float3(dot(a, p), dot(b, p), dot(c, p)); o.pos = mul(_ZFilmSee, float4(o.world, 1.0));
                o.tint = Dot(n + 6.0); o.tint.rgb = pow(max(o.tint.rgb, 0.0), 2.2); o.fx = Dot(n + 7.0);
                o.normal = Turned(a, b, c, v.normal); o.flatNormal = v.normal;
                o.local = v.at * float3(length(float3(a.x, b.x, c.x)), length(float3(a.y, b.y, c.y)), length(float3(a.z, b.z, c.z))) + o.fx.w * float3(7.3, 3.1, 5.7);
                o.colour = float4(pow(max(v.colour.rgb, 0.0), 2.2), v.colour.a); o.kind = v.kind;
                return o;
            }

            float3 C(float r, float g, float b) { return pow(float3(r, g, b), 2.2); }
            float4 Noise(float3 p, float3 n) { float3 w = n * n; w *= w; w /= w.x + w.y + w.z + 1e-4; return tex2D(_GritTex, p.zy) * w.x + tex2D(_GritTex, p.xz) * w.y + tex2D(_GritTex, p.xy) * w.z; }

            struct Skin { float3 albedo, glow; float smooth_, metal, height, shine; };
            Skin Look(Seen i)
            {
                float3 p = i.local, n = normalize(i.flatNormal); float2 kind = i.kind; float4 fx = i.fx; float wet = _ZFilmAir.y;
                float4 a = Noise(p * 1.3, n), b = Noise(p * 0.21 + 0.37, n); int k = (int)(kind.x + 0.5);
                Skin s; s.albedo = i.colour.rgb * lerp(1.0, i.tint.rgb, i.colour.a); s.smooth_ = 0.25; s.metal = 0.0; s.shine = 0.4; s.height = a.r * 0.004; s.glow = 0.0;
                if (k == 0) s.albedo *= 0.8 + 0.4 * a.r;
                else if (k == 1) { float weave = Noise(p * 6.0, n).a; s.albedo *= 0.78 + 0.3 * weave + 0.24 * (a.r - 0.5); s.albedo = lerp(s.albedo, s.albedo * C(0.5, 0.42, 0.33), 0.85 * smoothstep(0.42, 0.72, a.g)); s.smooth_ = 0.08; s.shine = 0.1; s.height = weave * 0.0015 + a.g * 0.03; }
                else if (k == 2) { float vein = 1.0 - smoothstep(0.02, 0.14, a.b); s.albedo *= 0.62 + 0.75 * a.g; s.albedo = lerp(s.albedo, s.albedo * C(0.55, 0.35, 0.5), vein * 0.6); s.smooth_ = 0.3 + 0.2 * a.r; s.shine = 0.35; s.height = a.g * 0.014 + a.r * 0.004; }
                else if (k == 3) { s.albedo *= 0.45 + a.g; float lies = n.y > 0.97 ? 1.0 : 0.0; s.smooth_ = 0.82; s.shine = lerp(1.0, 0.35, lies); s.height = (a.g * 0.03 + a.r * 0.008) * lerp(1.0, 0.12, lies); }
                else if (k == 4) { s.albedo *= 0.7 + 0.6 * a.a; s.metal = 0.75; s.smooth_ = 0.42 + 0.25 * a.r; s.height = a.a * 0.001; s.shine = 0.8; }
                else if (k == 5)
                {
                    float rust = smoothstep(0.53, 0.62, a.g * 0.55 + b.g * 0.35 + a.r * 0.15); float3 iron = lerp(C(0.24, 0.1, 0.05), C(0.42, 0.2, 0.09), a.r);
                    s.albedo = lerp(s.albedo * (0.82 + 0.3 * a.r), iron, rust); s.smooth_ = lerp(0.58, 0.12, rust); s.shine = lerp(0.9, 0.05, rust); s.height = rust * -0.002 + a.r * 0.002 * rust;
                }
                else if (k == 6) { s.albedo *= 0.5 + 0.9 * a.a; s.albedo *= 0.85 + 0.35 * a.g; s.smooth_ = 0.14; s.shine = 0.15; s.height = a.a * 0.012; }
                else if (k == 7 || k == 14)
                {
                    float streak = tex2D(_GritTex, float2((p.x + p.z) * 0.45, p.y * 0.05)).g * (1.0 - abs(n.y)), crack = 1.0 - smoothstep(0.0, 0.06, b.b);
                    s.albedo *= 0.72 + 0.3 * a.r + 0.3 * b.g; s.albedo *= 1.0 - 0.38 * smoothstep(0.5, 0.78, streak); s.albedo *= 1.0 - 0.6 * crack * (k == 7 ? 1.0 : 0.3);
                    s.smooth_ = 0.1 + 0.15 * smoothstep(0.5, 0.75, streak); s.shine = 0.15; s.height = a.r * 0.006 - crack * 0.02;
                    if (k == 14 && abs(n.y) < 0.5) // bricks
                    {
                        float2 q = float2(abs(n.x) > 0.5 ? p.z : p.x, p.y) / float2(0.23, 0.077), w = fwidth(q); float row = floor(q.y); q.x += 0.5 * (row - 2.0 * floor(row * 0.5)); float2 f = frac(q);
                        float2 e = smoothstep(0.0, float2(0.035, 0.1) + w, f) * smoothstep(0.0, float2(0.035, 0.1) + w, 1.0 - f); float joint = lerp(1.0 - e.x * e.y, 0.22, saturate(max(w.x, w.y) * 1.2));
                        float own = frac(sin(dot(floor(q), float2(12.99, 78.23))) * 43758.5); s.albedo *= lerp(1.0, 0.65 + 0.7 * own, 1.0 - saturate(w.y)); s.albedo = lerp(s.albedo, C(0.33, 0.31, 0.29) * (0.6 + 0.6 * a.r), joint * 0.8); s.height -= joint * 0.008;
                    }
                }
                else if (k == 8)
                {
                    float crack = 1.0 - smoothstep(0.0, 0.05, b.b + (a.r - 0.5) * 0.1), g = tex2D(_GritTex, p.xz * 0.085 + 0.2).g, pool = smoothstep(0.55 - wet, 0.6 - wet, g + (a.r - 0.5) * 0.04), damp = smoothstep(0.42 - wet * 2.0, 0.6 - wet, g), grain = tex2D(_GritTex, p.xz * 5.0).r;
                    s.albedo *= 0.55 + 0.9 * grain; s.albedo *= (0.8 + 0.4 * b.r) * (1.0 - 0.65 * crack); s.albedo *= 1.0 - 0.45 * damp - 0.3 * pool;
                    s.smooth_ = lerp(lerp(0.22, 0.6, damp), 0.92, pool); s.shine = lerp(lerp(0.2, 0.7, damp), 1.6, pool); s.height = lerp(grain * 0.006 - crack * 0.012, 0.0, pool);
                }
                else if (k == 9)
                {
                    float grass = smoothstep(0.4, 0.6, b.g * 0.7 + a.g * 0.35); float3 dirt = C(0.2, 0.16, 0.12) * (0.55 + 0.9 * a.r); float blades = tex2D(_GritTex, p.xz * 4.3).r * 0.6 + tex2D(_GritTex, p.zx * float2(1.9, 7.0) + p.y).a * 0.4;
                    s.albedo = lerp(dirt, s.albedo * (0.3 + 1.4 * blades), grass); float mud = smoothstep(0.5, 0.68, tex2D(_GritTex, p.zx * 0.17 + 0.6).g) * (1.0 - grass);
                    s.smooth_ = 0.06 + 0.42 * mud; s.shine = 0.1 + 0.6 * mud; s.height = (lerp(a.r, blades, grass) * 0.013 + a.g * 0.05) * (1.0 - 0.8 * mud);
                }
                else if (k == 10) { float crack = 1.0 - smoothstep(0.0, 0.03, a.b); s.albedo += crack * 0.12; s.smooth_ = 0.94; s.shine = 1.6; s.height = 0.0; }
                else if (k == 13) { s.albedo *= 0.7 + 0.6 * a.r; s.smooth_ = 0.12; s.shine = 0.1; s.height = 0.0; }
                s.glow = s.albedo * kind.y * (k == 13 ? 0.0 : 1.0);
                float soaked = a.g + 0.35 * b.g + (a.r - 0.5) * 0.2, blood = smoothstep(0.0, 0.1, fx.z) * smoothstep(1.16 - 0.65 * fx.z, 1.3 - 0.65 * fx.z, soaked);
                s.albedo = lerp(s.albedo, C(0.17, 0.012, 0.01) * (0.6 + 0.8 * a.r), blood * 0.9); s.smooth_ = lerp(s.smooth_, 0.62, blood); s.shine = lerp(s.shine, 0.5, blood); s.glow *= 1.0 - blood;
                return s;
            }

            float3 Bump(float3 at, float3 n, float h)
            {
                float3 dx = ddx(at), dy = ddy(at), r1 = cross(dy, n), r2 = cross(n, dx); float det = dot(dx, r1), fade = saturate(1.4 - length(fwidth(at)) * 14.0);
                return normalize(abs(det) * n - (det < 0.0 ? -1.0 : 1.0) * (ddx(h) * r1 + ddy(h) * r2) * fade + n * 1e-9);
            }

            float4 frag(Seen i) : SV_Target
            {
                Hidden(i.pos.xy, i.fx.y); Backs(i.world, i.normal);
                float3 fog = _ZFilmFog.rgb, sky = _ZFilmSky.rgb, below = _ZFilmBelow.rgb; float thick = _ZFilmFog.a; float2 kind = i.kind;
                float3 to = _ZFilmEye.xyz - i.world; float far = length(to); float3 v = to / far; float clear = exp(-thick * thick * far * far);
                Skin s = Look(i);
                float3 g = normalize(i.normal), n = Bump(i.world, g, s.height);
                if (kind.x > 10.5 && kind.x < 12.5) // it shines by itself, or it's a window far away
                {
                    float3 shone = i.colour.rgb * lerp(1.0, i.tint.rgb, i.colour.a) * max(kind.y, 1.0);
                    return float4(kind.x < 11.5 ? lerp(fog, shone * 2.0, sqrt(clear)) : shone * sky * 14.0, 1.0);
                }
                float3 spec = lerp(0.04, s.albedo, s.metal), diff = s.albedo * (1.0 - s.metal) * 0.96; float rough = max((1.0 - s.smooth_) * (1.0 - s.smooth_), 0.012), nv = abs(dot(n, v)) + 1e-4;
                float up = reflect(-v, n).y, grazing = pow(1.0 - saturate(dot(n, v)), 4.0);
                float3 seen = lerp(lerp(sky * 1.3, fog * 1.1, saturate(1.0 - abs(up) * 5.0)), below, saturate(-up * 4.0)) * s.shine * (1.0 - 0.6 * rough);
                float3 c = diff * lerp(below, sky, n.y * 0.5 + 0.5) + seen * lerp(spec, max(s.smooth_, 0.04), grazing) + s.glow;
                int lamps = (int)(_ZFilmLamps.x + 0.5); float skin = kind.x > 1.5 && kind.x < 2.5 ? 0.25 : 0.0;
                [loop] for (int k = 0; k <= lamps; k++)
                {
                    float3 l, power;
                    if (k == lamps) { l = normalize(float3(-0.45, 0.8, -0.35)); power = _ZFilmMoon.rgb; if (power.b < 0.001) break; }
                    else
                    {
                        float3 d = _ZFilmLampAt[k].xyz - i.world; float r = length(d), reach = _ZFilmLampAt[k].w; if (r > reach) continue;
                        l = d / r; float x = r / reach; x = 1.0 - x * x * x * x; float much = Cone(k, l) * x * x / (r * r + 0.06); if (much < 0.0002 || (dot(g, l) < -0.15 && dot(n, l) <= 0.0)) continue;
                        if (_ZFilmLampMore[k].y > -0.5)
                        {
                            float3 q = OnSheet(k, i.world + g * (0.02 + 0.004 * r), 0.0004); float e = 1.3 * _ZFilmLamps.z;
                            much *= 0.2 * (Reached(k, q) + Reached(k, q + float3(-e, e, 0)) + Reached(k, q + float3(-e, -e, 0)) + Reached(k, q + float3(e, e, 0)) + Reached(k, q + float3(e, -e, 0))); if (much < 0.0002) continue;
                        }
                        power = _ZFilmLampColour[k].rgb * much;
                    }
                    float nl = saturate(dot(n, l)); float3 h = normalize(l + v); float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), a2 = rough * rough, dd = nh * nh * (a2 - 1.0) + 1.0;
                    float shine = a2 / (dd * dd) * 0.25 / max(lerp(2.0 * nl * nv, nl + nv, rough) * 0.5, 0.02) * 0.5; float3 fr = spec + (1.0 - spec) * pow(1.0 - lh, 5.0);
                    c += power * (diff * nl + diff * float3(1.0, 0.45, 0.35) * saturate((dot(n, l) + 0.25) / 1.25) * skin + min(fr * shine, 12.0) * nl); // light bleeds through skin
                }
                if (kind.x < 3.5) { float edge = 1.0 - saturate(dot(n, v)); c += edge * edge * edge * (0.35 + 0.65 * saturate(n.y + 0.3)) * sky * 0.8; }
                return float4(lerp(fog, min(c, 9.0), clear * (1.0 - i.fx.y)), 1.0);
            }
            ENDCG
        }

        Pass // 1: how it moves, and 1 / how far away it is
        {
            ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Shape vert(Corner v, uint id : SV_InstanceID)
            {
                float n = Which(id); float4 a = Dot(n), b = Dot(n + 1.0), c = Dot(n + 2.0), p = float4(v.at, 1.0);
                Shape o; o.world = float3(dot(a, p), dot(b, p), dot(c, p)); o.normal = Turned(a, b, c, v.normal); o.pos = mul(_ZFilmSee, float4(o.world, 1.0)); o.fx = Dot(n + 7.0);
                float3 d = o.world - _ZFilmEye.xyz; float z = dot(d, _ZFilmAhead.xyz); o.now = float4(dot(d, _ZFilmRight.xyz) / _ZFilmLens.x, dot(d, _ZFilmUp.xyz) / _ZFilmLens.y, 0.0, z);
                o.was = mul(_ZFilmWas, float4(dot(Dot(n + 3.0), p), dot(Dot(n + 4.0), p), dot(Dot(n + 5.0), p), 1.0));
                return o;
            }
            float4 frag(Shape i) : SV_Target
            {
                Hidden(i.pos.xy, i.fx.y); Backs(i.world, i.normal);
                return float4((i.now.xy / i.now.w - i.was.xy / i.was.w) * 0.5, 1.0 / max(i.now.w, 0.01), 1.0);
            }
            ENDCG
        }

        Pass // 2: what is in a lamp's way
        {
            ZWrite On ZTest LEqual ColorMask 0 Offset 1.5, 2
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            struct Shadow { float4 pos : SV_POSITION; };
            struct Place { float3 at : POSITION; };
            Shadow vert(Place v, uint id : SV_InstanceID)
            {
                float n = Which(id); float4 p = float4(v.at, 1.0);
                Shadow o; o.pos = mul(_ZFilmSee, float4(dot(Dot(n), p), dot(Dot(n + 1.0), p), dot(Dot(n + 2.0), p), 1.0)); return o;
            }
            float4 frag(Shadow i) : SV_Target { return 0.0; }
            ENDCG
        }

        Pass // 3: the sky, before anything else
        {
            ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Full vert(float3 v : POSITION) { return Filled(v); }
            float4 frag(Full i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0; float3 d = normalize(_ZFilmAhead.xyz + _ZFilmRight.xyz * q.x * _ZFilmLens.x + _ZFilmUp.xyz * q.y * _ZFilmLens.y), sky = _ZFilmSky.rgb; float t = _ZFilmSize.z;
                float h = max(d.y, 0.0); float2 at = d.xz / (h + 0.12); float cloud = tex2D(_GritTex, at * 0.045 + t * 0.0006).g * 0.65 + tex2D(_GritTex, at * 0.12 - t * 0.0009).g * 0.35;
                float3 c = lerp(sky * float3(2.6, 2.0, 1.7), sky * 1.1, sqrt(h)) * (0.55 + 1.2 * smoothstep(0.35, 0.75, cloud));
                return float4(lerp(_ZFilmFog.rgb, c, _ZFilmSky.a), 1.0);
            }
            ENDCG
        }

        Pass // 4: how the sky moves
        {
            ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Full vert(float3 v : POSITION) { return Filled(v); }
            float4 frag(Full i) : SV_Target
            {
                float2 q = i.uv * 2.0 - 1.0; float3 d = _ZFilmAhead.xyz + _ZFilmRight.xyz * q.x * _ZFilmLens.x + _ZFilmUp.xyz * q.y * _ZFilmLens.y;
                float z = max(dot(d, _ZFilmAhead0.xyz), 0.01);
                return float4((q - float2(dot(d, _ZFilmRight0.xyz), dot(d, _ZFilmUp0.xyz)) / z / _ZFilmLens.zw) * 0.5, 0.0, 1.0);
            }
            ENDCG
        }
    }
}
