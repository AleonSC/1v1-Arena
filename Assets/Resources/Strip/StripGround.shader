// The tarmac, with its lines and years of rubber, and the desert round it. All drawn from where on the ground it is.
Shader "Arena/StripGround"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            static const float LANE = 2.7, PAVED = 7.6, FINISH = 642.3; // Rules.Length and StripLook.cs have the same

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            // A line from a to b, no sharper than a pixel is wide.
            half Between(float x, float a, float b, float px) { return saturate((x - a) / px + 0.5) * saturate((b - x) / px + 0.5); }

            // Loose strokes of the pen along the road, one in so many of its cells.
            half Strokes(float2 p, float2 cell, float some, float2 px)
            {
                float2 i = floor(p / cell), f = frac(p / cell); float h = Hash(i + 17);
                float2 a = float2(0.2 + 0.6 * frac(h * 13.7), 0.5), d = abs(f - a) * cell;
                float long_ = cell.y * (0.18 + 0.28 * frac(h * 31.3)), wide = cell.x * 0.10 * (1 - saturate(d.y / long_));
                return step(h, some) * saturate((wide - d.x) / px.x + 0.5) * step(d.y, long_) * saturate(1.6 - px.x / cell.x * 9);
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.world.xz, at = i.pos.xy, px = max(fwidth(p), 1e-4);
                half3 n = normalize(i.normal); if (n.y < 0) n = -n;
                half near = saturate(1.3 - max(px.x, px.y * 0.5) * 3.2);
                float wide = Noise(p * float2(0.31, 0.071) + 7), blotch = Noise(p * float2(1.3, 0.42));
                float x = abs(p.x), lane = abs(x - LANE);

                // The desert: two flat colours, and pebbles.
                half3 sand = lerp(half3(0.90, 0.56, 0.30), half3(0.98, 0.70, 0.40), step(0.52, wide * 0.7 + blotch * 0.3));
                half ink = step(0.90, Noise(p * float2(4.3, 3.1) + 3)) * near * 0.7 + Strokes(p, float2(1.7, 3.2), 0.35, px) * 0.8;

                // The road, and sand blown over its edge.
                half road = saturate((PAVED + 0.9 * (Noise(p * float2(1.7, 0.6) + 40) - 0.5) - x) / max(px.x, 0.02) + 0.5);
                half3 tar = lerp(half3(0.36, 0.34, 0.52), half3(0.41, 0.39, 0.58), step(0.5, wide * 0.6 + blotch * 0.4));
                float crack = abs(Noise(p * float2(0.35, 0.8) + 90) - 0.5);
                half lines_ = max(Strokes(p, float2(0.42, 7), 0.30, px), saturate(1 - crack * 90 / (1 + 30 * px.x)) * near * 0.6);
                // Rubber, laid down by everyone who ever left here in a hurry.
                float groove = saturate((0.30 + 0.05 * sin(p.y * 0.7) - abs(lane - 0.90)) / max(px.x, 0.02) + 0.5), hurry = smoothstep(-16, -5, p.y) * (0.30 + 0.70 * exp(-max(p.y, 0) / 55)) * (1 - 0.8 * smoothstep(660, 760, p.y));
                half rubber = Dots(at, saturate(groove * hurry * (0.70 + 0.6 * blotch)));
                tar = lerp(tar, half3(0.13, 0.11, 0.24), rubber * 0.85);
                // Paint.
                half white = Between(x, 5.40, 5.60, px.x), yellow = Between(x, 0.07, 0.19, px.x), open = step(-14, p.y) * step(p.y, FINISH + 60);
                white = max(white, Between(p.y, -0.02, 0.30, px.y) * step(x, 5.5) * open);
                half chips = step(0.80, Noise(p * float2(7, 2.4))) * near * 0.6; white *= 1 - chips; yellow *= 1 - chips;
                float2 square = floor(float2(p.x, p.y - FINISH) / 0.60);
                half chequer = Between(p.y, FINISH, FINISH + 2.4, px.y) * step(x, 5.5), check = abs(frac((square.x + square.y) * 0.5) * 2 - 1) > 0.5 ? 1 : 0;
                check = lerp(0.5, check, saturate(1.5 - max(px.x, px.y) * 1.6));
                tar = lerp(tar, half3(0.98, 0.96, 0.92), white * (1 - chequer));
                tar = lerp(tar, half3(1.00, 0.78, 0.16), yellow * (1 - chequer));
                tar = lerp(tar, lerp(half3(0.10, 0.08, 0.18), half3(1.0, 0.98, 0.94), check), chequer);
                ink = lerp(ink, lines_ * (1 - chequer), road);
                half3 own = lerp(sand, tar, road);

                // Light: from the lamps. Under the cars there's only ink.
                half light = LitAt(p, 0) * 0.62 + 0.30, under = 0;
                half3 glow = 0;
                for (int c = 0; c < 2; c++)
                {
                    float2 d = abs(p - (_StripCars[c].xy - float2(0, 2.3))) - float2(0.88, 2.10);
                    float out_ = length(max(d, 0)) + min(max(d.x, d.y), 0);
                    under = max(under, saturate(0.08 - out_ * 3.2 + 0.5));
                    glow += _StripGlow[c].rgb * saturate(1.1 - out_ * 1.25) * (0.85 + 0.35 * _StripBeat.y);
                }
                half3 col = Cel(own, light, at);
                half most = max(glow.r, max(glow.g, glow.b));
                col = lerp(col, glow / max(most, 1e-3) * 0.95 + 0.05, Dots(at, saturate(most * 0.75)));
                col = Throw(col, own, Moving(i.world, n), at);
                col = lerp(col, half3(0.08, 0.05, 0.16), saturate(ink));
                col = lerp(col, half3(0.08, 0.05, 0.16), Dots(at, under));
                return Print(Air(col, i.world), Key(i.world, n));
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
