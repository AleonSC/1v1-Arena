// Post Haste, the second of three: what a brush leaves behind in the air. Strokes behind fists, blots, drops, a circle for a
// block that was aimed, and a glint on what is about to hit. PostsMarks.cs says where.
Shader "Hidden/Posts/Marks"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "PostsInk.cginc"

            float4x4 _PostsPicture, _PostsPlain;
            sampler2D_float _PostsShape;

            struct Corner { float4 at : POSITION; float4 color : COLOR; float4 spot : TEXCOORD0; float4 more : TEXCOORD1; };
            struct Way { float4 pos : SV_POSITION; float4 color : COLOR; float4 spot : TEXCOORD0; float4 more : TEXCOORD1; float3 seen : TEXCOORD2; float far : TEXCOORD3; };

            Way vert(Corner v)
            {
                Way o;
                o.pos = mul(_PostsPicture, float4(v.at.xyz, 1));
                float4 p = mul(_PostsPlain, float4(v.at.xyz, 1));
                o.seen = float3(p.xy, p.w);
                o.far = p.w;
                o.color = v.color; o.spot = v.spot; o.more = v.more;
                return o;
            }

            /// spot: across, up (or along), and what it is. more: how old (0 to 1), a number of its own, how soft it goes behind things.
            float4 frag(Way i) : SV_Target
            {
                float2 q = i.spot.xy;
                float kind = floor(i.spot.z + 0.5), age = i.more.x, own = i.more.y, r = length(q), a = 0;
                float there = tex2Dlod(_PostsShape, float4(i.seen.xy / i.seen.z * 0.5 + 0.5, 0, 0)).w;
                float free = there <= 0 || i.more.z <= 0 ? 1 : smoothstep(-i.more.z, i.more.z, there - i.far);
                if (kind == 0)
                {
                    // A stroke: hairs along it, that run dry
                    float hair = Fbm(float2(q.x * 9 + 3 + own, q.y * 2.4)), edge = smoothstep(1, 0.80, abs(q.x) + (hair - 0.48) * 0.6);
                    a = edge * smoothstep(0.30 + 0.5 * age, 0.37 + 0.5 * age, hair + 0.18 * (1 - abs(q.x))) * smoothstep(1, 0.72, age) * i.more.w * 0.94;
                }
                else if (kind == 1)
                {
                    // A blot
                    float2 u = q / max(r, 1e-4);
                    float R = (0.34 + 0.26 * Soft(u * 2.4 + own) + 0.34 * pow(Soft(u * 7 + own * 3), 3.5)) * smoothstep(0, 0.10, age + 0.03);
                    a = smoothstep(R, R - 0.05, r) * (0.75 + 0.4 * Fbm(q * 3 + own)) * smoothstep(1, 0.55, age);
                    float2 c = floor(q * 6 + own), f = frac(q * 6 + own) - 0.5;
                    float k = Grain(c + 37);
                    a = max(a, step(0.80, k) * smoothstep(0.34 * k, 0.30 * k, length(f)) * smoothstep(1, 0.5, r) * smoothstep(1, 0.55, age));
                }
                else if (kind == 2) a = smoothstep(1, 0.7, r) * 0.9;
                else if (kind == 4)
                {
                    // A glint: a white middle, four long rays and four short ones, with a line of ink round it like everything else
                    float turn = atan2(q.y, q.x) * 2, edge = 0.24 + 0.74 * pow(abs(cos(turn)), 14) + 0.26 * pow(abs(sin(turn)), 10);
                    float3 c = lerp(i.color.rgb, 1, smoothstep(0.55, 0.15, r / edge));
                    c = lerp(c, 0.07, smoothstep(0.80, 0.86, r / edge) * 0.85);
                    return float4(c, smoothstep(1, 0.94, r / edge) * smoothstep(1, 0.55, age) * i.color.a);
                }
                else if (kind == 5)
                {
                    // The same for a hook: a stroke that swings round the fist, from its thin tail below to its thick head on top. own: -1 is the other way round
                    float2 p = float2(q.x * own, q.y), head = float2(-0.05, 0.66);
                    float turn = atan2(p.y, -p.x), wide = lerp(0.03, 0.26, saturate((turn + 2) / 3.5));
                    float edge = wide - (turn > 1.495 ? length(p - head) : turn < -2 ? 1 : abs(r - 0.66));
                    float3 c = lerp(i.color.rgb, 1, smoothstep(0.10, 0.20, edge));
                    c = lerp(c, 0.07, smoothstep(0.065, 0.045, edge) * 0.85);
                    return float4(c, smoothstep(0, 0.025, edge) * smoothstep(1, 0.55, age) * i.color.a);
                }
                else
                {
                    // Once round, in one go
                    float turn = frac(atan2(q.y, q.x) / 6.2832 + own), drawn = saturate(age * 5);
                    float hair = Fbm(float2(r * 22, turn * 9 + own * 5)), wide = 0.16 - 0.09 * turn;
                    a = smoothstep(wide, wide * 0.72, abs(r - 0.80) + (hair - 0.48) * 0.07) * smoothstep(0.22 + 0.35 * turn, 0.32 + 0.35 * turn, hair + 0.10);
                    a *= step(turn, drawn * 0.94) * smoothstep(1, 0.45, age);
                }
                return float4(i.color.rgb, saturate(a) * free * i.color.a);
            }
            ENDCG
        }
    }
}
