// Houses and towers: boxes whose windows are worked out here. Colour: the wall, alpha: how many windows are lit at night.
// uv: along the wall in windows, up in floors (negative: a roof, a ledge), which house it is, and 10 x its style (0 windows in a wall,
// 1 bands of glass, 2 flats of brick) + how many metres wide a window is. Behind a lit one there is a room, as deep as it looks.
Shader "Arena/Shoulder City"
{
    Properties { _Far ("1: it stands on the horizon, in a haze that is always the same", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "DisableBatching" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            float _Far;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 uv : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.uv = v.uv;
                return o;
            }
            float Band(float x, float a, float b, float e) { return smoothstep(a - e, a + e, x) * smoothstep(b + e, b - e, x); }
            /// What somebody sees who looks into a lit room: f where in the window, in metres, d which way, in metres.
            float3 Room(float2 f, float3 d, float2 size, float h, float h2)
            {
                float deep = 3.5 + 2.5 * h2; d.z = max(d.z, 0.05);
                float3 t = float3((d.x > 0.0 ? size.x - f.x : -f.x) / (abs(d.x) < 0.001 ? 0.001 : d.x), (d.y > 0.0 ? size.y - f.y : -f.y) / (abs(d.y) < 0.001 ? 0.001 : d.y), deep / d.z);
                float k = min(t.x, min(t.y, t.z)); float3 p = float3(f, 0.0) + d * k;
                float3 wall = lerp(float3(0.85, 0.62, 0.40), float3(0.50, 0.62, 0.60), step(0.6, h2)), c = wall * 0.55;
                if (k == t.z)
                {
                    c = wall * (0.45 + 0.35 * p.y / size.y);
                    float2 q = p.xy / size; // a cupboard, a picture, somebody's lamp
                    c *= 1.0 - 0.75 * step(q.x, 0.25 + 0.3 * h) * step(q.y, 0.30 + 0.35 * h2); c *= 1.0 - 0.5 * step(abs(q.x - 0.72), 0.10) * step(abs(q.y - 0.55), 0.12);
                }
                else if (k == t.y) c = d.y > 0.0 ? wall * 0.9 + 2.6 * smoothstep(0.5, 0.2, length(p.xz - float2(size.x * 0.5, deep * 0.4))) : wall * 0.18;
                return c * (0.55 + 0.45 * exp(-p.z * 0.25));
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), wall = Paint(i.color.rgb);
                float seed = floor(i.uv.z + 0.5), style = floor(i.uv.w * 0.1 + 0.001); float2 f = frac(i.uv.xy), cell = floor(i.uv.xy), px = max(fwidth(i.uv.xy), 0.0001), e = px * 0.7, size = float2(max(i.uv.w - style * 10.0, 1.0), 3.6);
                float4 w = style > 1.5 ? float4(0.24, 0.76, 0.26, 0.80) : style > 0.5 ? float4(0.02, 0.98, 0.34, 0.94) : float4(0.13, 0.87, 0.26, 0.88);
                float coarse = saturate(max(px.x, px.y) * 1.6 - 0.35), fine = 1.0 - saturate(max(px.x, px.y) * 9.0 - 0.6);
                float hole = Band(f.x, w.x, w.y, e.x) * Band(f.y, w.z, w.w, e.y);
                // The glass lies deeper than the wall: what is seen of the side of the hole?
                float3 t = normalize(cross(n, float3(0.0, 1.0, 0.0)) + 0.00001); float3 in_ = float3(-dot(v, t), -v.y, max(dot(v, n), 0.06));
                float2 g = f + in_.xy / in_.z * 0.22 / size;
                float glass = lerp(1.0, Band(g.x, w.x, w.y, e.x) * Band(g.y, w.z, w.w, e.y), fine);
                float h = Hash(cell + seed * 7.0), h2 = Hash(cell.yx * 1.7 + 3.0 + seed);
                float2 m = float2((g.x - w.x) / (w.y - w.x), (g.y - w.z) / (w.w - w.z)), thin = 0.045 / (size * float2(w.y - w.x, w.w - w.z)) + e;
                float bars = (1.0 - Band(m.x, thin.x, 1.0 - thin.x, e.x)) + (1.0 - Band(m.y, thin.y, 1.0 - thin.y, e.y)) + (style > 1.5 ? Band(m.y, 0.5 - thin.y, 0.5 + thin.y, e.y) : Band(m.x, 0.5 - thin.x, 0.5 + thin.x, e.x));
                bars = saturate(bars) * fine; hole = lerp(hole, 0.48, coarse);
                float blind = smoothstep(-0.01, 0.01, m.y - (1.0 - 0.75 * saturate(h2 * 1.9 - 0.7))) * (1.0 - coarse);
                if (i.uv.y < 0.0) hole = 0.0;
                // What the wall is made of, and what rain and soot did to it
                float2 on = float2(i.uv.x * size.x, i.uv.y * size.y);
                float3 bare = wall;
                {
                    float2 q = on * (style > 1.5 ? float2(4.2, 12.5) : float2(1.0 / size.x, 1.0 / size.y)); q.x += style > 1.5 ? 0.5 * step(0.5, frac(q.y * 0.5)) : 0.5; float2 qx = max(fwidth(q), 0.0001);
                    float seam = max(1.0 - smoothstep(0.03, 0.03 + qx.x + 0.02, min(frac(q.x), 1.0 - frac(q.x))), 1.0 - smoothstep(0.04, 0.04 + qx.y + 0.04, min(frac(q.y), 1.0 - frac(q.y))));
                    wall *= 1.0 - seam * (style > 1.5 ? 0.30 : 0.35) * (1.0 - saturate(max(qx.x, qx.y) * 1.5 - 0.3)); if (style > 1.5) wall *= 1.0 + (Hash(floor(q)) - 0.5) * 0.35 * (1.0 - saturate(max(qx.x, qx.y) * 2.0 - 0.3));
                    wall *= 1.0 - 0.38 * smoothstep(0.35, 0.75, Noise(float2(on.x * 0.11, on.y * 0.012) + seed * 0.13).g) * (1.0 - 0.4 * hole);
                    wall *= 1.0 - 0.35 * Band(f.x, w.x - 0.02, w.y + 0.02, 0.02) * smoothstep(w.z - 0.22, w.z, f.y) * step(f.y, w.z) * fine; // a stain below the sill
                    wall = lerp(wall, wall * 1.35, Band(f.x, w.x - 0.04, w.y + 0.04, e.x) * Band(f.y, w.z - 0.035, w.z, e.y) * fine * step(0.6, abs(style - 1.0))); // the sill
                }
                if (i.uv.y < 0.0) wall = bare;
                wall *= 0.75 + 0.5 * Noise(i.uv.xy * 0.05 + i.uv.z).r;
                float low = saturate(i.world.y / 30.0 + 0.55);
                float3 c, r = reflect(-v, n);
                if (RAIN)
                {
                    float3 neon = tex2Dlod(_ShWall, float4((i.world.z + _ShNow.y) / 144.0, i.world.x < _ShNow.z ? 0.2 : 0.7, 0.0, 5.5)).rgb;
                    c = wall * (lerp(float3(0.022, 0.028, 0.046), float3(0.030, 0.034, 0.05), n.y) + neon * (0.9 * (1.0 - low * 0.7)));
                    // Wet walls catch the signs beside them
                    c += neon * 0.10 * pow(1.0 - saturate(dot(n, v)), 3.0) * (1.0 - low * 0.6) * (1.0 - hole);
                    float awake = step(h, i.color.a), cool = Hash(cell.yx + 3.0 + seed);
                    float3 tint = cool > 0.75 ? float3(0.35, 0.62, 0.72) : float3(1.0, 0.52, 0.17);
                    float3 room = tint * (0.35 + 0.75 * cool) * 1.6, pane = 0.004 + Sky(float3(r.x, abs(r.y), r.z), 0.4) * 0.35 + neon * 0.25 * (0.1 + pow(1.0 - saturate(dot(n, v)), 4.0));
                    if (awake > 0.5 && fine > 0.0) room = lerp(room, Room(saturate(float2(f.x, f.y)) * size, in_, size, h2, cool) * tint * 2.5 * (0.6 + 0.7 * cool), fine);
                    room = lerp(room, tint * (1.1 + 0.25 * sin(m.y * 90.0) * fine) * (0.5 + 0.6 * cool), blind * 0.9);
                    pane = lerp(pane, room, awake); pane = lerp(pane, 0.006, bars * 0.9);
                    c = lerp(c, lerp(wall * (0.03 + awake * 0.35 * tint), pane, glass), hole);
                }
                else
                {
                    float3 sun = SunLight * saturate(dot(n, SunWay)) * 0.8, all = lerp(float3(0.30, 0.24, 0.2), float3(0.44, 0.55, 0.68), n.y * 0.5 + 0.5) * low + Horizon(n) * 0.25;
                    c = wall * (sun + all) / 3.14159;
                    float fres = 0.08 + 0.7 * pow(1.0 - saturate(dot(n, v)), 4.0);
                    // The sun stands low: under a lintel and beside a pier there is shade
                    float2 cast_ = float2(dot(SunWay, t), SunWay.y) / max(dot(SunWay, n), 0.15) * 0.22 / size; float lights = Band(g.x + cast_.x, w.x, w.y, e.x + 0.01) * Band(g.y + cast_.y, w.z, w.w, e.y + 0.01);
                    float3 inside = lerp(float3(0.020, 0.018, 0.017), (float3(0.62, 0.55, 0.42) * (0.75 + 0.25 * step(0.4, frac(m.y * 14.0)) * fine) + 0.1 * h) * (sun * lights * 0.6 + all * 0.6) / 3.14159, blind);
                    float3 pane = inside * (1.0 - fres) + Sky(normalize(float3(r.x + (h - 0.5) * 0.05, abs(r.y) + 0.02, r.z + (h2 - 0.5) * 0.05)), 0.15) * (fres + 0.16) * (0.75 + 0.5 * h) + SunGlow(r) * fres * 3.0;
                    pane = lerp(pane, lerp(0.05, 0.35, step(0.5, frac(seed * 0.37))) * (sun * lights + all) / 3.14159, bars);
                    c = lerp(c, lerp(wall * (sun * lights * 0.7 + all * 0.55) / 3.14159, pane, glass), hole);
                }
                if (_Far > 0.5) return Out(lerp(c, Horizon(normalize(float3(-v.x, 0.0, -v.z))), 0.80 - 0.12 * saturate(i.world.y / 160.0)), 1.0);
                // The next stretch of it comes out of the haze
                c = Hazy(c, i.world); return Out(lerp(c, Horizon(normalize(float3(-v.x, 0.0, -v.z))), smoothstep(380.0, 560.0, i.world.z)), 1.0);
            }
            ENDCG
        }
    }
}
