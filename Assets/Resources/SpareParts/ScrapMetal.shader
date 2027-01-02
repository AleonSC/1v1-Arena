// Everything solid in Spare Parts: robots, box, hall and workshop. ScrapShop.cs writes the corners:
//   colour: paint, a: how rough; uv0: kind, metal (or how bright), along, across; uv1: where it is on the undamaged thing, w: worn
Shader "Arena/Scrap Metal"
{
    Properties
    {
        _Paint ("Paint", Vector) = (0.8, 0.2, 0.15, 1)
        _Second ("Stripes", Vector) = (0.1, 0.1, 0.12, 1)
        _Bare ("What is under the paint, a: how rough", Vector) = (0.6, 0.6, 0.62, 0.4)
        _Look ("Which stripes, which metal (0 plastic, 1 metal, 2 carbon), heat, soot", Vector) = (0, 1, 0, 0)
        _Roll ("How far the tracks have gone: left, right, how lively the hall is, 0", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Scrap.cginc"
            #include "AutoLight.cginc"

            float4 _Paint, _Second, _Bare, _Look, _Roll;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 own : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 own : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                if (v.uv.x > 5.5 && v.uv.x < 6.5) // the crowd: along: whose turn, across: how high up
                {
                    float t = _ScrapNow.x, seed = v.uv.z, lively = _Roll.z;
                    float jump = abs(sin(t * (5.0 + 2.0 * seed) + seed * 40.0)) * lively * step(0.35, frac(seed * 7.3 + floor(t * 0.13) * 0.37));
                    v.vertex.y += jump * 0.16;
                    v.vertex.x += sin(t * (0.9 + seed) + seed * 30.0) * 0.035 * v.uv.w * (1.0 + lively);
                }
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv;
                o.own = v.own;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Where the second colour goes, on the robot as it was built.
            float Stripes(float3 p, float w)
            {
                float k = floor(_Look.x + 0.5), x = abs(p.x);
                if (k == 1.0) return Band(x, 0.05, 0.13, w);
                if (k == 2.0) return step(0.5, frac((p.z - p.x * 0.0 + x * 0.9 + p.y) * 2.6)) * step(p.z, 0.05);
                if (k == 3.0) return Band(p.z - x * 0.6, 0.02, 0.13, w) + Band(p.z - x * 0.6, 0.18, 0.23, w);
                if (k == 4.0) return Band(p.z, -9.0, -0.12, w);
                return Band(x, 0.22, 9.0, w);
            }

            /// The deck of the box: steel plates, painted long ago and fought on ever since.
            void Deck(float3 p, inout float3 n, out float3 albedo, out float metal, out float rough)
            {
                float2 q = p.xz, plate = (q + 6.0) / 1.5, cell = floor(plate), in_ = frac(plate);
                float w = max(fwidth(q.x) + fwidth(q.y), 0.002);
                float seam = 1.0 - Band(min(min(in_.x, 1.0 - in_.x), min(in_.y, 1.0 - in_.y)) * 1.5, 0.007, 9.0, w + 0.004);
                float tone = Hash(cell + 3.0), dirt = Value(q * 1.7) * 0.6 + Value(q * 6.1) * 0.4;
                // Thousands of scratches, each going its own way.
                float scratch = 0.0;
                for (int k = 0; k < 4; k++)
                {
                    float a = k * 0.83 + 0.4;
                    float2 d = float2(q.x * cos(a) + q.y * sin(a), q.y * cos(a) - q.x * sin(a));
                    d.x += Value(d.yy * 0.7 + k * 9.0) * 0.5;
                    float2 line_ = float2(d.x * 26.0, d.y * 0.9 + Hash(float2(floor(d.x * 26.0), k)) * 7.0);
                    scratch += step(0.90, Hash(floor(line_) + k * 17.0)) * Band(frac(line_.x), 0.30, 0.62, 0.3) * saturate(1.0 - w * 30.0);
                }
                float worn = saturate(smoothstep(0.42, 0.75, dirt) * 0.6 + scratch * 0.55);
                float3 paint = lerp(float3(0.070, 0.077, 0.090), float3(0.105, 0.113, 0.126), tone);
                // A ring in the middle, a corner for each, and stripes round what bites.
                float far = length(q), side = step(0.0, q.x);
                paint = lerp(paint, float3(0.60, 0.60, 0.57), Band(far, 2.05, 2.15, w));
                float2 home = abs(q - float2(side * 8.6 - 4.3, 0.0));
                float square_ = max(home.x, home.y);
                paint = lerp(paint, lerp(float3(0.62, 0.075, 0.045), float3(0.035, 0.16, 0.62), side), Band(square_, 0.72, 0.82, w) + Band(square_, -1.0, 0.72, w) * 0.22);
                float stripe = step(0.5, frac((q.x + q.y) * 2.6));
                float3 warn = lerp(float3(0.72, 0.47, 0.03), float3(0.030, 0.030, 0.032), stripe);
                float pit = max(abs(q.x), abs(q.y));
                paint = lerp(paint, warn, Band(pit, 0.95, 1.12, w));
                float hatch = Band(pit, 0.935, 0.95, w);
                float slots = 0.0;
                for (int s = 0; s < 4; s++)
                {
                    float2 at = float2(s < 2 ? 3.1 : -3.1, (s & 1) == 0 ? 2.2 : -2.2), d = abs(q - at);
                    float box_ = max(d.x - 0.30, d.y - 0.045);
                    paint = lerp(paint, warn, Band(box_, 0.0, 0.10, w));
                    slots = max(slots, Band(box_, -1.0, 0.0, w));
                }
                albedo = lerp(paint, float3(0.29, 0.29, 0.30), worn);
                metal = worn * 0.9;
                rough = lerp(0.42, 0.30, worn) + dirt * 0.16;
                albedo *= 0.75 + 0.35 * dirt;
                float hole = max(max(seam * 0.8, slots), hatch);
                albedo *= 1.0 - hole * 0.94; metal *= 1.0 - hole; rough = lerp(rough, 0.9, hole);
                // Rubber and oil.
                float oil = smoothstep(0.70, 0.78, Value(q * 0.9 + 40.0) * 0.8 + Value(q * 4.0) * 0.2);
                albedo *= 1.0 - oil * 0.55; rough = lerp(rough, 0.12, oil * 0.8);
                n.xz += (float2(Value(q * 23.0), Value(q * 23.0 + 50.0)) - 0.5) * 0.035 * saturate(1.0 - w * 16.0);
                n = normalize(n);
            }

            /// The screens over the box.
            float3 Screen_(float2 at)
            {
                float t = _ScrapNow.x;
                float2 dots = frac(at * float2(96.0, 54.0)) - 0.5;
                float grid = saturate(1.25 - dot(dots, dots) * 5.0), side = step(0.5, at.x);
                float3 c = lerp(float3(1.0, 0.10, 0.06), float3(0.06, 0.26, 1.0), side);
                float bars = step(0.5, frac(at.y * 5.0 + (side * 2.0 - 1.0) * at.x * 6.0 - t * 0.6));
                float mid = Band(abs(at.x - 0.5 + (at.y - 0.5) * 0.22), 0.0, 0.05, 0.01);
                return (c * (0.35 + 0.65 * bars) * (1.0 - mid) + float3(1.0, 0.9, 0.7) * mid * 1.6) * grid * 1.1;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.uv.x + 0.5), shadow = SHADOW_ATTENUATION(i), open = 1.0;
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), p = i.world;
                float3 albedo = Linear(i.color.rgb), glow = 0.0;
                float metal = i.uv.y, rough = i.color.a;

                if (kind == 1.0) // bare metal, machined: fine lines
                {
                    float lines = Value(float2(dot(i.own.xyz, float3(210.0, 170.0, 13.0)), dot(i.own.xyz, float3(3.0, 5.0, 240.0))));
                    rough = saturate(rough + (lines - 0.5) * 0.22);
                    albedo *= 0.82 + 0.3 * lines;
                }
                else if (kind == 2.0) // armour: paint that comes off
                {
                    float3 o = i.own.xyz;
                    float w = max(fwidth(o.x) + fwidth(o.y) + fwidth(o.z), 0.001), worn = i.own.w, what = _Look.y;
                    float grain = Value3(o * 34.0) * 0.55 + Value3(o * 95.0) * 0.45, edge = saturate(i.uv.w);
                    float chipped = smoothstep(0.02, 0.10, worn * 1.15 + edge * 0.24 - grain * 0.74 + 0.05);
                    float gouge = step(0.80, Hash(floor(float2(dot(o, float3(55.0, 40.0, 23.0)), dot(o, float3(-3.0, 4.0, 5.0)))))) * saturate(worn * 2.5) * saturate(1.0 - w * 50.0);
                    chipped = saturate(chipped + gouge);
                    float stripes = saturate(Stripes(o, w));
                    float3 paint = Linear(lerp(_Paint.rgb, _Second.rgb, stripes));
                    float3 bare = Linear(_Bare.rgb);
                    if (what > 1.5) // carbon: a weave, with only the stripes painted on
                    {
                        float2 q = (abs(n.y) > 0.6 ? o.xz : abs(n.x) > 0.6 ? o.zy : o.xy) * 90.0;
                        float over = step(0.5, frac((floor(q.x) + floor(q.y)) * 0.5)), fade = saturate(1.0 - w * 60.0);
                        bare = lerp(0.020, lerp(0.010, 0.040, over), fade);
                        paint = lerp(bare, Linear(_Paint.rgb), saturate(stripes + Band(abs(o.x), 0.20, 0.24, w)));
                        n = normalize(n + (over - 0.5) * 0.10 * fade * float3(1.0, 0.0, 1.0));
                    }
                    paint *= 0.86 + 0.2 * Value3(o * 7.0);
                    albedo = lerp(paint, bare, chipped);
                    metal = lerp(0.0, what > 0.5 && what < 1.5 ? 0.92 : 0.0, chipped);
                    rough = lerp(0.30 + 0.12 * grain, _Bare.a + grain * 0.2, chipped);
                    // Fire leaves its black, and thin metal goes blue and straw round a cut.
                    float soot = saturate(_Look.w * 1.5 - Value3(o * 9.0) * 0.8);
                    albedo *= 1.0 - 0.88 * soot; rough = lerp(rough, 0.85, soot); metal *= 1.0 - soot * 0.7;
                    albedo = lerp(albedo, albedo * float3(0.55, 0.62, 1.1), chipped * metal * saturate(worn * 2.0 - 1.1));
                    glow = float3(3.4, 0.62, 0.08) * pow(saturate(_Look.z - 0.35 - grain * 0.3), 2.0) * 2.0;
                }
                else if (kind == 4.0) glow = albedo * i.uv.y; // lamps
                else if (kind == 5.0) { Deck(p, n, albedo, metal, rough); open = Under(p); }
                else if (kind == 6.0) { metal = 0.0; rough = 0.8; shadow = 0.0; albedo *= 0.55; } // the crowd sits in the dark
                else if (kind == 7.0) // insides
                {
                    float grime = Value3(i.own.xyz * 24.0);
                    albedo *= 0.75 + 0.4 * grime; open = 0.7;
                    albedo *= 1.0 - 0.8 * _Look.w;
                }
                else if (kind == 8.0) // a track: along: metres round it, across: 0 left, 1 right
                {
                    float at = i.uv.z - (i.uv.w < 0.5 ? _Roll.x : _Roll.y), link = frac(at / 0.052);
                    float bar = Band(link, 0.12, 0.62, 0.12);
                    albedo = lerp(float3(0.010, 0.010, 0.011), float3(0.042, 0.041, 0.040), bar);
                    rough = 0.72; metal = 0.0;
                    n = normalize(n + i.uv.y * 0.0 + (link < 0.37 ? -0.25 : 0.25) * (1.0 - bar) * float3(0.0, 0.3, 1.0));
                }
                else if (kind == 9.0) glow = Screen_(i.uv.zw) * (0.35 + 0.65 * _ScrapNow.y);
                else if (kind == 10.0) // the hall's concrete
                {
                    float g = Value(p.xz * 0.8) * 0.5 + Value(p.xz * 5.0) * 0.5;
                    albedo *= 0.7 + 0.5 * g; rough = 0.55 + 0.35 * g;
                }

                float3 c = kind == 9.0 ? glow : Lit(p, n, v, albedo, metal, saturate(rough), shadow, open) + glow;
                if (kind == 6.0) c += albedo * (float3(1.0, 0.2, 0.12) * saturate(0.5 - p.x * 0.08) + float3(0.12, 0.35, 1.0) * saturate(0.5 + p.x * 0.08)) * 0.35 * _ScrapNow.y;
                return float4(ScrapOut(Hazy(c, p)), 1.0);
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
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
