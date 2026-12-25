// Tracers, fire, smoke, spray and streamers. AcesGlow.cs builds the mesh from single points, and each camera turns them to face
// itself here, so both halves of a split screen can share it.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 is drawn out along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how bright, kind.  uv1 = axis (for 0.5: to the other end), size
//   uv2 = seed, age (0..1), how solid (0 adds light, 1 covers), the length over the width
Shader "Arena/Ace Glow"
{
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
            #include "Ace.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; float3 sun : TEXCOORD2; float3 world : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, side, up, to = _WorldSpaceCameraPos - p;
                float far = length(to), size = v.axis.w;
                if (v.color.a < 0.25)
                {
                    side = UNITY_MATRIX_V[0].xyz; up = UNITY_MATRIX_V[1].xyz;
                    float s = sin(v.more.x * 6.283), c = cos(v.more.x * 6.283); // turned a little, each its own way
                    float3 keep = side;
                    side = side * c + up * s; up = up * c - keep * s;
                }
                else if (v.color.a < 0.75)
                {
                    up = normalize(v.axis.xyz + float3(0, 1e-5, 0));
                    side = cross(up, to);
                    side /= max(length(side), 1e-4);
                    up = 0; // the two ends are points of their own
                    size = max(size, far * 0.0011); // never thinner than a pixel or so
                }
                else
                {
                    up = normalize(v.axis.xyz + float3(1e-5, 0, 0));
                    side = normalize(cross(up, abs(up.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
                    up = cross(side, up);
                }
                p += (side * v.uv.x + up * v.uv.y) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.more = v.more; o.color = v.color.rgb; o.world = p;
                o.sun = float3(dot(_AceSun.xyz, side), dot(_AceSun.xyz, up), dot(_AceSun.xyz, to / max(far, 1e-3)));
                // Smoke right in front of the eye thins out
                if (v.more.z > 0.001 && v.color.a < 0.25) o.uv.z *= smoothstep(0.4, 2.2, far / max(size, 0.01));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float d = length(p), away = saturate(1 - d), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _AceSun.w, light, core = 0, shade = 1;
                if (kind < 0.5) light = away * away * (0.5 + 0.5 * away);                                      // 0 a soft ball
                else if (kind < 1.5)                                                                            // 1 a tracer: a hot thread in a soft one, brightest at its head
                {
                    float x = abs(p.x), y = p.y * 0.5 + 0.5;
                    core = smoothstep(0.42, 0.05, x) * y;
                    light = (1 - x) * (1 - x) * y * smoothstep(1, 0.93, y) + core;
                }
                else if (kind < 2.5) { float r = (d - 0.86) * lerp(9, 26, age); light = exp(-r * r) * saturate((1 - d) * 14); }  // 2 a ring
                else if (kind < 3.5)                                                                            // 3 a streamer: uv.y is how full it is here
                {
                    float x = abs(p.x), curl = Heaps(float2(p.x * 1.2 + seed, i.more.w * 0.35));
                    light = smoothstep(1, 0.25, x + (curl - 0.5) * 0.7 * i.more.y) * p.y;
                    shade = 0.75 + 0.25 * p.x * sign(i.sun.x) + 0.3 * (curl - 0.5);
                }
                else if (kind < 4.5)                                                                            // 4 smoke and spray, with the sun on one side
                {
                    float puff = Heaps(p * 1.6 + seed * 31 + age * 0.5), more = Heaps(p * 3.4 - seed * 17 + age);
                    light = smoothstep(0.12, 0.72, away * 1.45 + (puff - 0.55) * 1.3);
                    float3 n = float3(p + (float2(puff, more) - 0.5) * 1.1, sqrt(saturate(1 - d * d)) * 0.8);
                    shade = 0.62 + 0.5 * dot(normalize(n), i.sun) + (more - 0.5) * 0.35;
                }
                else if (kind < 5.5)                                                                            // 5 a ball of fire that burns out from its rim
                {
                    float roll = Heaps(p * 2.1 + seed * 23 + float2(0, -age * 1.6)), body = away * 1.6 + (roll - 0.52) * 1.5;
                    light = smoothstep(0.1, 0.55, body);
                    core = smoothstep(0.35 + age * 0.9, 1.0 + age * 0.9, body + (1 - age) * 0.35);
                    float3 hot = lerp(float3(0.95, 0.16, 0.02), float3(1, 0.62, 0.16), saturate(core * 1.6));
                    hot = lerp(hot, float3(1, 0.93, 0.7), saturate(core * 2 - 1));
                    float burnt = smoothstep(0.35, 0.95, age + (0.5 - roll) * 0.7), a = saturate(light) * (1 - smoothstep(0.75, 1, age)) * i.uv.z;
                    half3 smoke = half3(0.055, 0.05, 0.05) * (0.6 + 0.8 * roll);
                    half3 c5 = lerp(hot * (0.8 + 1.7 * core), smoke, burnt);
                    return float4(Out(c5, 0).rgb * a, a * lerp(0.75, 1, burnt));
                }
                else if (kind < 6.5)                                                                            // 6 a glint: four points
                {
                    float star = saturate(1 - abs(p.x) * 18 * (abs(p.y) + 0.06)) * saturate(1 - abs(p.y)) + saturate(1 - abs(p.y) * 18 * (abs(p.x) + 0.06)) * saturate(1 - abs(p.x));
                    light = star * star + away * away * away * away * 1.5;
                }
                else                                                                                            // 7 a propeller at speed
                {
                    float turn = atan2(p.y, p.x), arms = 0.5 + 0.5 * cos(turn * i.more.w + t * 23 + seed * 6);
                    light = smoothstep(1, 0.985, d) * smoothstep(0.12, 0.2, d) * (0.35 + 0.65 * pow(arms, 3)) + smoothstep(0.86, 0.88, d) * smoothstep(1, 0.985, d) * 0.6;
                }
                light *= i.uv.z;
                half3 c = Pick(i.color);
                if (i.more.z > 0.001) // it covers what is behind it
                {
                    half a = saturate(light) * i.more.z;
                    c = Haze(c * (SUNLIGHT * 0.72 * saturate(shade) + half3(0.30, 0.38, 0.48)), i.world);
                    return float4(Out(c, 0).rgb * a, a);
                }
                c = c * light + core * i.uv.z * 0.6;
                half top = max(c.r, max(c.g, c.b));
                c /= 1 + top * 0.35;
                half4 shown = Out(c, 0);
                #ifdef UNITY_COLORSPACE_GAMMA
                shown.rgb *= 0.45 + 0.55 * saturate(top); // light adds up too fast once it has its gamma: less where it is faint
                #endif
                return float4(shown.rgb, saturate(max(shown.r, max(shown.g, shown.b)) * 0.6));
            }
            ENDCG
        }
    }
    Fallback Off
}
