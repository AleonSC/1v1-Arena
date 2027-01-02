// What they fall into.
Shader "Arena/Quiz Slime"
{
    Properties
    {
        _Splash ("Where somebody or something went in (x, z), how long ago, how big", Vector) = (0, 0, 99, 0)
        _Plip ("The same, of a bolt", Vector) = (0, 0, 99, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiz.cginc"

            float4 _Splash, _Plip;

            // A ring that runs outwards, and a dent that fills up again.
            float Ring(float2 p, float4 s)
            {
                if (s.w <= 0 || s.z > 6) return 0;
                float d = length(p - s.xy), front = s.z * 1.5, fade = exp(-s.z * 1.1) / (1 + d * 1.2);
                return s.w * fade * (sin((d - front) * 9) * smoothstep(front + 0.25, front - 0.1, d) * 0.5 - 0.9 * exp(-d * d * 7 / (0.6 + s.z)) * exp(-s.z * 3));
            }

            float High(float2 p)
            {
                float t = _Time.y;
                float h = sin(p.x * 2.1 + t * 0.7 + sin(p.y * 1.7 + t * 0.5)) * 0.020 + sin(p.y * 3.3 - t * 0.9 + p.x * 1.4) * 0.014 + sin((p.x - p.y) * 5.2 + t * 1.3) * 0.006;
                return h + 0.16 * Ring(p, _Splash) + 0.05 * Ring(p, _Plip);
            }

            float2 Dice(float2 c) { return frac(sin(float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3)))) * 43758.5453); }

            // Bubbles come up, swell and burst. xy: how it leans there, z: how much of one is here.
            float3 Bubble(float2 p, float many)
            {
                float2 cell = floor(p * many), at = frac(p * many);
                float2 r = Dice(cell);
                float t = _Time.y * (0.16 + 0.12 * r.x) + r.y * 7, turn = floor(t), life = frac(t);
                float2 q = Dice(cell + turn * 17.3);
                if (q.x > 0.55) return 0;
                float size = (0.10 + 0.17 * q.y) * smoothstep(0, 0.6, life) * step(life, 0.94);
                float2 d = at - (0.32 + 0.36 * Dice(cell + turn * 5.1 + 3));
                float k = length(d) / max(size, 1e-3);
                return k < 1 ? float3(d / max(size, 1e-3) * k, 1) : 0;
            }

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 at = mul(unity_ObjectToWorld, v.vertex);
                at.y += High(at.xz);
                o.world = at.xyz;
                o.pos = mul(UNITY_MATRIX_VP, at);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                const float e = 0.02;
                float h = High(p);
                float2 lean = float2(High(p + float2(e, 0)) - h, High(p + float2(0, e)) - h) / e;
                float3 b = Bubble(p, 2.6), s = Bubble(p + 3.7, 5.5);
                lean -= (b.xy * 0.9 + s.xy * 0.7);
                half3 n = normalize(half3(-lean.x, 1, -lean.y)), view = normalize(_WorldSpaceCameraPos - i.world), r = reflect(-view, n);
                half facing = saturate(dot(n, view));
                half3 deep = half3(0.05, 0.42, 0.015), thin = half3(0.30, 1.05, 0.06);
                half3 c = lerp(deep, thin, saturate(0.45 + h * 9 + 0.35 * (1 - facing) + 0.25 * max(b.z, s.z)));
                c *= 0.55 + 0.45 * _QuizHouse.a;
                c += Studio(half3(r.x, abs(r.y), r.z)) * (0.05 + 0.55 * pow(1 - facing, 4));
                c += half3(1.6, 1.6, 1.2) * pow(saturate(dot(r, KEY)), 90) * _QuizHouse.rgb;
                c *= smoothstep(0.86, 0.60, i.world.z) * 0.35 + 0.65; // darker under the stage
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
