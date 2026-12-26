// Trails, sparks, rings, the line a throw will take. NeonGlow.cs builds the mesh from single points, and each camera turns them to
// face itself here, so both halves of a split screen can share it.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 runs along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how bright, kind.  uv1 = axis, size.  uv2 = seed; age (0..1); metres along the whole of it; fade at this end
Shader "Arena/Neon Glow"
{
    Properties { _Flip ("Up or down", Float) = 1 }
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            float _Flip;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; float hide : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, axis = v.axis.xyz, side, up;
                p.y *= _Flip; axis.y *= _Flip;
                float3 to = _WorldSpaceCameraPos - p;
                float far = length(to), size = v.axis.w;
                o.uv = v.uv;
                if (v.color.a < 0.25)
                {
                    side = UNITY_MATRIX_V[0].xyz; up = UNITY_MATRIX_V[1].xyz;
                    float turn = v.uv.w > 4.5 && v.uv.w < 5.5 ? v.more.x * 6.283 + _NeonClock.x * (v.more.x - 0.5) * 9 : 0, s = sin(turn), c = cos(turn);
                    float3 keep = side;
                    side = side * c + up * s; up = up * c - keep * s;
                    size = max(size, far * 0.0009);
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
                o.hide = p.y * _Flip; // nothing of it on the wrong side of the floor
                if (v.color.a < 0.25) o.uv.z *= smoothstep(0.2, 1.4, far / max(size, 0.3)); // what is right in front of the eye thins out
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                clip(i.hide + 0.004);
                float2 p = clamp(i.uv.xy, -1, 1); // with anti-aliasing the edges read a little past it
                float d = length(p), away = saturate(1 - d), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _NeonClock.x, light, core = 0;
                if (kind < 0.5) light = away * away * (0.5 + 0.5 * away);                                      // 0 a soft ball
                else if (kind < 1.5)                                                                            // 1 a spark: a hot thread in a soft one, brightest at its head
                {
                    float x = abs(p.x), y = p.y * 0.5 + 0.5;
                    core = smoothstep(0.45, 0.05, x) * y;
                    light = (1 - x) * (1 - x) * y * smoothstep(1, 0.9, y) + core;
                }
                else if (kind < 2.5) { float r = (d - 0.90) * lerp(17, 44, age); light = (exp(-r * r) + 0.16 * exp(-max(0.9 - d, 0) * 7) * step(d, 0.9)) * saturate((1 - d) * 14); } // 2 a ring
                else if (kind < 3.5)                                                                            // 3 the trail of a ball: a pane of light with bright edges
                {
                    float x = abs(p.x), y = i.more.w;
                    float bars = 0.75 + 0.25 * step(0.25, frac(i.more.z * 3));
                    light = (0.16 * bars + 0.85 * smoothstep(0.80, 0.90, x) * smoothstep(1, 0.95, x) + 0.75 * exp(-x * x * 40)) * y;
                    core = exp(-x * x * 90) * y * y * 1.3;
                }
                else if (kind < 4.5)                                                                            // 4 where a throw would go: dashes that run along it
                {
                    float x = abs(p.x), run = frac(i.more.z * 1.6 - t * 2.4);
                    light = exp(-x * x * 7) * (0.22 + 0.78 * smoothstep(0.0, 0.12, run) * smoothstep(0.62, 0.5, run)) * i.more.w;
                    core = light * exp(-x * x * 40) * 0.5;
                }
                else if (kind < 5.5)                                                                            // 5 a little square: what comes off when something is hit
                {
                    float x = max(abs(p.x), abs(p.y));
                    light = smoothstep(0.72, 0.64, x) * (0.30 + 0.9 * smoothstep(0.42, 0.52, x));
                }
                else if (kind < 6.5)                                                                            // 6 a glint: four points
                {
                    float star = saturate(1 - abs(p.x) * 18 * (abs(p.y) + 0.06)) * saturate(1 - abs(p.y)) + saturate(1 - abs(p.y) * 18 * (abs(p.x) + 0.06)) * saturate(1 - abs(p.x));
                    light = star * star + away * away * away * away * 1.5;
                }
                else if (kind < 7.5)                                                                            // 7 a mark on a wall: a ring with four gaps, and a dot
                {
                    float a = atan2(p.y, p.x) * 0.63662 + t * 0.35, ring = smoothstep(0.10, 0.04, abs(d - 0.80));
                    light = ring * smoothstep(0.12, 0.16, abs(frac(a) - 0.5) ) + smoothstep(0.16, 0.10, d) + exp(-d * d * 5) * 0.12;
                }
                else                                                                                            // 8 a shield of honeycomb, open in front: hands that are ready
                {
                    float4 comb = Comb(p * 4.2);
                    light = (smoothstep(0.09, 0.03, Rim(comb.xy)) + 0.12) * smoothstep(1, 0.75, d) * (0.35 + 0.65 * smoothstep(0.2, 0.9, d)) * smoothstep(0.0, 0.25, 1 - age);
                }
                light *= i.uv.z;
                half3 c = Pick(i.color) * light + core * i.uv.z * 0.6;
                half top = max(c.r, max(c.g, c.b));
                c /= 1 + top * 0.22;
                half4 shown = Out(c, 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                shown.rgb *= 0.45 + 0.55 * saturate(top); // light adds up too fast once it has its gamma: less where it is faint
                #endif
                return half4(shown.rgb, saturate(max(shown.r, max(shown.g, shown.b)) * 0.4));
            }
            ENDCG
        }
    }
    Fallback Off
}
