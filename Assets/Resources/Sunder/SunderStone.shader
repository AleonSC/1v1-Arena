// Everything solid in the void: stone, bone and crystal, drawn with ink. Every flat has one way it faces and knows how far it is to
// its own edges, so that those can be inked too. SunderStage.cs cuts the meshes.
//   color = the stone as the eye picks it, a: 0 stone, 0.5 stone with fire in its cracks, 1 fire itself
//   uv  = the way out at this corner, for the line round it, and how far it is to the nearest edge of its flat (1000: none)
//   uv1 = the middle of the bit it belongs to, and a number of that bit's own. What is broken flies apart by these
Shader "Arena/Sunder Stone"
{
    Properties
    {
        _Thin ("Gone nearer than x to the eye, whole beyond y. For bits, which mustn't hide the fight", Vector) = (0, 0, 0, 0)
        _Break ("How long ago it broke, in seconds (0: it is whole), and how long the bits last", Vector) = (0, 1, 0, 0)
        _BreakAt ("Where it was hit", Vector) = (0, 0, 0, 0)
        _BreakWay ("How fast what broke it was going", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #include "Sunder.cginc"

    float4 _Thin, _Break, _BreakAt, _BreakWay;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float4 uv : TEXCOORD0; float4 bit : TEXCOORD1; };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 normal : TEXCOORD1; half4 color : COLOR; };

    float3 Turned(float3 v, float3 axis, float s, float c) { return v * c + cross(axis, v) * s + axis * (dot(axis, v) * (1 - c)); }

    void Place(appdata v, out float3 world, out float3 normal, out float3 outward)
    {
        world = mul(unity_ObjectToWorld, v.vertex).xyz;
        normal = mul((float3x3)unity_ObjectToWorld, v.normal); outward = mul((float3x3)unity_ObjectToWorld, v.uv.xyz);
        [branch] if (_Break.x > 0) // it cracks outwards from where it was hit, flies apart, tumbles and is gone
        {
            float3 from = v.bit.xyz - _BreakAt.xyz, luck = float3(frac(v.bit.w * 7.31), frac(v.bit.w * 13.7), frac(v.bit.w * 29.3)) * 2 - 1;
            float far = length(from), t = max(_Break.x - far * 0.016, 0), slow = (1 - exp(-t * 1.5)) / 1.5;
            float3 way = from / max(far, 0.5) + luck * 0.45, axis = normalize(luck.zxy + float3(0.01, 0.3, 0.02));
            float turn = t * (1.2 + 3.4 * frac(v.bit.w * 3.7)), s = sin(turn), c = cos(turn), left = 1 - smoothstep(0.45, 1, _Break.x / _Break.y - 0.25 * frac(v.bit.w * 5.1) + 0.12);
            world = v.bit.xyz + Turned(world - v.bit.xyz, axis, s, c) * left + (way * lerp(13, 4, saturate(far / 14)) + _BreakWay.xyz * (0.55 * saturate(1 - far / 16)) - float3(0, 1.2, 0) * t) * slow;
            normal = Turned(normal, axis, s, c); outward = Turned(outward, axis, s, c) * left;
        }
    }

    // In a fine grain of holes, so that nothing has to be drawn in order.
    void Thinned(float4 pos, float3 world)
    {
        if (_Thin.y > 0) clip(smoothstep(_Thin.x, _Thin.y, distance(_WorldSpaceCameraPos, world)) - 0.004 - 0.99 * frac(52.9829189 * frac(dot(pos.xy, float2(0.06711056, 0.00583715)))));
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Cull Back

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(appdata v)
            {
                v2f o;
                float3 normal, outward;
                Place(v, o.world, normal, outward);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = float4(normal, v.uv.w);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                Thinned(i.pos, i.world);
                float3 n = normalize(i.normal.xyz), to = _WorldSpaceCameraPos - i.world, key = Key(i.world);
                float off = length(to), side = i.normal.w, pixel = off / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y); // half of one, in metres
                float3 v = to / off, a = normalize(abs(n.y) > 0.8 ? float3(1, 0, 0.3) : cross(n, float3(0, 1, 0))), b = cross(n, a);
                float2 q = float2(dot(i.world, a), dot(i.world, b));
                // Two tones with a torn edge between them.
                float rough = Clouds(q * 0.42) * 0.65 + Noise(q * 2.3) * 0.35, l = dot(n, key) + (rough - 0.5) * 0.50, e = max(0.012, pixel * 0.12), lit = Hard(l - 0.16, e), dim = Hard(l + 0.22, e);
                float3 c = lerp(i.color.rgb * SHADE * lerp(0.34, 0.80, dim) * (0.85 + 0.3 * (n.y * 0.5 + 0.5)), i.color.rgb * KEY, lit);
                c *= 0.86 + 0.26 * Hard(Clouds(q * 0.23 + 7) - 0.5, 0.02);
                float near = saturate(1 - off / 75), h = frac((q.x * 0.55 + q.y) * 2.2 + Noise(q * 0.8) * 0.5), strokes = Hard(Noise(q * float2(0.9, 0.35) + 3) - 0.46, 0.05); // of the pen, in the half light
                c *= 1 - 0.55 * near * dim * (1 - lit) * strokes * Hard(0.16 - abs(h - 0.5), 0.05);
                c *= 1 - 0.75 * Hard(0.008 + pixel * 0.05 - abs(Clouds(q * 0.30 + 21) - 0.5), 0.004 + pixel * 0.05) * near; // cracks
                float glass = _SunderStage.z;
                [branch] if (glass > 0.5) // crystal: lit from inside, every flat a different strength, with the back edges showing through
                {
                    float f = H3(floor(n * 9 + 50)), through = pow(1 - abs(dot(n, v)), 2);
                    float2 r = q + v.xz * 2.4;
                    float bar = Hard(Noise(float2(r.x * 0.55 + f * 9, r.y * 0.05)) - 0.60, 0.03), thin = Hard(0.05 - abs(frac(r.x * 0.21 + f) - 0.5), 0.02);
                    c = lerp(LOW * 0.35, MID * 0.55, smoothstep(0.15, 0.95, f * 0.7 + 0.5 * lit)) * i.color.rgb * 1.5;
                    c = lerp(c, MID * 1.05, bar * 0.55); c = lerp(c, HOT, thin * bar * 0.8); c += MID * through * 0.35;
                    c = lerp(c, HOT, Hard(pow(saturate(dot(reflect(-v, n), key)), 6) - 0.5, 0.05) * 0.85);
                }
                // What the two of them burn lights it up, as hard.
                for (int k = 0; k < 2; k++)
                {
                    float3 from = _SunderBlast[k].xyz - i.world;
                    float far = length(from), reach = saturate(1 - far / 30);
                    c += (i.color.rgb * 0.8 + 0.08) * _SunderFlare[k].rgb * (_SunderBlast[k].w * (glass > 0.5 ? 0.5 : 1) * reach * reach * (1.5 * Hard(dot(n, from / max(far, 0.05)) + (rough - 0.5) * 0.5 - 0.12, e) + 0.2));
                }
                c += i.color.rgb * Lamps(i.world, n) * 0.6;
                if (i.color.a > 0.75) c = lerp(MID, HOT, Hard(Clouds(q * 0.9 + _SunderSun.w * 0.25) - 0.46, 0.03));
                else if (i.color.a > 0.25)
                {
                    float r = abs(Clouds(q * 0.17 + 3) - 0.5), k2 = 0.014 + 0.018 * Noise(q * 0.3);
                    c = lerp(c, LOW, Hard(k2 * 2.2 - r, 0.003 + pixel * 0.02)); c = lerp(c, MID, Hard(k2 * 1.3 - r, 0.003 + pixel * 0.02)); c = lerp(c, HOT, Hard(k2 * 0.55 - r, 0.002 + pixel * 0.02));
                }
                // Its edges: a light one on the side the light is, ink on the edge itself.
                float w = max(0.035, pixel * 1.5) * (0.55 + 0.9 * Noise(q * 0.8 + 5)), gleam = glass > 0.5 ? 1 : lit;
                c = lerp(c, lerp(KEY * (i.color.rgb + 0.25), HOT, glass), gleam * Hard(w * 3.2 - side, pixel) * lerp(0.75, 0.35 + 0.35 * near, glass));
                c = lerp(c, glass > 0.5 ? lerp(HOT, MID, 0.3) : DEEP * 0.25, Hard(w * (glass > 0.5 ? 0.7 : 1.1) - side, pixel * 0.8));
                return Out(Stage(Haze(c, i.world)), 1);
            }
            ENDCG
        }

        Pass // the ink round it: the same again, a little bigger, and only what is turned away
        {
            Cull Front

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            v2f vert(appdata v)
            {
                v2f o;
                float3 normal, outward;
                Place(v, o.world, normal, outward);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                float ink = min(0.0042 / abs(UNITY_MATRIX_P[1][1]) * o.pos.w, 0.30);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world + outward * ink, 1));
                o.normal = 0;
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                Thinned(i.pos, i.world);
                float3 c = i.color.a > 0.75 ? LOW : DEEP * 0.22;
                return Out(Stage(lerp(c, Haze(c, i.world), 0.7)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
