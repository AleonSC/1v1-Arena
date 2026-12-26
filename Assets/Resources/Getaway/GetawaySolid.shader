// Everything solid in Getaway but the streets themselves, from the cars to the towers. What a spot is made of, how much it shines and how
// much light gets there come with the model (Art/Getaway/bench.py); bricks, windows with rooms behind them and so on are worked out here.
Shader "Getaway/Solid"
{
    Properties
    {
        _Tint ("Its own colour, and in w a number of its own", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, and in w how bright that is", Vector) = (1, 1, 1, 0)
        _Lights ("Head, brake, siren, blinking", Vector) = (0, 0, 0, 0)
        _More ("How far it has faded into something else, soot, added light", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            float4 _Tint, _Team, _Lights, _More;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;      // uv in metres, what it is made of, how much it shines
                float3 at : TEXCOORD3;      // in the thing's own metres
                float4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.at = v.vertex.xyz;
                o.uv = float4(v.uv, v.made);
                o.color = v.color;
                return o;
            }

            // A room behind a window, as a box to look into. at: 0 to 1 across the window, way: the eye's direction in the window's own axes (right, up, in).
            float3 Room(float2 at, float3 way, float seed, float3 warm)
            {
                float2 to = (way.xy > 0.0 ? 1.0 - at : at) / max(abs(way.xy), 1e-3);
                float back = 0.9 / max(way.z, 1e-3), t = min(min(to.x, to.y), back);
                float3 hit = float3(at + way.xy * t, way.z * t);
                float3 wall = lerp(float3(0.85, 0.62, 0.42), float3(0.52, 0.64, 0.78), Hash2(float2(seed, 1.3)));
                float3 c = t == back ? wall * (0.75 + 0.25 * step(0.35, hit.y)) : to.y < to.x ? (way.y > 0.0 ? float3(1.35, 1.25, 1.05) : float3(0.30, 0.24, 0.20)) : wall * 0.62;
                // Something standing about, and somebody's curtain.
                float shelf = t == back ? step(hit.y, 0.30 + 0.35 * Hash2(float2(floor(hit.x * 5.0), seed))) * step(0.25, Hash2(float2(floor(hit.x * 5.0), seed + 4.0))) : 0.0;
                c = lerp(c, c * 0.35, shelf);
                return c * warm * (1.1 - 0.35 * hit.z);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world, c = Pick(i.color.rgb), way = normalize(p - _WorldSpaceCameraPos);
                float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - p), detail = saturate(1.4 - far / 40.0), t = _GetTime.x, wet = _GetTime.y;
                float2 metres = abs(n.y) > 0.6 ? p.xz : abs(n.x) > abs(n.z) ? p.zy : p.xy, wide = fwidth(metres), uv = i.uv.xy, uvw = fwidth(uv);
                float3 side = normalize(float3(n.z, 0.0, -n.x) + float3(1e-5, 0.0, 0.0)); // to the right along a wall, as seen from inside it
                Stuff s;
                s.color = c; s.normal = n; s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0.0, 0.0, 0.0); s.thin = 0.0; s.coat = 0.0;
                float high = 0.0;

                if (kind < 0.5) { s.color *= 0.92 + 0.16 * Noise(p * 1.7) * detail; }
                else if (kind < 1.5) { s.metal = 0.55; s.color *= 0.85 + 0.3 * Noise(p * float3(2.0, 0.7, 2.0)); }
                else if (kind < 2.5 || kind > 28.5) // the paint of a car
                {
                    if (kind > 28.5) s.color = Pick(_Tint.rgb) * dot(i.color.rgb, float3(0.34, 0.33, 0.33));
                    float flake = Hash(floor(i.at * 160.0)) * saturate(1.0 - far / 7.0);
                    s.metal = 0.28; s.smooth = 0.72; s.coat = 1.0; s.color *= 1.0 + flake * 0.35;
                }
                else if (kind < 3.5) { s.smooth = 0.25; }
                else if (kind < 4.5) { s.smooth = 0.95; s.coat = 0.7; }
                else if (kind < 5.5) { s.metal = 1.0; }
                else if (kind < 6.5) { s.glow = c * 1.15; s.color *= 0.25; }
                else if (kind < 7.5) // bricks
                {
                    c *= lerp(float3(1.0, 1.0, 1.0), Pick(_Tint.rgb), saturate(_Tint.w));
                    float row = floor(metres.y / 0.085), x = metres.x / 0.24 + 0.5 * frac(row * 0.5) * 2.0;
                    float one = Hash2(float2(floor(x), row)), gap = max(Lines(metres.y / 0.085, 0.13, wide.y / 0.085), Lines(x, 0.06, wide.x / 0.24));
                    float near = saturate(1.6 - far / 26.0);
                    s.color = c * lerp(1.0, 0.72 + 0.55 * one, near * 0.8) * (0.80 + 0.40 * Fbm(p * 0.45));
                    s.color = lerp(s.color, float3(0.20, 0.19, 0.18) * 0.8, gap * near * 0.55);
                    high = -gap * 0.006 * near;
                }
                else if (kind < 8.5) // stone
                {
                    c *= lerp(float3(1.0, 1.0, 1.0), Pick(_Tint.rgb), saturate(_Tint.w) * 0.25);
                    float mottle = Fbm(p * 1.3);
                    s.color = c * (0.72 + 0.5 * mottle); high = mottle * 0.004 * detail;
                    s.smooth = i.uv.w + 0.35 * wet * saturate(n.y);
                }
                else if (kind < 9.5) { float m = Fbm(p * 0.8); s.color = c * (0.70 + 0.55 * m) * (0.88 + 0.12 * step(0.5, Noise(p * 0.35 + 9.0))); s.smooth = i.uv.w + 0.45 * wet * saturate(n.y) * smoothstep(0.42, 0.62, m); }
                else if (kind < 10.5) { float g = Noise(float3(i.at.x * 3.0, i.at.y * 3.0, i.at.z * 3.0) + float3(0.0, 0.0, Noise(i.at * 9.0) * 0.8)); s.color = c * (0.72 + 0.5 * g); }
                else if (kind < 11.5) { s.color = c * (0.6 + 0.7 * Noise(p * 3.1)); s.thin = 0.6; high = Noise(p * 5.0) * 0.05 * detail; s.open *= 0.6 + 0.4 * Noise(p * 2.0); }
                else if (kind < 12.5) { s.thin = 0.35; s.color *= 0.9 + 0.2 * Noise(p * 6.0); }
                else if (kind < 13.5) // an office: glass from floor to floor
                {
                    float2 cell = float2(uv.x / 1.7, uv.y / 3.4), at = frac(cell), id = floor(cell);
                    float frame = max(Lines(cell.x, 0.07, uvw.x / 1.7), Lines(cell.y, 0.20, uvw.y / 3.4)), own = dot(floor(p.xz / 90.0), float2(3.1, 7.7));
                    float floorLit = Hash2(float2(id.y, own)), on = step(0.62, Hash2(id * 0.73 + own) * 0.55 + floorLit * 0.55);
                    float3 warm = lerp(float3(1.0, 0.72, 0.42), float3(0.62, 0.82, 1.0), step(0.6, Hash2(float2(floor(id.x / 9.0), id.y + own))));
                    float3 look = float3(dot(way, side), way.y, max(dot(way, -n), 0.02));
                    float near = saturate(2.0 - far / 60.0);
                    float3 room = near > 0.0 ? lerp(float3(0.55, 0.5, 0.42), Room(at, look * float3(1.0, 0.5, 1.0), Hash2(id + own), float3(1.0, 1.0, 1.0)), near) : float3(0.55, 0.5, 0.42);
                    float soft = saturate(max(uvw.x / 1.7, uvw.y / 3.4) * 1.2 - 0.3); // far away the windows melt into one
                    s.glow = warm * room * lerp(on, 0.42, soft * 0.6) * (1.0 - frame) * 0.85;
                    s.color = lerp(c * 0.06, c * 0.32, frame); s.smooth = lerp(0.94, 0.4, frame); s.coat = 1.0 - frame;
                }
                else if (kind < 14.5) // a plain wall with windows in it
                {
                    float2 cell = float2(uv.x / 3.0, (uv.y - 0.2) / 3.4), at = frac(cell), id = floor(cell);
                    float2 q = (at - float2(0.28, 0.24)) / float2(0.44, 0.56), w = max(uvw / float2(3.0, 3.4) / float2(0.44, 0.56), 1e-4);
                    float inside = saturate(min(q.x, 1.0 - q.x) / w.x + 0.5) * saturate(min(q.y, 1.0 - q.y) / w.y + 0.5);
                    float own = dot(floor(p.xz / 14.0), float2(3.1, 7.7)) * step(abs(p.x) + abs(p.z), 1e6), on = step(0.60, Hash2(id + own));
                    float bar = max(Lines(q.x * 2.0, 0.14, w.x * 2.0), Lines(q.y * 2.0, 0.10, w.y * 2.0)) * inside, rim = saturate(saturate(min(q.x + 0.12, 1.12 - q.x) / w.x + 0.5) * saturate(min(q.y + 0.10, 1.10 - q.y) / w.y + 0.5) - inside);
                    float3 look = float3(dot(way, side), way.y, max(dot(way, -n), 0.02)), warm = lerp(float3(1.0, 0.66, 0.34), float3(0.70, 0.84, 1.0), step(0.78, Hash2(id + own + 5.0)));
                    s.color = c * (0.74 + 0.45 * Fbm(p * 0.5)) * (1.0 + rim * 0.7);
                    float glass = inside * (1.0 - bar);
                    s.color = lerp(s.color, float3(0.012, 0.016, 0.022), glass); s.smooth = lerp(s.smooth, 0.95, glass); s.coat = glass;
                    s.glow = Room(saturate(q), look, Hash2(id + own), warm) * (on * glass * 0.75);
                    high = -inside * 0.05 * detail;
                }
                else if (kind < 15.5) // a shop window: deep, bright, full of things
                {
                    float2 cell = float2(uv.x / 3.2, frac(uv.y / 40.0) * 40.0 / 3.6), at = float2(frac(cell.x), saturate(cell.y));
                    float3 look = float3(dot(way, side), way.y, max(dot(way, -n), 0.05));
                    float near = saturate(2.0 - far / 70.0), id = floor(cell.x) + dot(floor(p.xz / 11.0), float2(3.0, 17.0));
                    float3 room = near > 0.0 ? lerp(float3(0.62, 0.55, 0.45), Room(at, look * float3(1.0, 0.7, 0.8), Hash2(float2(id, 2.0)), float3(1.0, 1.0, 1.0)), near) : float3(0.62, 0.55, 0.45);
                    float frame = Lines(cell.x, 0.035, uvw.x / 3.2);
                    s.glow = c * room * (0.72 * (1.0 - frame)); s.color = c * 0.05; s.smooth = 0.95; s.coat = 1.0 - frame;
                }
                else if (kind < 16.5) // neon. What has a number of its own flickers now and then
                {
                    float bad = step(0.001, uv.x) * step(0.72, Noise(float3(t * 7.0 + uv.x * 91.0, uv.x * 13.0, 0.0))) * step(0.35, Noise(float3(t * 0.4, uv.x * 37.0, 2.0)));
                    s.glow = c * (2.1 * (1.0 - 0.85 * bad)) + dot(c, float3(0.3, 0.5, 0.2)) * 0.12; s.color = c * 0.3;
                }
                else if (kind < 18.5) // the two halves of the siren
                {
                    float red = 1.0 - step(17.5, kind), beat = red > 0.5 ? _Lights.z : _Lights.w;
                    float3 look = red > 0.5 ? float3(1.0, 0.04, 0.03) : float3(0.03, 0.14, 1.0);
                    s.color = look * 0.25; s.smooth = 0.9; s.coat = 1.0; s.glow = look * (0.05 + beat * 3.6) + beat * 0.22;
                }
                else if (kind < 19.5) { float3 team = Pick(_Team.rgb); s.color = team * 0.3; s.glow = (team * 2.0 + dot(team, float3(0.3, 0.5, 0.2)) * 0.15) * _Team.w; }
                else if (kind < 20.5) { s.glow = c * 5.0; s.color *= 0.3; }
                else if (kind < 21.5) { s.color = float3(0.35, 0.36, 0.38); s.smooth = 0.95; s.coat = 1.0; s.glow = c * (_Lights.x * 5.0); }
                else if (kind < 22.5) { s.color = float3(0.22, 0.008, 0.006); s.smooth = 0.9; s.coat = 1.0; s.glow = float3(1.0, 0.035, 0.02) * (0.45 * _Lights.x + 5.0 * _Lights.y); }
                else if (kind < 23.5) // a pane of one of the houses
                {
                    float own = uv.x * 97.0 + _Tint.w * 53.0 + dot(floor(p.xz / 40.0), float2(3.1, 7.7)), on = step(0.58, frac(own * 1.37));
                    float3 warm = lerp(float3(1.0, 0.64, 0.32), float3(0.62, 0.80, 1.0), step(0.80, frac(own * 5.91)));
                    float tv = step(0.93, frac(own * 9.3)) * (0.5 + 0.5 * Noise(float3(t * 5.0, own, 0.0)));
                    float3 look = float3(dot(way, side), way.y, max(dot(way, -n), 0.05));
                    float3 room = Room(frac(float2(dot(p, side) * 0.9, p.y / 3.5)), look, frac(own), warm);
                    s.color = float3(0.012, 0.016, 0.022); s.smooth = 0.95; s.coat = 0.9;
                    s.glow = room * (on * 0.55 * lerp(0.45, 1.0, frac(own * 3.3))) + float3(0.25, 0.42, 0.75) * (tv * 0.5);
                }
                else if (kind < 24.5) { float m = Noise(p * 0.55); s.color = c * (0.75 + 0.4 * Noise(p * 23.0) * detail + 0.25 * m); s.smooth = 0.15 + wet * 0.72 * smoothstep(0.38, 0.72, m) * saturate(n.y); }
                else if (kind < 25.5) { float g = Noise(float3(p.x * 9.0, 0.0, p.z * 9.0)), b = Noise(p * 0.4); s.color = c * (0.45 + 0.6 * g * detail + 0.55 * b); s.thin = 0.3; high = g * 0.03 * detail; }
                else if (kind < 26.5) // pavement
                {
                    float2 q = p.xz / 0.9; q.x += 0.5 * frac(floor(q.y) * 0.5) * 2.0;
                    float2 w = fwidth(p.xz) / 0.9;
                    float gap = max(Lines(q.x, 0.035, w.x), Lines(q.y, 0.035, w.y)), one = Hash2(floor(q)), m = Noise(p * 0.6 + 4.0);
                    s.color = c * (0.72 + 0.28 * one * saturate(1.6 - far / 40.0) + 0.30 * m) * (1.0 - 0.45 * gap); high = -gap * 0.005 * detail;
                    s.smooth = 0.22 + wet * (0.30 * one + 0.42 * smoothstep(0.50, 0.70, m)) * (1.0 - gap);
                }
                else if (kind < 27.5) { float gap = max(Lines(metres.x / 1.2, 0.02, wide.x / 1.2), Lines(metres.y / 0.8, 0.03, wide.y / 0.8)); s.color = c * (1.0 - 0.6 * gap); s.smooth = 0.75 * (1.0 - gap); s.coat = 0.3; }
                else { float beat = 0.35 + 0.65 * step(0.5, frac(t * 0.8 + dot(floor(p.xz / 6.0), float2(0.37, 0.61)))); s.glow = c * (4.5 * beat); s.color *= 0.3; }

                if (detail > 0.0 && high != 0.0) s.normal = Bumped(n, p, high);
                s.color *= 1.0 - 0.75 * _More.y * smoothstep(0.35, 0.7, Fbm(i.at * 2.3)); // soot and dents
                s.coat *= 1.0 - _More.y;
                c = CityLight(s, p) + Pick(_Team.rgb) * _More.z + _More.w;
                float4 air = Air(p);
                return GetOut(c * air.a + air.rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
