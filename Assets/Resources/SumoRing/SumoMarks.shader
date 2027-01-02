// Sumo Ring, the second of three: what flies about, each with a line round it like everything else. SumoMarks.cs says where.
Shader "Hidden/Sumo/Marks"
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
            #include "Sumo.cginc"

            float4x4 _SumoPicture, _SumoPlain;
            sampler2D_float _SumoShape;

            struct Corner { float4 at : POSITION; float4 color : COLOR; float4 spot : TEXCOORD0; float4 more : TEXCOORD1; };
            struct Way { float4 pos : SV_POSITION; float4 color : COLOR; float4 spot : TEXCOORD0; float4 more : TEXCOORD1; float3 seen : TEXCOORD2; float far : TEXCOORD3; };

            Way vert(Corner v)
            {
                Way o;
                o.pos = mul(_SumoPicture, float4(v.at.xyz, 1));
                float4 p = mul(_SumoPlain, float4(v.at.xyz, 1));
                o.seen = float3(p.xy, p.w);
                o.far = p.w;
                o.color = v.color; o.spot = v.spot; o.more = v.more;
                return o;
            }

            /// A colour with a line of ink along its edge. inside: how far in, thin: how thick the line is, both in the same measure.
            float4 Lined(float3 c, float inside, float thin, float soft) { return float4(lerp(lerp(Ink, c, 0.12), c, smoothstep(thin, thin + soft, inside)), smoothstep(0, soft, inside)); }

            /// spot: across, up (or along), what it is, how large (or how much longer than wide). more: how old (0 to 1), a number of its own, how soft it goes behind things, how much of it.
            float4 frag(Way i) : SV_Target
            {
                float2 q = i.spot.xy;
                float kind = floor(i.spot.z + 0.5), age = i.more.x, own = i.more.y, size = i.spot.w, r = length(q), turn = atan2(q.y, q.x);
                float there = tex2Dlod(_SumoShape, float4(i.seen.xy / i.seen.z * 0.5 + 0.5, 0, 0)).w;
                float free = there <= 0 || i.more.z <= 0 ? 1 : smoothstep(-i.more.z, 0, there - i.far + (i.spot.z < 0.5 ? i.spot.w * 0.8 : 0)); // a puff is as deep as it is wide
                float3 c = i.color.rgb;
                float4 o = 0;
                float pixel = i.far * 0.0014 / max(size, 0.02); // about what a pixel is, in q
                if (kind == 0)
                {
                    // Dust: a cloud with round humps, that is eaten from inside as it goes
                    float hump = 0.72 + 0.20 * abs(sin(turn * 2.5 + own)) + 0.06 * sin(turn * 3 + own * 2), hole = 1.05 - 1.25 * smoothstep(0.35, 1, age);
                    float inside = min(hump - r, (hole - Soft(q * 1.6 + own)) * 1.8);
                    o = Lined(lerp(c, c * float3(0.84, 0.78, 0.74), smoothstep(0.05, -0.25, q.y + 0.25 * q.x)), inside, 0.9 * pixel, 1.1 * pixel);
                }
                else if (kind == 1 || kind == 11) o = Lined(c, 0.92 - r, kind == 1 ? 1.2 * pixel : -1, 1.5 * pixel);
                else if (kind == 2)
                {
                    // A clash: a white middle, gold, red points
                    float a = turn / 6.2832 * 11 + own, k = abs(frac(a) - 0.5) * 2, cell = floor(a), any = 0.70 + 0.30 * sin(cell * 7.3 + own * 5);
                    float edge = lerp(0.42, any, pow(1 - k, 1.6)), grow = smoothstep(0, 0.25, age + 0.12);
                    float inside = edge * grow - r, gone = r - smoothstep(0.45, 1, age) * 0.9;
                    c = lerp(c, float3(0.90, 0.30, 0.16), smoothstep(0.60, 0.66, r / (edge * grow)));
                    c = lerp(c, Cream * 1.05, smoothstep(0.50, 0.44, r / (edge * grow)));
                    o = Lined(c, min(inside, gone), 1.5 * pixel, 1.2 * pixel);
                }
                else if (kind == 3)
                {
                    // A ring on the ground, that runs dry
                    float dry = Fbm(float2(turn * 2.5465 + own, r * 7)), wide = lerp(0.17, 0.03, age);
                    o = float4(c, smoothstep(wide, wide * 0.7, abs(r - 0.82) + (dry - 0.48) * 0.08) * smoothstep(0.20 + 0.5 * age, 0.30 + 0.5 * age, dry + 0.14) * 0.92);
                }
                else if (kind == 4)
                {
                    // A stroke behind somebody
                    float hair = Fbm(float2(q.x * 6 + own, q.y * 2.2 - _SumoTime * 6));
                    o = float4(c, smoothstep(1, 0.75, abs(q.x) + (hair - 0.48)) * smoothstep(0.24 + 0.55 * q.y, 0.34 + 0.55 * q.y, hair + 0.12) * smoothstep(0, 0.05, q.y));
                }
                else if (kind == 5)
                {
                    // A cherry petal, with its notch
                    float2 p = float2(abs(q.x), q.y); float tilt = 0.55 + 0.45 * abs(sin(own + _SumoTime * 1.9));
                    p.x /= tilt;
                    float inside = 0.86 - length(p * float2(1.55, 1) - float2(0.10, 0)) - 0.34 * smoothstep(0.24, 0, p.x) * smoothstep(0.35, 0.95, q.y);
                    o = float4(lerp(c, float3(0.90, 0.46, 0.55), smoothstep(-0.1, -0.8, q.y)), smoothstep(0, 1.6 * pixel, inside));
                }
                else if (kind == 6)
                {
                    float edge = 0.62 + 0.22 * sin(floor((turn + own) * 0.8) * 9.1 + own);
                    o = Lined(c, edge - r, 1.4 * pixel, 1.2 * pixel);
                }
                else if (kind == 7)
                {
                    // Water that is thrown up, and ends in claws like Hokusai's wave
                    float up = q.y, rise = smoothstep(0, 0.30, age), fall = smoothstep(0.45, 1, age), bent = q.x + 0.50 * up * up * sin(own * 3);
                    float top = rise * (1 - 0.75 * fall), broad = lerp(0.80, 0.30, up / max(top, 0.05)), claws = 0.13 * abs(sin(bent * 7 + own));
                    float inside = min(broad - abs(bent) - 0.12 * abs(sin(up * 13 + own)), (top - claws - up) * 1.6);
                    float stripe = smoothstep(0.10, 0.02, abs(frac(bent * 2.6 + 0.5) - 0.5)) * smoothstep(top * 0.75, top * 0.5, up);
                    c = lerp(c, float3(0.30, 0.50, 0.68), max(stripe, smoothstep(0.55, 0.05, up / max(top, 0.05)) * 0.55));
                    o = Lined(c, inside, 0.045, 0.035);
                    o.a *= smoothstep(1, 0.86, age);
                }
                else if (kind == 8)
                {
                    // Rays, like behind something holy
                    float ray = smoothstep(-0.10, 0.10, sin(turn * 12)), soft1 = smoothstep(1, 0.35, r);
                    o = float4(lerp(c, Cream, 0.12), soft1 * lerp(0.25, 0.85, ray) * smoothstep(0.20, 0.42, r));
                }
                else if (kind == 9)
                {
                    // Lines that all point at what happened
                    float a = turn / 6.2832 * 60 + own, cell = floor(a), any = Grain(float2(cell, own * 7)), from = 0.40 + 0.38 * Grain(float2(cell + 9, own * 3)) + 0.35 * age;
                    float wide = 0.002 + 0.20 * saturate((r - from) * 2.5) * saturate((1 - r) * 4);
                    o = float4(c, smoothstep(wide, wide * 0.6, abs(frac(a) - 0.5)) * step(0.42, any) * step(from, r) * smoothstep(1, 0.90, r) * smoothstep(1, 0.5, age));
                }
                else
                {
                    // Sweat: a drop that is pointed on top
                    float2 p = float2(q.x, q.y + 0.25);
                    float inside = min(0.62 - length(p * float2(1.15, p.y > 0 ? 0.62 : 1)), 0.8 - abs(q.x) * 1.5 - q.y * 0.8);
                    o = Lined(lerp(c, float3(0.60, 0.78, 0.88), smoothstep(0.1, -0.5, q.y)), inside, 1.3 * pixel, 1.2 * pixel);
                }
                return float4(o.rgb, saturate(o.a) * free * i.more.w * i.color.a);
            }
            ENDCG
        }
    }
}
