// Whatever else stands in the ground of Loose Ball, and the ball. Its corners say what it is made of (alpha): 0 matt, 1 steel, 2 a lamp, 3 what lights up
// along the side, 4 the crowd, 5 a net, 6 stone, 7 the ball, 8 an eye, 9 something dark, 10 a mouth, 11 the lamps of the big sign, 12 the sky.
Shader "Arena/Giants Place"
{
    Properties { _Own ("The ball's colour", Vector) = (0, 0, 0, 0) _Sign ("What the sign shows", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "DisableBatching" = "True" }

        CGINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"
        #include "GiantsAir.cginc"
        struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 more : TEXCOORD0; };

        /// The crowd: each jumps when they feel like it, and higher the louder it is. More: when, how high, and which way an arm waves.
        float3 Placed(appdata v)
        {
            float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
            if (floor(v.color.a * 255.0 + 0.5) == 4.0)
            {
                float t = _GiantsSun.w, loud = saturate(_GiantsHue.w), own = v.more.x;
                float jump = abs(sin(t * (3.4 + 0.12 * own) + own * 2.7 + p.x * 0.05)), sway = sin(t * 1.1 + own * 1.9);
                p.y += (0.10 + 1.15 * loud) * v.more.y * jump * jump;
                p.x += (0.12 * sway + v.more.z * (0.25 + 0.55 * loud) * sin(t * (4.0 + 0.2 * own) + own)) * step(0.0, v.more.y);
            }
            return p;
        }
        ENDCG

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "AutoLight.cginc"

            float4 _Own;
            sampler2D _Sign;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float3 at : TEXCOORD3; float4 more : TEXCOORD4; SHADOW_COORDS(5) };

            v2f vert(appdata v)
            {
                v2f o;
                o.at = v.vertex.xyz; o.world = Placed(v); o.normal = UnityObjectToWorldNormal(v.normal); o.color = v.color; o.more = v.more;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Twelve patches in their colour, twenty white ones, and the seams between them.
            float3 Leather(float3 d, float3 own, out float seam)
            {
                const float g = 0.52573, h = 0.85065, a = 0.57735, b = 0.35682, c = 0.93417;
                float five = -1.0, most = -1.0, next = -1.0;
                float3 q = abs(d);
                // By what is mirrored, a few of them are enough
                float v[7];
                v[0] = dot(q, float3(0, g, h)); v[1] = dot(q, float3(g, h, 0)); v[2] = dot(q, float3(h, 0, g));
                v[3] = dot(q, float3(a, a, a)); v[4] = dot(q, float3(0, c, b)); v[5] = dot(q, float3(c, b, 0)); v[6] = dot(q, float3(b, 0, c));
                for (int i = 0; i < 7; i++) v[i] = v[i] + (i < 3 ? -0.0115 : 0.0);
                for (int k = 0; k < 7; k++) { if (v[k] > most) { next = most; most = v[k]; five = k < 3 ? 1.0 : 0.0; } else if (v[k] > next) next = v[k]; }
                // Its mirrored neighbours, across a plane it lies near
                next = max(next, max(dot(float3(-q.x, q.y, q.z), float3(g, h, 0)) - 0.0115, max(dot(float3(q.x, -q.y, q.z), float3(0, g, h)) - 0.0115, dot(float3(q.x, q.y, -q.z), float3(h, 0, g)) - 0.0115)));
                next = max(next, max(dot(float3(-q.x, q.y, q.z), float3(b, 0, c)), max(dot(float3(q.x, -q.y, q.z), float3(c, b, 0)), dot(float3(q.x, q.y, -q.z), float3(0, c, b)))));
                next = max(next, max(dot(float3(-q.x, q.y, q.z), float3(a, a, a)), max(dot(float3(q.x, -q.y, q.z), float3(a, a, a)), dot(float3(q.x, q.y, -q.z), float3(a, a, a)))));
                seam = smoothstep(0.016, 0.006, abs(most - next));
                return lerp(lerp(float3(0.86, 0.84, 0.78), own, five), float3(0.10, 0.10, 0.10), seam * 0.8);
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.color.a * 255.0 + 0.5), t = _GiantsSun.w, shade = SHADOW_ATTENUATION(i);
                float3 n = normalize(i.normal), p = i.world, c = i.color.rgb;
                c *= c;
                if (kind > 11.5) return Film(Sky(normalize(p - _WorldSpaceCameraPos)), 1.0);
                if (kind > 1.5 && kind < 2.5) return Film(float3(1.0, 0.93, 0.78) * 7.0, 1.0);
                if (kind > 10.5)
                {
                    // Lamps: a round one for each spot of the picture
                    float2 q = i.more.xy * float2(128.0, 26.0), f = frac(q) - 0.5;
                    float3 on = tex2Dlod(_Sign, float4((floor(q) + 0.5) / float2(128.0, 26.0), 0.0, 0.0)).rgb;
                    float lamp = smoothstep(0.46, 0.34, length(f)), wide = saturate(fwidth(q.x) * 1.4);
                    return Film(lerp(float3(0.004, 0.005, 0.006) + 0.010 * lamp + on * on * lamp * 2.7, on * on * 1.6, wide * wide), 1.0);
                }
                if (kind > 2.5 && kind < 3.5)
                {
                    // Arrows that run the way the ball last went, in its colour. Orange in the last seconds
                    float2 q = i.more.xy, cell = floor(q * float2(64.0, 14.0)) / float2(64.0, 14.0), f = frac(q * float2(64.0, 14.0)) - 0.5;
                    float v = frac(cell.x * 0.9 - abs(cell.y - 0.5) * 0.7 - t * lerp(0.28, 0.9, _GiantsCrowd.y));
                    float3 hue = lerp(_GiantsHue.rgb * _GiantsHue.rgb, float3(1.0, 0.16, 0.01), _GiantsCrowd.y);
                    float on = step(0.5, v) * smoothstep(0.02, 0.12, cell.y) * smoothstep(0.98, 0.90, cell.y);
                    float3 o = hue * (0.05 + 1.35 * on) * lerp(1.0, smoothstep(0.52, 0.30, length(f)) * 1.5, saturate(1.6 - fwidth(q.x) * 64.0));
                    return Film(Fog(o, p), 1.0);
                }
                Stuff s; s.colour = c; s.gloss = 0.25; s.wet = 0.10; s.sheen = 0.2;
                float open = 1.0;
                if (kind > 4.5 && kind < 5.5)
                {
                    float2 f = abs(frac(i.more.xy) - 0.5), w = fwidth(i.more.xy);
                    clip(max(f.x, f.y) - (0.5 - max(0.045, 0.7 * max(w.x, w.y))));
                    s.colour = c * 0.55; s.sheen = 1.0;
                }
                else if (kind < 0.5) s.gloss = 0.1;
                else if (kind < 1.5) { s.gloss = 0.6; s.wet = 0.5; }
                else if (kind < 4.5) { s.colour = c * 0.30; s.sheen = 1.0; s.gloss = 0.2; shade = lerp(shade, 1.0, 0.35); open = 0.62; }
                else if (kind > 5.5 && kind < 6.5) { s.colour = c * (0.75 + 0.5 * Clouds(p.xy * 0.4 + p.z * 0.3)); s.gloss = 0.5; s.wet = 0.35; }
                else if (kind > 6.5 && kind < 7.5)
                {
                    float seam; float3 d = normalize(i.at);
                    s.colour = Leather(d, _Own.rgb * _Own.rgb, seam);
                    float dirt = smoothstep(0.52, 0.68, Noise(d.xy * 4.1 + d.z * 3.0) * 0.6 + Noise(d.yz * 9.0 + 3.0) * 0.4) * _Own.a;
                    s.colour = lerp(s.colour, float3(0.10, 0.058, 0.028), dirt * 0.8);
                    s.gloss = 0.62; s.wet = 0.55; open = 0.55 + 0.45 * saturate(0.6 + n.y);
                    // It comes forward: nobody may lose sight of it
                    float edge = pow(1.0 - saturate(dot(n, normalize(_WorldSpaceCameraPos - p))), 3.0);
                    return Film(Fog(Lit(s, p, n, shade, open) + s.colour * 0.16 + _Own.rgb * _Own.rgb * edge * 0.55, p), 1.0);
                }
                else if (kind > 7.5 && kind < 8.5) { s.gloss = 0.9; s.wet = 0.6; float edge = saturate(dot(n, normalize(_WorldSpaceCameraPos - p))); return Film((Lit(s, p, n, shade, 1.0) + 0.30 * c) * lerp(0.16, 1.0, smoothstep(0.12, 0.62, edge)), 1.0); }
                else if (kind > 8.5) { s.gloss = kind > 9.5 ? 0.5 : 0.85; s.wet = 0.5; }
                return Film(Fog(Lit(s, p, n, shade, open), p), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; float kind : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.kind = v.color.a * 255.0; v.vertex = mul(unity_WorldToObject, float4(Placed(v), 1.0)); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { clip(abs(i.kind - 5.0) - 0.5); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
