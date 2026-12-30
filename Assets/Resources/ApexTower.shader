// The city around Apex Rush: walls of windows with rooms behind them, and (material kind 1) the streets below.
// CityMesh.cs writes the vertices. Towers: colour: wall; uv0: metres along the wall, metres up, seed, style; uv1: 1 on roofs
Shader "Arena/Apex Tower"
{
    Properties
    {
        _Kind ("0 towers, 1 streets", Float) = 0
        _Grid ("Streets: corner x, z, block size", Vector) = (0, 0, 62, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile _ APEX_INTRO
            #include "ApexArt.cginc"
            #include "AutoLight.cginc"

            float _Kind;
            float4 _Grid;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 more : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexLift(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal;
                o.color = v.color;
                o.uv = v.uv;
                o.more = v.more;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Looking through a window into a box of a room. `into`: the way we look, x along the wall, y up, z in.
            float3 Room(float2 at, float2 size, float3 into, float2 h)
            {
                float3 p = float3(at * size, 0.0), box = float3(size, 4.6);
                into = float3(abs(into.x) < 0.001 ? 0.001 : into.x, abs(into.y) < 0.001 ? 0.001 : into.y, max(into.z, 0.02));
                float3 t = (step(0.0, into) * box - p) / into;
                float near = min(t.x, min(t.y, t.z));
                float3 hit = p + into * near, c;
                float3 wall = lerp(float3(0.50, 0.42, 0.34), float3(0.40, 0.46, 0.52), step(0.5, h.y)) * (0.45 + 0.55 * h.x);
                if (near == t.y) c = into.y > 0.0 ? wall * 1.1 + 2.4 * ApexBand(frac(hit.x / 1.3), 0.35, 0.65, 0.1) * ApexBand(frac(hit.z / 2.0), 0.2, 0.8, 0.1) : wall * 0.25;
                else if (near == t.z) c = wall * (0.75 + 0.3 * hit.y / size.y) * (1.0 - 0.7 * step(hit.y, 1.0) * step(0.45, ApexHash(float2(floor(hit.x * 1.1), h.x * 50.0))));
                else c = wall * 0.6;
                return c * (1.0 - 0.09 * hit.z);
            }

            float3 Tower(v2f i, float3 n, float3 v, float shadow, float far)
            {
                float seed = i.uv.z, style = floor(i.uv.w + 0.5);
                float2 uv = i.uv.xy;
                ApexMatter m;
                m.albedo = ApexLinear(i.color.rgb);
                m.normal = n;
                m.rough = 0.55;
                m.metal = 0.0;
                m.open = 0.55 + 0.45 * saturate(i.world.y / 60.0);
                m.glow = 0.0;
                float grime = tex2D(_ApexNoise, float2(i.world.x + i.world.z, i.world.y) * 0.021).b;
                m.albedo *= 0.7 + 0.6 * grime;
                if (i.more.x < 0.5)
                {
                    float2 size = style < 0.5 ? float2(2.6, 3.4) : style < 1.5 ? float2(4.2, 3.8) : style < 2.5 ? float2(1.9, 3.9) : float2(3.2, 6.0);
                    float2 cell = floor(uv / size), f = uv / size - cell, w = max(fwidth(uv / size), 0.004);
                    float4 frame = style < 0.5 ? float4(0.17, 0.83, 0.24, 0.82) : style < 1.5 ? float4(0.02, 0.98, 0.30, 0.90) : style < 2.5 ? float4(0.07, 0.93, 0.05, 0.93) : float4(0.30, 0.70, 0.08, 0.92);
                    float glass = ApexBand(f.x, frame.x, frame.y, w.x) * ApexBand(f.y, frame.z, frame.w, w.y);
                    // Too far away to make out windows: use their average instead.
                    float blur = saturate(max(w.x, w.y) * 1.8 - 0.55), share = (frame.y - frame.x) * (frame.w - frame.z);
                    glass = lerp(glass, share, blur);

                    float2 h = ApexHash2(cell + seed * 173.0);
                    float busy = ApexHash(float2(cell.y, seed * 91.0)); // some floors have gone home
                    float chance = (style < 0.5 ? 0.36 : style < 1.5 ? 0.45 : 0.30) * (busy < 0.25 ? 0.25 : 1.0) * (0.6 + 0.8 * frac(seed * 7.7));
                    float lit = lerp(step(h.x, chance), chance, blur);
                    float warm = style < 0.5 ? step(h.y, 0.85) : step(h.y, 0.25 + 0.5 * step(0.6, frac(seed * 5.3)));
                    float3 tint = lerp(float3(0.42, 0.72, 1.0), float3(1.0, 0.60, 0.26), warm);
                    float3 along = normalize(cross(n, float3(0.0, 1.0, 0.0))), look = float3(dot(-v, along), -v.y, dot(v, n));
                    float2 in2 = saturate((f - frame.xz) / (frame.yw - frame.xz));
                    float3 room = lerp(Room(in2, size * (frame.yw - frame.xz), look, h), float3(0.42, 0.40, 0.38), saturate(blur + far / 420.0 - 0.3));
                    float blind = step(0.72, frac(h.x * 57.0)) * step(1.0 - frac(h.y * 31.0) * 0.8, in2.y) * (1.0 - blur);
                    room = lerp(room, float3(0.55, 0.50, 0.42), blind * 0.8);

                    m.albedo = lerp(m.albedo, float3(0.012, 0.016, 0.024), glass);
                    m.rough = lerp(m.rough, 0.10, glass);
                    m.metal = glass * 0.25;
                    m.glow = room * tint * lit * glass * 2.3;
                    float2 wobble = ApexHash2(cell + 40.0) - 0.5; // no two panes hang quite straight
                    m.normal = normalize(n + (along * wobble.x + float3(0.0, 1.0, 0.0) * wobble.y) * 0.05 * glass * (1.0 - blur));
                    if (style > 2.5) // lines of light up the corners
                    {
                        float3 neon = frac(seed * 3.1) < 0.5 ? ApexLeft : ApexRight;
                        float strip = ApexBand(abs(frac(uv.x / 9.6) - 0.5) * 9.6, -1.0, 0.10, max(w.x * 3.2, 0.05));
                        m.glow += neon * strip * 2.6 * (0.55 + 0.45 * step(frac(uv.y / 60.0 - _ApexTime * 0.35 + seed), 0.5));
                    }
                }
                else m.albedo *= 0.35;
                // The low sun only reaches the upper floors.
                float sunny = smoothstep(18.0, 70.0, i.world.y + 26.0 * grime);
                float3 extra = float3(0.55, 0.26, 0.10) * exp(-i.world.y * 0.09) + ApexFlashes(i.world, n);
                return ApexLight(m, v, shadow * sunny, extra);
            }

            /// Streets seen from above, with lamps, crossings and traffic.
            float3 Streets(v2f i, float far)
            {
                float2 p = i.world.xz - _Grid.xy, size = _Grid.zz;
                float2 line1 = floor(p / size + 0.5), d = p - line1 * size, a = abs(d);
                float w = max(fwidth(p.x), fwidth(p.y)), blur = saturate(w * 0.5 - 0.4);
                float road = 1.0 - smoothstep(6.6, 6.6 + max(w, 0.1), min(a.x, a.y)), curb = 1.0 - smoothstep(9.2, 9.2 + max(w, 0.1), min(a.x, a.y));
                float n = tex2D(_ApexNoise, p * 0.02).b, fine = tex2D(_ApexNoise, p * 0.11).g;
                float3 c = float3(0.010, 0.011, 0.018) * (0.5 + n);
                c += float3(0.40, 0.24, 0.12) * 0.10 * step(0.72, ApexHash(floor(p / 3.1))) * step(0.5, n) * (1.0 - curb);
                c = lerp(c, float3(0.020, 0.018, 0.020), curb);
                c = lerp(c, float3(0.012, 0.012, 0.015) * (0.7 + fine * 0.6), road);
                // Whichever street this is on: `s` along it, `x` across it.
                float across = step(a.x, a.y);
                float s = lerp(p.x, p.y, across), x = lerp(d.y, d.x, across), id = lerp(line1.y, line1.x + 71.0, across), junction = step(max(a.x, a.y), 9.0);
                float marks = ApexBand(abs(x), -1.0, 0.09, max(w, 0.05)) * step(frac(s / 6.0), 0.5) * (1.0 - junction);
                c += 0.05 * marks * road * (1.0 - blur);
                // Lamps along both kerbs.
                float2 lamp = float2(abs(x) - 7.4, (frac(s / 20.6) - 0.5) * 20.6);
                float3 pools = float3(1.0, 0.50, 0.17) * (0.30 / (1.0 + dot(lamp, lamp) * 0.09) + 2.6 * exp(-dot(lamp, lamp) * 9.0));
                c += lerp(pools * curb * (0.6 + road), float3(0.23, 0.11, 0.045) * curb, blur) * 0.55;
                // Traffic: headlights one way, tail lights the other.
                float way = x > 0.0 ? 1.0 : -1.0, lane = abs(x) - 2.6, speed = 9.0 + 5.0 * ApexHash(float2(id, way));
                float run = s / 13.0 + way * _ApexTime * speed / 13.0, slot = floor(run), there = step(0.45, ApexHash(float2(slot, id * 3.0 + way)));
                float2 car = float2(abs(abs(lane) - 0.75), (frac(run) - 0.5) * 13.0);
                float dots = exp(-dot(car, car) * 1.6 / (1.0 + w * w * 0.4)) / (1.0 + w * 0.12) * there;
                float beam = exp(-lane * lane * 0.35) * saturate(-car.y * way * 0.6) * exp(-abs(car.y) * 0.28) * there;
                float toward = across > 0.5 ? (_WorldSpaceCameraPos.z - i.world.z) : (_WorldSpaceCameraPos.x - i.world.x);
                float3 lights = toward * way < 0.0 ? float3(3.2, 2.9, 2.3) : float3(2.6, 0.08, 0.05);
                c += (lights * dots + float3(0.30, 0.27, 0.21) * beam * 0.7) * road * saturate(1.0 - far / 900.0);
                return c;
            }

            float4 frag(v2f i) : SV_Target
            {
                float shadow = SHADOW_ATTENUATION(i);
                float3 v = _WorldSpaceCameraPos - i.world;
                float far = length(v);
                v /= far;
                float3 c;
                if (_Kind > 0.5) c = Streets(i, far);
                else c = Tower(i, normalize(i.normal), v, shadow, far);
                return ApexEmerge(float4(ApexOut(ApexHaze(c, i.world)), 1.0), i.world, false);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile _ APEX_INTRO
            #include "ApexCaster.cginc"
            ENDCG
        }
    }
    Fallback Off
}
