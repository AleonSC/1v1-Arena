// The hole itself: papered walls with books, portraits and candles, floor after floor. The mesh is a grid; its corners are bent into place here.
Shader "Arena/RabbitHole"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "DisableBatching" = "True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Rabbit.cginc"

            float _Top, _Step; // how deep the first row of the grid is, and how far they are apart

            // vertex: how far round, in radians, and which row.
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; float3 world : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float d = _Top + v.vertex.y * _Step;
                o.at = float3(v.vertex.x, d, 0);
                o.world = float3(float2(cos(v.vertex.x), sin(v.vertex.x)) * R + Middle(d), d - _RabbitNow.y);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float th = i.at.x, d = i.at.y, far = distance(_WorldSpaceCameraPos, i.world);
                const float L = 36; // one floor
                float row = floor(d / L), y = frac(d / L) * L, s = th / TAU * 12, x = (frac(s) - 0.5) * 5.236, col = Mod(floor(s), 12);
                float lw = fwidth(d) * 0.7 + 0.015, lw2 = fwidth(th) * R * 0.7 + 0.015;
                if (lw2 > 1) lw2 = lw; // where the paper's two ends meet
                float odd = Mod(row, 3);
                float3 base = odd < 0.5 ? float3(0.030, 0.135, 0.125) : odd < 1.5 ? float3(0.27, 0.035, 0.045) : float3(0.055, 0.065, 0.19);

                // Damask
                float2 g = float2(x / 5.236 * 2, d / 3.1); g.y += 0.5 * Mod(floor(g.x + 1), 2);
                float2 m = frac(g) - 0.5; m *= float2(2.618, 3.1);
                float a1 = abs(m.x), leaf = min(length(float2(a1 - 0.42, m.y + 0.25)) - 0.34, length(float2(a1, m.y - 0.55)) - 0.38);
                leaf = max(min(leaf, max(a1 - 0.07, abs(m.y) - 1.15)), -(length(float2(a1 - 0.42, m.y + 0.05)) - 0.22));
                float3 c = lerp(base, base * 2.3 + float3(0.02, 0.016, 0), Edge(leaf, lw + lw2) * 0.8);
                c *= 0.9 + 0.2 * Noise(float2(s * 30, d * 3));
                float3 wood = float3(0.17, 0.062, 0.022) * (0.65 + 0.6 * Cloud(float2(th * 30, d * 0.5)));

                // Two rows of books
                float by = y - 6;
                if (by > 0 && by < 9)
                {
                    float shelf = floor(by / 4.5), yy = Mod(by, 4.5), bs = th / TAU * 96, bi = Mod(floor(bs), 96), bx = frac(bs) - 0.5, h = Hash2(float2(bi, row * 3 + shelf)), top = 2.5 + h * 1.35;
                    float3 book = h < 0.25 ? float3(0.35, 0.04, 0.035) : h < 0.5 ? float3(0.035, 0.13, 0.10) : h < 0.7 ? float3(0.45, 0.27, 0.07) : h < 0.86 ? float3(0.05, 0.07, 0.22) : float3(0.55, 0.45, 0.30);
                    book *= 0.35 + 0.9 * sqrt(max(0, 1 - 4 * bx * bx));
                    book = lerp(book, float3(0.8, 0.52, 0.14), Stripe(abs(yy - top * 0.5) - top * 0.3, 0.07, lw + 0.03));
                    c = lerp(book, float3(0.012, 0.008, 0.007), step(top, yy));
                    c = lerp(c, wood * 1.6, Stripe(yy - 4.3, 0.2, lw));
                }

                // Portraits of people nobody remembers
                float py = y - 23, k = Hash2(float2(col, row));
                if (k > 0.35)
                {
                    float hw = 1.25 + k * 0.6, hh = 1.6 + k * 1.3, frame = k > 0.7 ? (length(float2(x / hw, py / hh)) - 1) * hw : Box(float2(x, py), float2(hw, hh));
                    float3 pic = lerp(float3(0.10, 0.075, 0.045), float3(0.42, 0.34, 0.20), smoothstep(-hh, hh, py + Noise(float2(x, py) * 2 + k * 50) * 1.5));
                    float2 po = float2(x, -py) / hw; // the camera's up is the way they came from
                    float who = min(min(length(po * float2(1.15, 1) + float2(0, 0.30)) - 0.36, length((po - float2(0, 1.05)) * float2(0.85, 1)) - 0.68), max(abs(po.x) - 0.14, abs(po.y - 0.2) - 0.3));
                    if (k > 0.6 && k < 0.85) who = min(who, min(Box(po + float2(0, 0.62), float2(0.52, 0.05)), Box(po + float2(0, 0.86), float2(0.3, 0.26))));
                    pic = lerp(pic, float3(0.035, 0.024, 0.02), Edge(who * hw, 0.06 + lw));
                    c *= 1 - 0.6 * smoothstep(1, 0, frame - 0.35);
                    c = lerp(c, lerp(float3(0.30, 0.16, 0.035), float3(0.95, 0.66, 0.22), pow(0.5 + 0.5 * sin(frame * 13), 2)), Edge(frame - 0.38, lw + lw2));
                    c = lerp(c, pic, Edge(frame, lw + lw2));
                }

                // A cornice, and candles
                float co = min(y, L - y);
                c = lerp(c, wood * (1.2 + 1.4 * pow(0.5 + 0.5 * sin(co * 5), 3)), Edge(co - 1.5, lw));
                c = lerp(c, float3(0.8, 0.52, 0.15), Stripe(co - 1.55, 0.1, lw));
                float lx = (frac(th / TAU * 4 + 0.125 + 0.125 * Mod(row, 2)) - 0.5) * 15.7, ld = length(float2(lx, y - 18));
                c *= 0.50 + 1.15 * exp(-ld * 0.2) * float3(1.25, 0.95, 0.62);
                c += float3(1, 0.55, 0.16) * (exp(-ld * 3) * 3 + exp(-ld * 0.7) * 0.05);

                // Darker where something is in the way
                float4 near = exp(-abs(d - _RabbitWalls[0]) * 0.45), next = exp(-abs(d - _RabbitWalls[1]) * 0.45);
                c *= 1 - 0.65 * min(dot(near + next, 1), 1);
                return Film(Misty(c, far), 1);
            }
            ENDCG
        }
    }
}
