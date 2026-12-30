// The road, with its lines and years of rubber, and whatever lies beside it: sand, snow, grass, paving or the sea. All drawn from where on the ground it is.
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

                // Beside the road: two flat colours, and pebbles.
                half town = _StripDay.w;
                half3 sand = lerp(_StripLand0.rgb, _StripLand1.rgb, step(0.52, wide * 0.7 + blotch * 0.3));
                half ink = step(0.90, Noise(p * float2(4.3, 3.1) + 3)) * near * 0.7 * _StripLand1.w + Strokes(p, float2(1.7, 3.2), 0.35 * _StripLand0.w, px) * 0.8;
                // Paving stones, and the kerb.
                float2 slab = abs(frac(p / 1.6) - 0.5) * 1.6;
                ink = max(ink, town * near * saturate((max(slab.x - 0.785 + px.x, slab.y - 0.785 + px.y)) / 0.012) * 0.55);
                sand = lerp(sand, sand * 1.35, town * Between(x, PAVED, PAVED + 0.32, px.x));

                // The road, and sand blown over its edge.
                half road = saturate((PAVED + 0.9 * (1 - town) * (Noise(p * float2(1.7, 0.6) + 40) - 0.5) - x) / max(px.x, 0.02) + 0.5);
                half3 tar = lerp(_StripTar0.rgb, _StripTar1.rgb, step(0.5, wide * 0.6 + blotch * 0.4));
                float crack = abs(Noise(p * float2(0.35, 0.8) + 90) - 0.5);
                half lines_ = max(Strokes(p, float2(0.42, 7), 0.30, px), saturate(1 - crack * 90 / max(1, _StripTar1.w) / (1 + 30 * px.x)) * near * 0.6 * saturate(_StripTar1.w));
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
                tar = lerp(tar, _StripLine0.rgb, white * (1 - chequer));
                tar = lerp(tar, _StripLine1.rgb, yellow * (1 - chequer));
                tar = lerp(tar, lerp(half3(0.10, 0.08, 0.18), half3(1.0, 0.98, 0.94), check), chequer);
                ink = lerp(ink, lines_ * (1 - chequer), road);
                half3 own = lerp(sand, tar, road);
                // The sea, and the wet sand it has just left.
                if (_StripSea.y > 0.5)
                {
                    float shore = _StripSea.x + 1.6 * sin(p.y * 0.05) + 0.9 * sin(p.y * 0.13 + _StripBeat.w * 0.8) + 0.5 * sin(_StripBeat.w * 0.6), out_ = shore - p.x, soft = max(px.x, 0.02);
                    own = lerp(own, own * 0.80, saturate((out_ + 2.2) / soft));
                    half3 water = lerp(_StripSea0.rgb, _StripSea1.rgb, step(0.50, Noise(float2(p.x * 0.05 + _StripBeat.w * 0.12, p.y * 0.021)) * 0.8 + 0.4 * saturate(1 - out_ / 22)));
                    float wave = Noise(float2(p.x * 0.42 + _StripBeat.w * 0.5, p.y * 0.055 + 5));
                    water = lerp(water, half3(1, 1, 1), step(0.80, wave) * saturate(1.5 - px.x * 1.2));
                    water = lerp(water, half3(1, 1, 1), step(out_, 0.7 + 0.5 * Noise(p * 0.7)) + step(abs(out_ - 3.2 - 0.6 * sin(p.y * 0.21)), 0.16));
                    half sea = saturate(out_ / soft + 0.5);
                    own = lerp(own, water, sea); ink *= 1 - sea;
                }
                // Petals, thicker where the wind leaves them: along the edges.
                if (_StripPetal.w > 0.01)
                {
                    float2 cell = floor(p / 0.34); float h = Hash(cell + 61), turned = h * 40;
                    float2 f = (frac(p / 0.34) - 0.5 - (float2(Hash(cell + 5), Hash(cell + 9)) - 0.5) * 0.5) * 0.34; f = float2(f.x * cos(turned) - f.y * sin(turned), f.x * sin(turned) + f.y * cos(turned));
                    float some = _StripPetal.w * (0.10 + 0.55 * smoothstep(2.6, 0.2, abs(x - PAVED - 0.4)) + 0.30 * step(0.62, wide));
                    own = lerp(own, _StripPetal.rgb, step(h, some) * step(length(f * float2(1, 1.9)), 0.075) * near);
                    own = lerp(own, _StripPetal.rgb, saturate(some * 0.45) * (1 - near)); // too far off to tell them apart
                }

                // Light: from the lamps. Under the cars there's only ink.
                half light = LitAt(p, 0) * 0.62 + _StripDay.x, under = 0;
                half3 glow = 0;
                for (int c = 0; c < 2; c++)
                {
                    float2 d = abs(p - (_StripCars[c].xy - float2(0, 2.3))) - float2(0.88, 2.10);
                    float out_ = length(max(d, 0)) + min(max(d.x, d.y), 0);
                    under = max(under, saturate(0.08 - out_ * 3.2 + 0.5));
                    glow += _StripGlow[c].rgb * saturate(1.1 - out_ * 1.25) * (0.85 + 0.35 * _StripBeat.y);
                }
                half3 col = Cel(own, light, at);
                // On a wet street every sign hangs upside down as well: long smears of light.
                if (town > 0.5)
                    for (int k = 0; k < 2; k++)
                    {
                        float2 size = float2(1.9 + k * 0.8, 13 - k * 4), cell = floor(p / size + k * 0.37), f = frac(p / size + k * 0.37) - 0.5; float h = Hash(cell + 7 + k * 31);
                        f.x += (h - 0.5) * 0.5 + 0.05 * sin(p.y * 3.1 + h * 9);
                        half smear = step(0.45, h) * saturate(1 - abs(f.x) * (5.5 + 5 * frac(h * 7.7))) * saturate(1.15 - abs(f.y) * 2.4) * lerp(0.35, 1, road);
                        half3 hue = frac(h * 13.1) < 0.4 ? half3(1.0, 0.22, 0.62) : frac(h * 13.1) < 0.75 ? half3(0.16, 0.84, 1.0) : half3(1.0, 0.70, 0.24);
                        col = lerp(col, hue, Dots(at, saturate(smear * (0.62 + 0.18 * _StripBeat.y))));
                    }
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
