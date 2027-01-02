// The town of Spray Rush, and what moves about in it. Every face works out for itself what it is made of, whose paint is on it and whose has drifted over
// from next door, from one small 3D texture that holds the town (see VoxelView). So painting a block only changes one byte.
Shader "Arena/Spray Town"
{
    Properties
    {
        [NoScaleOffset] _SprayCells ("Town", 3D) = "" {}
        [NoScaleOffset] _SprayOpen ("Open air", 3D) = "" {}
        [NoScaleOffset] _SprayRed ("Red light", 3D) = "" {}
        [NoScaleOffset] _SprayBlue ("Blue light", 3D) = "" {}
        [NoScaleOffset] _SprayNoise ("Noise", 2D) = "gray" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Spray.cginc"
            #include "AutoLight.cginc"

            UNITY_DECLARE_TEX3D(_SprayCells); // a byte for each block: what it is, plus 64 times whose it is (0 nobody, 1 red, 2 blue)

            float4 _SprayOwn;                 // how many blocks these are along x, z and y. w: 1 if they move, 0 if they are the town

            // As in Voxels.cs.
            static const float CONCRETE = 1.0, PLASTER = 2.0, BRICK = 3.0, WINDOW = 4.0, WOOD = 5.0, METAL = 6.0, TRIM = 7.0, LEAVES = 8.0, PAD = 9.0,
                RIB = 10.0, RIB2 = 11.0, RIB3 = 12.0, CAR = 13.0, RAIL = 14.0, BULB = 15.0, CLOTH = 16.0, CLOTH2 = 17.0, BELT = 18.0, PIPE = 19.0, VENT = 20.0, CLOCK = 21.0, TUBE = 22.0;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;   // across the face
                float3 cell : TEXCOORD1; // the block it belongs to
                float4 shade : TEXCOORD2; // how shut in each of its corners is: low left, low right, high left, high right
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 cell : TEXCOORD3;
                float4 shade : TEXCOORD4;
                float3 own : TEXCOORD5;  // where it is among its own blocks
                SHADOW_COORDS(6)
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal;
                o.own = v.vertex.xyz;
                o.uv = v.uv; o.cell = v.cell; o.shade = v.shade;
                TRANSFER_SHADOW(o)
                return o;
            }

            bool Is(float block, float what) { return abs(block - what) < 0.5; }

            // x: what a block is (0 is air), y: whose, -1 if nobody's.
            float2 What(float3 cell)
            {
                float v = floor(UNITY_SAMPLE_TEX3D_LOD(_SprayCells, (cell.xzy + 0.5) / _SprayOwn.xyz, 0).r * 255.0 + 0.5), who = floor(v / 64.0);
                return float2(v - who * 64.0, who - 1.0);
            }

            // What lies past one edge of a face. x: 1 if this paint carries on there, y: whose other paint is right there or -1, z: 1 if it's a drop.
            float3 Past(float3 cell, float3 way, float3 out_, float who)
            {
                float2 beside = What(cell + way), corner = What(cell + way + out_);
                float solid = corner.x > 0.5 ? corner.y : beside.x > 0.5 ? beside.y : who;
                return float3(solid == who ? 1.0 : 0.0, solid == who ? -1.0 : solid, beside.x < 0.5 ? 1.0 : 0.0);
            }

            // 1 on a line `wide` across around x = 0. pixel: how much x changes in one.
            float Line(float x, float wide, float pixel) { return saturate((wide * 0.5 - abs(x)) / max(pixel, 1e-5) + 0.5) * saturate(wide / max(pixel, 1e-5)); }

            // Specks of paint. uv in blocks; much: 0 none, 1 everywhere.
            float Specks(float2 uv, float seed, float many, float2 size, float much, float pixel)
            {
                float2 at = uv * many, cell = floor(at);
                float3 h = Hash3(float3(cell, seed));
                float r = lerp(size.x, size.y, h.z * h.z);
                float dot_ = 1.0 - smoothstep(r - pixel * many, r + pixel * many, length(at - cell - lerp(r, 1.0 - r, h.xy)));
                return dot_ * step(Hash1(float3(cell.yx, seed + 5.0)), much) * saturate(size.y / (pixel * many));
            }

            // Three drips from the top edge of a face, above 0 inside one.
            float Drips(float2 uv, float3 cell)
            {
                float best = -1.0, y = 1.0 - uv.y;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float3 h = Hash3(cell * 1.7 + k * 9.3);
                    float x = abs(uv.x - lerp(0.1, 0.9, h.x)), l = lerp(0.25, 0.95, h.y), w = 0.022 * lerp(0.7, 1.3, h.z);
                    best = max(best, y < l ? w * (1.0 + 0.25 * smoothstep(l - 0.2, l, y)) - x : w * 1.25 - length(float2(x, y - l)));
                }
                return best;
            }

            // Something laid over the rest: how much of it, its colour, and how much it shines.
            void Lay(float much, float3 colour, float shine, inout float3 c, inout float e) { c = lerp(c, colour, much); e = lerp(e, shine, much); }

            // 1 inside a box round mid.
            float Pane(float2 uv, float2 mid, float2 half_, float pixel) { float2 in_ = saturate((half_ - abs(uv - mid)) / pixel + 0.5); return in_.x * in_.y; }
            float Spot(float2 uv, float2 mid, float r, float pixel) { return saturate((r - length(uv - mid)) / pixel + 0.5); }

            // Which way a conveyor goes, as SprayMap.Drift: the one along x has a kerb on both sides of it.
            float3 Drift(float3 cell)
            {
                bool along = Is(What(cell + float3(0, 0, 1)).x, TRIM) && Is(What(cell - float3(0, 0, 1)).x, TRIM);
                float2 half_ = _SprayOwn.xy * 0.5;
                return along ? float3(cell.z < half_.y ? 1.0 : -1.0, 0, 0) : float3(0, 0, cell.x < half_.x ? 1.0 : -1.0);
            }

            // What only the train yard, the docks, the funfair and the factory have.
            void Fitted(float block, bool side, float2 uv, float3 cell, float pixel, inout float3 c, inout float e, inout float2 bump)
            {
                if (Is(block, RIB) || Is(block, RIB2) || Is(block, RIB3))
                {
                    c = Is(block, RIB) ? float3(0.107, 0.150, 0.332) : Is(block, RIB2) ? float3(0.195, 0.107, 0.262) : float3(0.072, 0.181, 0.202);
                    float wave = (side ? uv.x * 10.0 : uv.y * 6.0) * 3.14159 * (side ? 1.0 : 2.0), clear_ = saturate(1.5 - pixel * 16.0);
                    c *= 1.0 + 0.16 * clamp(2.0 * sin(wave), -1.0, 1.0) * clear_;
                    if (side) bump.x = -0.5 * cos(wave) * clear_; else bump.y = -0.5 * cos(wave) * clear_;
                }
                else if (Is(block, CAR))
                {
                    c = float3(0.072, 0.069, 0.150);
                    if (!side) return;
                    float3 h = Hash3(cell + 3.7);
                    Lay(Pane(uv, float2(0.5, 0.49), float2(0.40, 0.35), pixel), float3(0.0075, 0.006, 0.023), 0.0, c, e);
                    Lay(Pane(uv, float2(0.5, 0.49), float2(0.36, 0.29), pixel) * (1.0 - Line(uv.x - 0.5, 0.03, pixel)), _SprayLit.rgb, h.x > 0.3 ? 0.20 : 0.03, c, e);
                }
                else if (Is(block, RAIL))
                {
                    c = float3(0.042, 0.033, 0.080);
                    if (side) return;
                    Lay(1.0 - step(0.4, frac(uv.y * 3.0)), float3(0.018, 0.014, 0.037), 0.0, c, e);
                    Lay(Line(uv.x - 0.5, 0.2, pixel), float3(0.275, 0.305, 0.527), 0.03, c, e);
                }
                else if (Is(block, BULB))
                {
                    c = float3(0.019, 0.016, 0.045);
                    float2 at = float2(uv.x < 0.5 ? 0.28 : 0.72, uv.y < 0.5 ? 0.28 : 0.72);
                    Lay(Spot(uv, at, 0.12, pixel), _SprayLamp.rgb, 0.7, c, e);
                }
                else if (Is(block, CLOTH)) c = float3(0.434, 0.361, 0.658);
                else if (Is(block, CLOTH2)) c = float3(0.030, 0.019, 0.076);
                else if (Is(block, BELT))
                {
                    c = float3(0.019, 0.017, 0.040);
                    if (side) return;
                    float3 way = Drift(cell);
                    float2 on = abs(way.x) > 0.5 ? float2(uv.y, uv.x * way.x) : float2(uv.x, uv.y * way.z); // across it, and along
                    float chevron = frac(on.y * 2.0 + abs(on.x - 0.5) * 0.8 - _Time.y * 3.5 * 2.0);
                    Lay(lerp(1.0 - step(0.16, chevron), 0.16, saturate(pixel * 8.0 - 0.5)), _SprayEdge.rgb, 0.10, c, e);
                }
                else if (Is(block, PIPE))
                {
                    c = float3(0.102, 0.133, 0.238) * (1.25 - 1.3 * abs(uv.y - 0.5));
                    float ring = 1.0 - step(0.07, min(uv.x, 1.0 - uv.x));
                    c *= 1.0 - 0.45 * ring; bump.y = -1.2 * (uv.y - 0.5);
                }
                else if (Is(block, VENT))
                {
                    c = float3(0.018, 0.014, 0.037);
                    if (!side) Lay(smoothstep(0.46, 0.40, length(uv - 0.5)), _SprayLamp.rgb, 0.9, c, e);
                }
                else if (Is(block, TUBE)) { c = float3(0.025, 0.021, 0.058); Lay(Spot(uv, 0.5, 0.20, pixel), _SprayEdge.rgb, 0.8, c, e); }
                else if (Is(block, CLOCK))
                {
                    c = float3(0.023, 0.019, 0.051);
                    if (!side) return;
                    Lay(Spot(uv, 0.5, 0.45, pixel), float3(1.0, 0.871, 0.578), 0.55, c, e);
                    Lay(max(Pane(uv, float2(0.5, 0.68), float2(0.03, 0.18), pixel), Pane(uv, float2(0.63, 0.5), float2(0.13, 0.03), pixel)), float3(0.010, 0.007, 0.027), 0.0, c, e);
                }
            }

            // What the town is made of when nobody has painted it. c: colour, e: how much it shines, bump: how it tilts across the face.
            void Bare(float block, bool side, float2 uv, float3 cell, float4 drop, float4 edge, float cloud, float pixel, out float3 c, out float e, out float2 bump)
            {
                e = 0.0; bump = 0.0;
                c = float3(0.1022, 0.0931, 0.2159); // plaster and window walls
                if (Is(block, CONCRETE)) c = float3(0.0685, 0.0612, 0.1384);
                else if (Is(block, BRICK))
                {
                    c = float3(0.0823, 0.0595, 0.1500);
                    if (side)
                    {
                        float row = floor(uv.y * 5.0);
                        float2 in_ = float2(frac(uv.x * 2.5 + 0.5 * fmod(row, 2.0) + 0.03), frac(uv.y * 5.0));
                        c *= 1.0 - 0.4 * max(Line(in_.x - 0.03, 0.06, pixel * 2.5), Line(in_.y - 0.06, 0.12, pixel * 5.0));
                        c *= 1.0 + saturate(1.5 - pixel * 8.0) * 0.28 * (Hash1(float3(floor(uv.x * 2.5 + 0.5 * fmod(row, 2.0) + 0.03), row, cell.x + cell.z * 3.0 + cell.y * 7.0)) - 0.5);
                    }
                }
                else if (Is(block, WOOD)) c = float3(0.1022, 0.0685, 0.1221) * (1.0 - 0.55 * Line(frac(uv.y * 3.0) - 0.05, 0.08, pixel * 3.0));
                else if (Is(block, METAL))
                {
                    c = float3(0.0742, 0.0976, 0.1878);
                    float clear_ = saturate(1.5 - pixel * 24.0), wave = uv.x * 16.0 * 3.14159;
                    if (side) { c *= 1.0 + 0.14 * sin(wave) * clear_; bump.x = -0.55 * cos(wave) * clear_; }
                }
                else if (Is(block, TRIM))
                {
                    c = float3(0.0252, 0.0222, 0.0578);
                    if (!side) // a thin neon tube along the edge of the roof
                    {
                        float4 kept = 1.0 - drop * step(edge, 0.088); // stops where another one crosses it
                        float4 tube = float4(Line(edge.x - 0.1, 0.034, pixel), Line(edge.y - 0.1, 0.034, pixel), Line(edge.z - 0.1, 0.034, pixel), Line(edge.w - 0.1, 0.034, pixel)) * drop;
                        float k = drop.x + drop.y + drop.z + drop.w > 3.5 ? 0.0 : max(max(tube.x, tube.y) * kept.z * kept.w, max(tube.z, tube.w) * kept.x * kept.y);
                        c = lerp(c, _SprayEdge.rgb, k); e = 0.42 * k;
                    }
                }
                else if (Is(block, LEAVES)) { c = float3(0.0284, 0.0685, 0.0844) * (1.0 + cloud * 0.6); bump = float2(cloud, -cloud) * 0.5; }
                else if (Is(block, WINDOW) && side)
                {
                    float2 mid = abs(uv - float2(0.5, 0.49)), pane = 0.5 * float2(0.64, 0.66);
                    float frame = saturate((0.5 * max(0.72 - mid.x * 2.0, 0.0)) / pixel) * saturate((0.5 * max(0.74 - mid.y * 2.0, 0.0)) / pixel);
                    float glass = saturate((pane.x - mid.x) / pixel + 0.5) * saturate((pane.y - mid.y) / pixel + 0.5) * (1.0 - max(Line(uv.x - 0.5, 0.03, pixel), Line(uv.y - 0.485, 0.03, pixel)));
                    c = lerp(c, float3(0.0123, 0.0103, 0.0296), frame);
                    float3 h = Hash3(cell + 3.7);
                    bool lit = h.x > 0.76;
                    float curtain = step(uv.x, 0.30 + 0.16 * h.y);
                    c = lerp(c, lit ? (curtain > 0.5 ? _SprayCurtain.rgb : _SprayLit.rgb) : float3(0.0070, 0.0103, 0.0395), glass);
                    e = lit ? glass * (0.13 - 0.09 * curtain) : 0.0;
                }
                else if (Is(block, PAD))
                {
                    c = float3(0.5776, 1.0, 0.0232); e = side ? 0.12 : 0.5;
                    float in_ = saturate((0.34 - abs(uv.x - 0.5)) / pixel), up = frac((uv.y - abs(uv.x - 0.5) * 0.8) * 2.0 - _Time.y * 0.9);
                    float k = side ? 0.0 : in_ * saturate((0.22 - abs(up - 0.5)) / (pixel * 2.0) + 0.5);
                    c = lerp(c, float3(0.0052, 0.0070, 0.0024), k); e *= 1.0 - k;
                }
                else if (block > 9.5) Fitted(block, side, uv, cell, pixel, c, e, bump);
            }

            // Glowing paint over whatever is there. a: how much of it, hot: how thick.
            void Spray(float who, float a, float hot, inout float3 c, inout float e)
            {
                float3 paint = who < 0.5 ? lerp(RED, REDHOT, hot * 0.3) : lerp(BLUE, BLUEHOT, hot * 0.25);
                c = lerp(c, paint, saturate(a * 1.6));
                e = max(e * (1.0 - a), a * (0.24 + 0.76 * hot));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 out_ = round(i.normal), up = abs(out_.y) > 0.5 ? float3(0, 0, 1) : float3(0, 1, 0), right = cross(out_, up), cell = round(i.cell);
                bool side = abs(out_.y) < 0.5;
                float2 uv = i.uv, step_ = fwidth(uv);
                float pixel = max(max(step_.x, step_.y), 1e-4);
                float2 self = What(cell);
                float block = self.x, who = self.y;
                float3 l = Past(cell, -right, out_, who), r = Past(cell, right, out_, who), d = Past(cell, -up, out_, who), t = Past(cell, up, out_, who);
                float4 edge = float4(uv.x, 1.0 - uv.x, uv.y, 1.0 - uv.y), drop = float4(l.z, r.z, d.z, t.z);

                // Noise that runs on from block to block, but not from wall to wall.
                float2 at = float2(dot(i.own, right), dot(i.own, up)) + frac(dot(cell, abs(out_)) * float2(0.37, 0.61)) * 7.0;
                float2 drift = (tex2D(_SprayNoise, at * 0.061).rg - 0.5) * 0.9;
                float wide = tex2D(_SprayNoise, at * 0.75 + drift).r * 2.4 - 1.2, broad = tex2D(_SprayNoise, at * 1.02 + drift + 0.31).r * 2.4 - 1.2;
                float ragged = tex2D(_SprayNoise, at * 1.5 + 0.67).r * 2.4 - 1.2, fine = tex2D(_SprayNoise, at * 1.8 + 0.13).g * 2.0 - 1.0;

                float3 c; float e; float2 bump;
                Bare(block, side, uv, cell, drop, edge, ragged, pixel, c, e, bump);
                if (e <= 0.0) c *= 1.0 + fine * 0.14 + broad * 0.2;

                if (who >= 0.0)
                {
                    // Solid in the middle, ragged where it stops, and in waves from the can going back and forth.
                    float4 in_ = edge + float4(l.x, r.x, d.x, t.x);
                    float2 near = float2(min(in_.x, in_.y), min(in_.z, in_.w));
                    float deep = near.x < 0.22 && near.y < 0.22 ? 0.22 - length(0.22 - near) : min(near.x, near.y);
                    float a = smoothstep(-0.01, 0.15, min(deep, 0.5) + ragged * 0.10) * (0.90 + 0.10 * fine);
                    float passes = 0.5 + 0.5 * sin((at.y * 3.2 + wide * 0.20) * 6.28318);
                    Spray(who, a, saturate(0.10 + 0.24 * passes + 0.17 * broad) * a, c, e);
                }
                else if (!Is(block, PAD) && !Is(block, VENT))
                {
                    // Mist and specks that have drifted over from the paint next door...
                    float4 whose = float4(l.y, r.y, d.y, t.y), reach = pow(saturate(1.0 - edge / 0.42), 1.7) * step(0.0, whose);
                    float a = max(max(reach.x, reach.y), max(reach.z, reach.w));
                    float from = reach.x >= a ? whose.x : reach.y >= a ? whose.y : reach.z >= a ? whose.z : whose.w;
                    if (a > 0.0)
                    {
                        float much = saturate((a - 0.05 - 0.25 * abs(ragged)) * 1.6), seed = dot(cell, float3(1.0, 7.0, 13.0)) + dot(out_, float3(2.0, 3.0, 5.0));
                        float dots = max(Specks(uv, seed, 9.0, float2(0.05, 0.13), much * 0.7, pixel), Specks(uv, seed + 3.0, 21.0, float2(0.10, 0.26), much, pixel));
                        Spray(from, saturate(a * (0.42 + 0.3 * fine) + dots * 0.8), 0.0, c, e);
                    }
                    // ...and what runs down from the paint above.
                    if (side && t.z < 0.5 && t.y >= 0.0)
                    {
                        float a2 = smoothstep(-0.008 - pixel, 0.006 + pixel, Drips(uv, cell + out_ * 0.3));
                        Spray(t.y, a2, a2 * 0.35, c, e);
                    }
                }

                // The joints between blocks, and edges that catch the light from round the corner.
                float joint = 1.0 - smoothstep(0.004, 0.009 + pixel, min(min(edge.x, edge.y), min(edge.z, edge.w)));
                joint *= saturate(0.03 / pixel);
                c *= 1.0 - 0.45 * joint; e *= 1.0 - 0.5 * joint;
                float4 round_ = drop * (1.0 - smoothstep(0.0, 0.035, edge));
                float3 n = normalize(out_ + right * (bump.x + round_.y - round_.x) + up * (bump.y + round_.w - round_.z));
                n = mul((float3x3)unity_ObjectToWorld, n); out_ = mul((float3x3)unity_ObjectToWorld, out_); // from here on it's about where things are

                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float shut = lerp(lerp(i.shade.x, i.shade.y, uv.x), lerp(i.shade.z, i.shade.w, uv.x), uv.y);
                float3 in_town = (i.world + out_ * 0.5).xzy / _SpraySize.xyz;
                float2 open = UNITY_SAMPLE_TEX3D_LOD(_SprayOpen, in_town, 0).rg;
                float beyond = saturate(8.0 * max(max(-in_town.x, in_town.x - 1.0), max(-in_town.y, in_town.y - 1.0)));
                float sky = lerp(open.g / max(open.r, 0.05), 1.0, beyond);

                float3 light = MOONLIGHT * saturate(dot(n, _WorldSpaceLightPos0.xyz)) * SHADOW_ATTENUATION(i);
                light += lerp(_SprayLow.rgb, _SprayHigh.rgb, n.y * 0.5 + 0.5) * (0.35 + 0.65 * sky);
                light += _SprayGlow.rgb * exp(-max(i.world.y, 0.0) * 0.22) * 0.10 * (1.0 - 0.6 * n.y); // what is down there glows a little
                light *= shut;
                light += PaintLight(i.world, n, out_, eye, 0.35) * lerp(1.0, shut, 0.5) * 1.1 * (1.0 - beyond);
                c = c * (light + e * SHINE);
                return SprayOut(Hazy(c, i.world));
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow(appdata_base v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
