// Something in the way. The mesh is only a disc where its front is: what it looks like, and how thick, is found by looking along the view into it.
Shader "Arena/RabbitWall"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Rabbit.cginc"

            static const float T = 1.3; // how thick: Rules.Thick
            float4 _Shape;   // Kind, A, B, C
            float4 _Holes;   // where the red one went through it, and the blue one
            float4 _Which;   // is there a hole from red, from blue; which one it is; how deep

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 at : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.at = vertex.xy;
                o.world = float3(vertex.xy + Middle(_Which.w), _Which.w - T * 0.5 - _RabbitNow.y);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            float Limb(float2 p, float2 a, float2 b, float r) { p -= a; b -= a; return length(p - b * saturate(dot(p, b) / dot(b, b))) - r; }
            // Somebody with their arms up. She has a skirt, he has ears.
            float Somebody(float2 p, bool rabbit)
            {
                float2 k = float2(abs(p.x), p.y);
                float d = min(length(p - float2(0, 1.15)) - 0.85, Limb(p, float2(0, 0.3), float2(0, -0.6), 0.75));
                d = min(d, min(Limb(k, float2(0.5, 0.35), float2(1.45, 0.75), 0.36), Limb(k, float2(1.45, 0.75), float2(1.55, 1.6), 0.36)));
                d = min(d, Limb(k, float2(0.35, -0.8), float2(1.05, -2.3), 0.42));
                if (rabbit) d = min(d, Limb(k, float2(0.3, 1.6), float2(0.55, 3), 0.24));
                else d = min(d, max(k.x - 0.45 + (k.y + 0.5) * 0.75, abs(k.y + 0.75) - 0.62));
                return d - 0.12;
            }
            float Solid(float2 q)
            {
                float d = Shape(_Shape.x, q, _Shape.y, _Shape.z, _Shape.w, _RabbitNow.x);
                if (_Which.x > 0.5) d = max(d, -Somebody(q - _Holes.xy, true));
                if (_Which.y > 0.5) d = max(d, -Somebody(q - _Holes.zw, false));
                return d;
            }

            // Hearts, diamonds, clubs, spades
            float Pip(float2 u, float suit)
            {
                float2 k = float2(abs(u.x), u.y);
                if (suit < 0.5) return min(length(k - float2(0.33, 0.22)) - 0.36, (k.x * 0.80 + abs(k.y + 0.18) * 0.62) - 0.52);
                if (suit < 1.5) return k.x * 1.25 + abs(u.y) * 0.9 - 0.66;
                if (suit < 2.5) return min(min(length(k - float2(0.32, -0.12)) - 0.31, length(u - float2(0, 0.34)) - 0.31), max(k.x - 0.09, abs(u.y + 0.38) - 0.35));
                k.y = -k.y;
                return min(min(length(k - float2(0.33, 0.14)) - 0.34, (k.x * 0.80 + abs(k.y + 0.2) * 0.62) - 0.52), max(k.x - 0.09, abs(u.y + 0.5) - 0.28));
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = i.world - _WorldSpaceCameraPos;
                float far = length(view), pixel = _RabbitNow.w; view /= far;
                // Along the view, until there is something or it's out on the other side
                float along = max(length(view.xy), 0.001), most = T / max(view.z, 0.02), way = 0, best = 1000, at = 0, hit = 0;
                [loop] for (int n = 0; n < 30; n++)
                {
                    float d = Solid(i.at + view.xy * way), w = d / ((far + way) * pixel);
                    if (w < best) { best = w; at = way; }
                    if (d < 0.008) { hit = 1; break; }
                    way += max(d * 0.9, 0.02) / along;
                    if (way > most) break;
                }
                float alpha = 1;
                if (hit < 0.5) { way = at; alpha = saturate(1 - best * 0.7); }
                clip(alpha - 0.02);

                float2 q = i.at + view.xy * way;
                float d = Solid(q), z = saturate(way * view.z / T), front = way < 0.02 ? 1 : 0;
                float2 slope = float2(Solid(q + float2(0.03, 0)) - Solid(q - float2(0.03, 0)), Solid(q + float2(0, 0.03)) - Solid(q - float2(0, 0.03)));
                slope /= max(length(slope), 0.0001);
                float3 normal = front < 0.5 ? float3(slope, 0) : d > -0.14 ? normalize(float3(slope * (1 + d / 0.14), -0.8)) : float3(0, 0, -1); // towards the eye is -z
                far += way;

                float kind = _Shape.x, id = _Which.z, r = length(q), e = -d, w = max(pixel * far * 1.5, 0.004) + 0.01;
                float lit = 0.4 + 0.75 * max(0, dot(normal, normalize(float3(-0.3, 0.6, -0.75))));
                float3 brass = lerp(float3(0.42, 0.22, 0.05), float3(1, 0.74, 0.30), pow(0.5 + 0.5 * sin(e * 9), 2)), c;
                if (front < 0.5) c = (kind > 1.5 && kind < 2.5 || kind > 3.5 ? float3(0.62, 0.52, 0.36) : float3(0.55, 0.33, 0.10)) * (1 - 0.6 * z) * (0.55 + 0.6 * lit);
                else if (kind < 0.5) // black, with a brass edge
                {
                    c = float3(0.012, 0.012, 0.016) + float3(0.10, 0.09, 0.08) * pow(lit, 3);
                    c = lerp(c, brass, Edge(e - 0.24, w)); c = lerp(c, brass, Stripe(r - 1.35, 0.12, w)); c = lerp(c, brass, Edge(r - 0.5, w));
                }
                else if (kind < 1.5) // a chequered floor
                {
                    float2 g = q / 2.5, gf = abs(frac(g) - 0.5);
                    float gap = (0.5 - max(gf.x, gf.y)) * 2.5;
                    c = lerp(float3(0.035, 0.026, 0.030), float3(0.80, 0.70, 0.52), Mod(floor(g.x) + floor(g.y), 2));
                    c *= (0.75 + 0.4 * Cloud(q * 1.6)) * lerp(0.4, 1, smoothstep(0, 0.08, gap));
                    c = lerp(c, brass, Edge(e - 0.75, w)); c = lerp(c, float3(0.05, 0.03, 0.01), Stripe(e - 0.78, 0.06, w));
                }
                else if (kind > 2.5 && kind < 3.5) // gilt
                {
                    c = float3(0.50, 0.27, 0.06) * (0.7 + 0.5 * Noise(q * 1.2 + id)) * (0.75 + 0.5 * pow(0.5 + 0.5 * sin(atan2(q.y, q.x) * 3 + r * 0.5), 2));
                    c = lerp(c, float3(0.95, 0.70, 0.28), Edge(e - 0.22, w)); c = lerp(c, float3(0.10, 0.05, 0.01), Stripe(e - 0.42, 0.07, w)); c = lerp(c, float3(0.12, 0.06, 0.015), Stripe(r - 5.4, 0.12, w));
                }
                else if (kind > 4.5) // the back of a card: a lattice, and a frame round the heart
                {
                    float3 red = float3(0.60, 0.022, 0.030), cream = float3(0.88, 0.80, 0.64);
                    float2 g = float2(q.x + q.y, q.x - q.y) / 1.5, gf = frac(g) - 0.5;
                    float net = 0.5 - max(abs(gf.x), abs(gf.y)), lw = w / 1.5;
                    c = lerp(red, cream, Edge(net - 0.055, lw)); c = lerp(c, cream, Edge(abs(gf.x) + abs(gf.y) - 0.17, lw));
                    c *= 0.9 + 0.16 * Cloud(q * 2);
                    c = lerp(c, cream, Edge(e - 1.05, w)); c = lerp(c, red, Stripe(e - 0.72, 0.10, w)); c = lerp(c, brass, Edge(e - 0.2, w));
                }
                else // the front of one
                {
                    float suit = Mod(floor(id), 4);
                    float3 ink = suit < 1.5 ? float3(0.62, 0.025, 0.03) : float3(0.02, 0.018, 0.025);
                    float2 u = (frac((q + float2(0, 1.3)) / 2.6) * 2.6 - 1.3) * 1.15;
                    c = float3(0.88, 0.80, 0.64) * (0.92 + 0.12 * Cloud(q * 2));
                    c = lerp(c, ink, Edge(Pip(u, suit), w) * step(0.95, e)); c = lerp(c, ink, Stripe(e - 0.55, 0.07, w));
                }
                c *= kind < 0.5 || kind > 2.5 && kind < 3.5 ? 0.6 + 0.5 * lit : lit;

                // The shadows of the two of them, sharper the nearer they are
                float shade = 0, ahead = _Which.w - _RabbitNow.y;
                [unroll] for (int p = 0; p < 2; p++)
                    if (ahead > 0) shade += _RabbitFallers[p].w * smoothstep(1.5 + ahead * 0.02, 0.4, length((q - _RabbitFallers[p].xy) * float2(1, 0.8))) * exp(-ahead / 38);
                c *= (1 - 0.6 * min(shade, 1)) * float3(1.12, 1, 0.86) * (1 - 0.35 * (1 - front) * z);
                return Film(Misty(c, far), alpha);
            }
            ENDCG
        }
    }
}
