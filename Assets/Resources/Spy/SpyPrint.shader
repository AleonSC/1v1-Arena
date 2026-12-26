// Eye Spy, second half: prints the inks of SpyInk.shader on cream paper, as a cheap press would: each in dots at an angle of its
// own and a little off from where it should be, with dark lines round everything.
Shader "Hidden/Spy/Print"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _SpyInks, _SpyShape;
            float4 _SpySize; // the picture's width and height, how big a dot is (1 on a screen 1080 high), how thick the lines are

            static const float3 Paper = float3(0.973, 0.941, 0.871), White = float3(1, 0.985, 0.95);
            static const float3 Yellow = float3(1.00, 0.80, 0.16), Pink = float3(1.00, 0.47, 0.56), Blue = float3(0.18, 0.60, 0.86), Dark = float3(0.19, 0.15, 0.33);

            float Hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float4 Ink(float2 uv) { return tex2Dlod(_SpyInks, float4(uv, 0, 0)); }
            float4 Look(float2 uv) { return tex2Dlod(_SpyShape, float4(uv, 0, 0)); }

            /// So much of an ink, as dots. Partly even, so that small things stay easy to read.
            float Dots(float much, float2 p, float2 way, float cell)
            {
                p = float2(p.x * way.x + p.y * way.y, p.y * way.x - p.x * way.y) * 6.2832 / cell;
                float high = (cos(p.x) + cos(p.y)) * 0.25 + 0.5, soft = 1.9 / cell;
                float dots = much <= 0.01 ? 0 : much >= 0.97 ? 1 : smoothstep(1 - much - soft, 1 - much + soft, high);
                return lerp(dots, much, 0.45);
            }

            /// Where something ends, or folds.
            float Edge(float2 uv, float2 wide, float4 here)
            {
                float far = 0, fold = 0;
                const float2 ways[4] = { float2(1, 0), float2(0, 1), float2(0.7, 0.7), float2(0.7, -0.7) };
                for (int i = 0; i < 4; i++)
                {
                    float4 a = Look(uv + ways[i] * wide), b = Look(uv - ways[i] * wide);
                    far = max(far, abs(a.w + b.w - 2 * here.w));
                    fold = max(fold, 1 - min(dot(a.xyz, here.xyz), dot(b.xyz, here.xyz)));
                }
                // Paper faces nowhere, so there is nothing to fold there
                return max(smoothstep(0.10, 0.30, far), here.w > 0.5 ? 0.75 * smoothstep(0.35, 0.75, fold) : 0);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, px = 1 / _SpySize.xy, at = uv * _SpySize.xy;
                float u = _SpySize.z, cell = 5.2 * u;

                // Above 0.94 of the dark one isn't ink: it is the colour of whoever found it
                float4 y4 = Ink(uv + float2(-1.1, 0.7) * u * px), p4 = Ink(uv + float2(1.2, -0.5) * u * px), b4 = Ink(uv + float2(0.5, 1.1) * u * px), k4 = Ink(uv);
                float mark = smoothstep(0.90, 0.95, k4.a), halo = 0;
                for (int n = 0; n < 12; n++)
                {
                    float s, c; sincos(n * 0.5236, s, c);
                    halo += step(0.9, Ink(uv + float2(s, c) * (n % 2 == 0 ? 4.6 : 2.6) * u * px).a);
                }
                halo = smoothstep(0.5, 2, halo) * (1 - mark);

                float4 here = Look(uv);
                float edge = max(Edge(uv, px * u * _SpySize.w, here), 0.6 * Edge(uv, px * u * _SpySize.w * 0.55, here)) * (1 - halo);

                float yellow = Dots(y4.a > 0.9 ? 0 : y4.r, at, float2(1, 0), cell);
                float pink = Dots(p4.a > 0.9 ? 0 : p4.g, at, float2(0.966, 0.259), cell);
                float blue = Dots(b4.a > 0.9 ? 0 : b4.b, at, float2(0.259, 0.966), cell);
                float dark = Dots(k4.a * (1 - mark), at, float2(0.707, 0.707), cell);

                // Never quite even, on paper that isn't either
                float worn = 0.90 + 0.10 * Noise(at / u * 0.9) - 0.06 * Noise(at / u * 0.045 + 7);
                float speck = 1 - 0.5 * smoothstep(0.80, 0.86, Noise(at / u * 0.55 + 31));
                float3 c = Paper * (1 - 0.035 * Noise(at / u * 0.7 + 3));
                c *= 1 - yellow * worn * (1 - Yellow);
                c *= 1 - pink * worn * (1 - Pink);
                c *= 1 - blue * worn * (1 - Blue);
                c *= 1 - dark * worn * (1 - Dark);
                c = lerp(c, k4.rgb * (0.93 + 0.07 * worn), mark);
                c = lerp(c, White, halo);
                c *= 1 - edge * (0.93 * speck + 0.07) * (1 - Dark);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
