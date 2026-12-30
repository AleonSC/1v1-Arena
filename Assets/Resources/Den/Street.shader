// Everything that stands in the street outside the house or goes along it. See Street.cginc for its light, and Art/Den/street.py for what the corners say:
//   colour = paint; on windows alpha says which one it is, on lights how bright. uv = what it's made of (the kinds below), and how much of the sky it sees.
//   uv1 = on leaves where in the sprig it is; on people which limb it belongs to, and how high that's hinged; on cars where the middle of the wheel it's part of is, along and up; on houses how much of the light over the door it gets.
Shader "Arena/Street"
{
    Properties
    {
        _Tint ("Walls, paint, shirt", Color) = (1, 1, 1, 1)
        _Trim ("Front door, trousers", Color) = (1, 1, 1, 1)
        _Of ("A number of its own, 0 to 1; how much of it is there; what it is: 0 it stands, 1 a car, 2 somebody, 3 a dog; how hard it brakes", Vector) = (0, 1, 0, 0)
        _Walk ("How far through a step they are, or a wheel through a turn (radians); how far legs swing; how far elbows are bent; whether its lights are on", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Sides ("0: leaves, which have no back; 2: everything else", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Sides]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Street.cginc"

            #define SIDING 1
            #define SHINGLE 2
            #define LAWN 3
            #define TAR 4
            #define LEAVES 5
            #define BARK 6
            #define SHINY 7
            #define WINDOW 8
            #define CURTAIN 9
            #define LIT 10
            #define DOOR 11
            #define CARPAINT 12
            #define CARGLASS 13
            #define HEAD 14
            #define TAIL 15
            #define SKIN 16
            #define HAIR 17
            #define SHIRT 18
            #define TROUSERS 19
            #define SHOE 20
            #define PAVING 21

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Trim)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Of)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Walk)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float3 own : TEXCOORD3; // where on the model
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            // Turns p round an axis from left to right, so that what hangs down swings ahead.
            void Swing(inout float3 p, inout float3 n, float high, float deep, float a)
            {
                float s, c;
                sincos(a, s, c);
                float2 q = p.yz - float2(high, deep), m = n.yz;
                p.yz = float2(q.x * c + q.y * s, q.y * c - q.x * s) + float2(high, deep);
                n.yz = float2(m.x * c + m.y * s, m.y * c - m.x * s);
            }

            void Go(inout float3 p, inout float3 n, float2 limb, float4 walk, bool dog)
            {
                int on = (int)(limb.x + 0.5);
                float hinge = limb.y, side = on == 1 || on == 3 || on == 6 ? 1 : -1, s = sin(walk.x) * side, c = cos(walk.x) * side;
                if (dog)
                {
                    if (on == 6 || on == 7) Swing(p, n, hinge, p.z, s * walk.y); // each round its own top
                    if (on == 8) { float a = sin(walk.x * 1.7) * 0.5 * saturate((p.y - 0.44) * 6); p.x += a * 0.12; }
                    p.y += abs(cos(walk.x)) * 0.012;
                    return;
                }
                if (on == 3 || on == 4)
                {
                    float knee = hinge * 0.5, bend = (0.12 + walk.y * 1.7 * saturate(c + 0.15)) * step(0.01, walk.y);
                    if (p.y < 0.12) Swing(p, n, 0.08, 0, saturate(-s) * -0.35 * step(0.01, walk.y));
                    Swing(p, n, knee, 0, -bend * smoothstep(knee + 0.07, knee - 0.07, p.y));
                    Swing(p, n, hinge, 0, s * walk.y + bend * 0.25);
                }
                if (on == 1 || on == 2)
                {
                    float elbow = hinge - 0.27;
                    Swing(p, n, elbow, 0, walk.z * smoothstep(elbow + 0.06, elbow - 0.06, p.y));
                    Swing(p, n, hinge, 0, -s * walk.y * 0.9);
                }
                p.y += (abs(cos(walk.x)) - 0.6) * 0.09 * walk.y;
                p.z += saturate(p.y - 0.8) * walk.y * 0.12; // leaning into it
            }

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float4 of = UNITY_ACCESS_INSTANCED_PROP(Props, _Of), walk = UNITY_ACCESS_INSTANCED_PROP(Props, _Walk);
                float3 p = v.vertex.xyz, n = v.normal;
                if (of.z > 1.5) Go(p, n, v.uv1, walk, of.z > 2.5);
                else if (of.z > 0.5 && v.uv1.y > 0.1) Swing(p, n, v.uv1.y, v.uv1.x, -walk.x);
                o.own = p;
                o.world = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                if (abs(v.uv.x - LEAVES) < 0.5) o.world.xz += sin(_Time.y * float2(0.9, 1.1) + o.world.zx * 0.35 + p.y * 0.2) * (0.006 * p.y) + sin(_Time.y * 2.7 + o.world.xz * 2.3) * 0.012;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(n);
                o.uv = float4(v.uv, v.uv1);
                o.color = half4(GammaToLinearSpace(v.color.rgb), v.color.a); // whichever way the project is set, that's how a model's colours come in
                return o;
            }

            // How much of a line across the way there is at x, however far off: far away it's an even tone.
            half Line(float x, float wide)
            {
                float f = max(fwidth(x), 1e-4), d = abs(frac(x) - 0.5);
                return lerp(smoothstep(0.5 - wide - f, 0.5 - wide + f, d), wide * 2, saturate(f * 2 - 0.4));
            }

            // What the cars and whoever walks there leave of the light on the ground under them.
            half Under(float3 p)
            {
                half open = 1;
                for (int i = 0; i < 8; i++)
                {
                    float2 d = p.xz - _StreetCars[i].xz, way = float2(sin(_StreetCars[i].w), cos(_StreetCars[i].w));
                    d = abs(float2(d.x * way.y - d.y * way.x, dot(d, way))) - _StreetSizes[i].xy * 0.8;
                    open *= 1 - 0.8 * _StreetSizes[i].w * smoothstep(0.75, -0.1, length(max(d, 0)) + min(max(d.x, d.y), 0));
                }
                for (int j = 0; j < 10; j++) { float r = _StreetFolk[j].w; if (r > 0) open *= 1 - 0.6 * smoothstep(r, r * 0.2, length(p.xz - _StreetFolk[j].xz)); }
                return open;
            }

            // The lamps' light and the headlights'. shine: how much of them shows in it, small and bright. soft: light goes round it, as it does with leaves.
            half3 Lamps(float3 p, float3 n, float3 view, half soft, half hard, inout half3 shine)
            {
                half3 c = 0;
                for (int i = 0; i < 16; i++)
                {
                    float3 to = _StreetLamps[i].xyz - p;
                    float far = length(to);
                    if (far > 34) continue;
                    to /= far;
                    half fall = _StreetLamps[i].w * saturate(1.15 - far / 30) * smoothstep(-0.1, 0.5, to.y) / (3 + far * far);
                    c += SODIUM * (fall * 62 * saturate((dot(n, to) + soft) / (1 + soft)));
                    if (hard > 0) shine += SODIUM * (fall * 60 * pow(saturate(dot(n, normalize(to + view))), 20 + 200 * hard));
                }
                for (int j = 0; j < 8; j++)
                {
                    half on = _StreetSizes[j].z;
                    if (on <= 0) continue;
                    float2 way = float2(sin(_StreetCars[j].w), cos(_StreetCars[j].w));
                    float3 from = float3(_StreetCars[j].xyz) + float3(way.x, 0, way.y) * _StreetSizes[j].y + float3(0, 0.68, 0), to = from - p;
                    float ahead = -dot(to.xz, way), far = length(to);
                    if (ahead < 0.05 || far > 45) continue;
                    float2 off = float2(dot(to.xz, float2(way.y, -way.x)), to.y) / ahead;
                    half beam = exp(-off.x * off.x * 5) * smoothstep(-0.16, 0.04, off.y) * saturate(1.4 - far / 32);
                    c += half3(1, 0.86, 0.62) * (on * beam * 14 / (6 + far * far * 0.35) * saturate((dot(n, to / far) + 0.12 + soft) / (1.12 + soft)));
                }
                return c;
            }

            half4 frag (v2f i, fixed facing : VFACE) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float4 of = UNITY_ACCESS_INSTANCED_PROP(Props, _Of);
                int kind = (int)(i.uv.x + 0.5);
                float3 p = i.world, own = i.own, way = _WorldSpaceCameraPos - p, view = normalize(way);
                float far = length(way);
                // At either end of their way cars and people come out of nothing, dot by dot.
                if (of.y < 0.99) { float2 s = floor(i.pos.xy); clip(of.y - frac(52.9829189 * frac(dot(s, float2(0.06711056, 0.00583715)))) - 0.004); }
                float3 n = normalize(i.normal);
                half3 paint = i.color.rgb, tint = Lin(UNITY_ACCESS_INSTANCED_PROP(Props, _Tint).rgb), trim = Lin(UNITY_ACCESS_INSTANCED_PROP(Props, _Trim).rgb), glow = 0, shine = 0;
                half sky = i.uv.y, soft = 0, hard = 0, mirror = 0, seed = of.x;

                if (kind == LEAVES)
                {
                    float2 q = i.uv.zw;
                    float r = length(q), f = max(fwidth(q.x), fwidth(q.y));
                    if (r > 0.001 || f > 0) // pines are solid
                    {
                        // Six leaves in every sprig, until they get too small to tell apart.
                        float a = atan2(q.y, q.x) / 1.0472 + 0.5, turn = (frac(a) - 0.5) * 1.0472;
                        float leaf = min(0.34 * sin(3.1416 * saturate((r - 0.04) / 0.94)) - abs(sin(turn)) * r, 0.98 - r);
                        float few = saturate(f * 3 - 0.35);
                        clip(lerp(leaf, 0.72 - r, few));
                        paint *= lerp(0.8 + 0.4 * smoothstep(0, 0.05, abs(sin(turn)) * r) * frac(floor(a) * 0.618 + 0.5), 1, few);
                    }
                    soft = 0.45;
                }
                else if (kind == SIDING)
                {
                    half lap = frac(own.y / 0.17);
                    paint = tint * (0.93 + 0.14 * Noise(float2(floor(own.y / 0.17) * 7.3, (own.x + own.z) * 0.35 + seed * 40)));
                    paint *= 1 - 0.55 * Line(own.y / 0.17, 0.07);
                }
                else if (kind == SHINGLE)
                {
                    float row = floor(own.y / 0.12), along = (abs(n.x) > abs(n.z) ? p.z : p.x) / 0.32 + row * 0.5;
                    half fine = saturate(1.5 - far / 45);
                    paint *= lerp(1, (0.65 + 0.7 * Hash(float2(floor(along), row))) * (1 - 0.4 * Line(own.y / 0.12, 0.08)) * (1 - 0.3 * Line(along, 0.04)), fine);
                }
                else if (kind == LAWN)
                {
                    half near = saturate(1.3 - far / 22);
                    paint *= 0.62 + 0.5 * Noise(p.xz * 0.45) + 0.35 * Noise(p.xz * 2.1);
                    paint = lerp(paint, paint * half3(1.25, 1.05, 0.7), Noise(p.xz * 0.13 + 9) * 0.5);
                    if (near > 0) // blades, longer away from you than they're wide
                    {
                        half blades = Noise(p.xz * float2(31, 17)) * 0.6 + Noise(p.zx * float2(67, 41)) * 0.4;
                        paint *= lerp(1, 0.45 + 1.1 * blades, near);
                        n = normalize(n + float3(Noise(p.xz * 23) - 0.5, 0, Noise(p.xz * 23 + 40) - 0.5) * (0.9 * near));
                    }
                    sky *= Under(p);
                    soft = 0.2;
                }
                else if (kind == TAR || kind == PAVING)
                {
                    float2 q = p.xz - float2(-7.156, 20), hill = float2(-0.2756, 0.9613);
                    bool up = p.z > 22.6 && abs(dot(q, hill.yx * float2(1, -1))) < 9;
                    float along = up ? dot(q, hill) : p.x;
                    half near = saturate(1.4 - far / 26);
                    paint *= 0.78 + 0.3 * Noise(p.xz * 0.8) + 0.16 * Noise(p.xz * 3.7);
                    if (kind == PAVING) { if (of.x < 0.0001) paint *= 1 - 0.5 * Line(along / 1.52, 0.012); paint *= lerp(1, 0.86 + 0.28 * Noise(p.xz * 58), near); }
                    else
                    {
                        paint *= lerp(1, 0.55 + 0.9 * Noise(p.xz * 71), near);
                        half crack = abs(Noise(p.xz * 0.55 + 3) - 0.5) + abs(Noise(p.xz * 4) - 0.5) * 0.05;
                        paint *= 1 - 0.55 * smoothstep(0.016, 0.004, crack) * saturate(1.5 - far / 40);
                        hard = 0.12;
                        mirror = 0.10;
                    }
                    sky *= Under(p);
                }
                else if (kind == BARK) paint *= 0.55 + 0.9 * Noise(float2((own.x + own.z) * 22, own.y * 3.1));
                else if (kind == DOOR) { paint = trim; hard = 0.3; mirror = 0.25; }
                else if (kind == SHINY) { hard = 0.6; mirror = 0.5; }
                else if (kind == CARPAINT) { paint = tint; hard = 0.9; mirror = 1; }
                else if (kind == CARGLASS) { paint = half3(0.008, 0.010, 0.014); hard = 1; mirror = 1.6; }
                else if (kind == SHIRT) paint *= tint;
                else if (kind == TROUSERS) paint *= trim;
                else if (kind == SHOE) paint = seed > 0.5 ? half3(0.55, 0.52, 0.48) : half3(0.03, 0.028, 0.03);
                else if (kind == HAIR)
                {
                    half h = frac(seed * 7.13);
                    paint *= of.z > 2.5 ? (h < 0.35 ? half3(0.42, 0.24, 0.10) : h < 0.7 ? half3(0.035, 0.03, 0.03) : half3(0.62, 0.54, 0.42)) : h < 0.3 ? half3(0.018, 0.013, 0.012) : h < 0.55 ? half3(0.075, 0.034, 0.014) : h < 0.75 ? half3(0.36, 0.20, 0.07) : h < 0.88 ? half3(0.22, 0.05, 0.018) : half3(0.38, 0.37, 0.36);
                    soft = 0.2;
                }
                else if (kind == SKIN)
                {
                    half h = frac(seed * 3.77);
                    paint *= h < 0.35 ? half3(0.76, 0.46, 0.30) : h < 0.6 ? half3(0.56, 0.30, 0.17) : h < 0.8 ? half3(0.30, 0.14, 0.07) : half3(0.13, 0.055, 0.028);
                    soft = 0.3;
                }

                half still = of.z < 0.5 && kind != LEAVES ? 1 : 0;
                if (kind == WINDOW || kind == CURTAIN)
                {
                    // Who's at home, and what they've got on. It stays like that all evening.
                    half which = i.color.a * 64, h = Hash(float2(which * 3.1 + 1, seed * 97 + 5)), g = Hash(float2(which * 5.7, seed * 53 + 2));
                    bool tv = h > 0.88, on = h < 0.50 || tv;
                    half3 lamp = lerp(half3(1, 0.42, 0.12), half3(1, 0.66, 0.34), g) * (0.75 + 0.75 * frac(g * 7)) * (0.72 + 0.45 * Noise(own.xy * 1.3 + own.zy + which));
                    if (tv) { half t = _Time.y; lamp = half3(0.16, 0.34, 1.0) * (0.8 + 0.28 * sin(t * 6.1 + which) * sin(t * 2.3 + which * 1.7) + 0.2 * step(0.5, frac(t * 0.31 + g))); }
                    half cloth = kind == CURTAIN ? 1 : 0;
                    paint = cloth > 0 ? lerp(half3(0.34, 0.24, 0.16), half3(0.20, 0.22, 0.30), step(0.6, frac(g * 13))) * 0.7 : half3(0.01, 0.012, 0.02);
                    if (on) glow = lamp * (cloth > 0 ? half3(0.40, 0.30, 0.22) * (0.75 + 0.35 * sin((own.x + own.z) * 42)) : 1);
                    if (cloth < 1) { hard = 1; mirror = on ? 0.35 : 1.2; }
                    still = 0;
                }
                else if (kind == LIT) { glow = paint * (i.color.a * 4.5); paint = 0; }
                else if (kind == HEAD) { half4 walk = UNITY_ACCESS_INSTANCED_PROP(Props, _Walk); glow = half3(1, 0.9, 0.7) * (0.02 + 5 * walk.w * saturate(dot(n, view) * 1.2 + 0.2)); paint *= 0.3; hard = 1; mirror = 0.6; }
                else if (kind == TAIL) { half4 walk = UNITY_ACCESS_INSTANCED_PROP(Props, _Walk); glow = half3(1, 0.045, 0.02) * (0.7 * walk.w + 2.6 * of.w); paint *= 0.3; hard = 1; mirror = 0.5; }

                // What the sky gives: most from straight up, and warm from where the sun went.
                half west = saturate(dot(n, SUNSET) * 0.5 + 0.5);
                half3 light = (half3(0.28, 0.30, 0.60) * (0.35 + 0.65 * saturate(n.y * 0.5 + 0.5)) + half3(0.95, 0.42, 0.26) * (west * west * 0.85)) * sky + half3(0.05, 0.035, 0.05) * saturate(0.5 - n.y * 0.5);
                if (soft > 0.4) light += half3(0.5, 0.22, 0.12) * saturate(-dot(n, SUNSET)) * saturate(-dot(view, SUNSET)) * sky * 0.6; // through the leaves
                light += BULB * (i.uv.w * still * 1.3);
                light += Lamps(p, n, view, soft, hard, shine) * (0.4 + 0.6 * sky);
                half3 c = paint * light + glow;
                if (mirror > 0)
                {
                    half edge = pow(1 - saturate(dot(n, view)), 5);
                    c += Heaven(reflect(-view, n)) * ((0.05 + 0.75 * edge) * mirror * sky) + shine * ((0.04 + 0.4 * edge) * (hard + 0.2) * 3);
                }
                if (of.z > 1.5) c += paint * light * pow(1 - saturate(dot(n, view)), 3) * 0.5; // people stand out a little from what's behind them
                return half4(Calm(Haze(c, p)), 1);
            }
            ENDCG
        }
    }
}
