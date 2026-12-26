// What is drawn over the picture rather than built: puffs, streaks, stars, confetti, water drops, and where the blaster points. FoamInk.cs builds
// the mesh from single points, and each camera turns them to face itself here, so both halves of a split screen can share it.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 runs along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how much of it is there, kind.  uv1 = axis, size.  uv2 = turned by (0..1); age (0..1); metres along the whole of it; fade at this end
Shader "Arena/Foam Ink"
{
    Properties { [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Seen through things (8) or not (4)", Float) = 4 }
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        ZTest [_ZTest]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Foam.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, axis = v.axis.xyz, side, up;
                float3 to = _WorldSpaceCameraPos - p;
                float far = length(to), size = v.axis.w;
                o.uv = v.uv;
                if (v.color.a < 0.25)
                {
                    side = UNITY_MATRIX_V[0].xyz; up = UNITY_MATRIX_V[1].xyz;
                    float turn = v.more.x * 6.2832, s = sin(turn), c = cos(turn);
                    float3 keep = side;
                    side = side * c + up * s; up = up * c - keep * s;
                    size = max(size, far * 0.0012);
                }
                else if (v.color.a < 0.75)
                {
                    up = normalize(axis + float3(0, 1e-5, 0));
                    side = cross(up, to);
                    side /= max(length(side), 1e-4);
                    up = 0; // the two ends are points of their own
                    float least = far * 0.0011; // never thinner than a pixel or so, but fainter then
                    o.uv.z *= lerp(1, saturate(size / least), 0.6);
                    size = max(size, least);
                }
                else
                {
                    up = normalize(axis + float3(1e-5, 0, 0));
                    side = normalize(cross(up, abs(up.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    up = cross(side, up);
                }
                p += (side * v.uv.x + up * v.uv.y) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.more = v.more; o.color = v.color.rgb;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float d = length(p), kind = i.uv.w, age = i.more.y, run = i.more.z, soft = fwidth(d) + 1e-4, cover, light = 1;
                half3 c = Pick(i.color);
                if (kind < 0.5) { cover = saturate(1 - d); cover *= cover * (1.4 - 0.4 * cover); }                 // 0 a puff
                else if (kind < 1.5) { float x = 1 - abs(p.x); cover = saturate(x * 2) * i.more.w; }               // 1 a streak
                else if (kind < 2.5) { float r = abs(d - 0.88), w = lerp(0.12, 0.03, age); cover = smoothstep(w + soft, w - soft, r); } // 2 a ring
                else if (kind < 3.5)                                                                               // 3 where a dart would go: dashes that run along it
                {
                    float dash = frac(run * 2.2 - _FoamClock.x * 3);
                    cover = saturate((1 - abs(p.x)) * 2.5) * smoothstep(0.0, 0.08, dash) * smoothstep(0.62, 0.54, dash) * i.more.w;
                }
                else if (kind < 4.5)                                                                               // 4 POW: a star with many points, and a second one in it
                {
                    float a = abs(frac(atan2(p.y, p.x) / 6.2832 * 11) - 0.5) * 2, edge = 0.60 + 0.36 * a;
                    cover = smoothstep(edge + soft, edge - soft, d);
                    c = lerp(half3(1, 0.93, 0.62), c, smoothstep(edge * 0.62 - soft, edge * 0.62 + soft, d));
                }
                else if (kind < 5.5)                                                                               // 5 confetti: it tumbles
                {
                    float flat_ = abs(cos(age * 40 + i.more.x * 6.2832));
                    cover = step(abs(p.x), 0.62) * step(abs(p.y), 0.62 * flat_ + 0.03);
                    light = 0.65 + 0.45 * flat_;
                }
                else if (kind < 6.5)                                                                               // 6 the mark on a body: a ring with four gaps, and a dot
                {
                    float a = frac(atan2(p.y, p.x) / 6.2832 * 4 + _FoamClock.x * 0.7);
                    cover = smoothstep(0.13 + soft, 0.13 - soft, abs(d - 0.80)) * step(0.16, a) + smoothstep(0.20 + soft, 0.20 - soft, d);
                    float rim = smoothstep(0.21 + soft, 0.21 - soft, abs(d - 0.80)) * step(0.10, a);
                    c *= saturate(cover); cover = max(cover, rim * 0.6); // with a dark rim, or nobody would see it on the grass
                    cover = saturate(cover);
                    c *= 1.35;
                    float much = i.uv.z;
                    return half4(Out(c, 1).rgb * much, cover * much);
                }
                else                                                                                               // 7 a glint: four points
                {
                    float2 q = abs(p);
                    float star = saturate(1 - q.x * 16 * (q.y + 0.05)) * saturate(1 - q.y) + saturate(1 - q.y * 16 * (q.x + 0.05)) * saturate(1 - q.x);
                    cover = saturate(star * star + pow(saturate(1 - d), 5) * 1.6);
                    light = 1.8;
                }
                cover *= saturate(i.uv.z);
                return half4(Out(c * light, 1).rgb * cover, cover);
            }
            ENDCG
        }
    }
}
