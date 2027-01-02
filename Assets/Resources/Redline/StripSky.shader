// The sky, on a dome that goes along with every camera: a sun or a moon with rays that turn to the beat, clouds, stars, and northern lights.
Shader "Arena/StripSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 900, 1));
                return o;
            }

            // Northern lights: curtains that hang in folds and sway, green at the hem and violet above, brighter on every beat.
            half3 Curtain(half3 c, float3 d, float2 at)
            {
                if (_StripNight.y < 0.01) return c;
                float around = atan2(d.x, d.z), t = _StripBeat.w * 0.10;
                for (int k = 0; k < 2; k++)
                {
                    float hem = 0.17 + 0.13 * k + 0.060 * sin(around * (2.3 + k) + t * 2 + k * 2) + 0.030 * sin(around * 7.1 - t * 3 + k), high = 0.20 + 0.07 * Noise(float2(around * 5 + k * 9, t));
                    float up = (d.y - hem) / high, fold = 0.55 + 0.45 * Noise(float2(around * 26 + k * 40 + sin(t + around * 3) * 2, t * 2));
                    half much = step(0, up) * saturate(1 - up) * fold * (0.62 + 0.20 * _StripBeat.y) * _StripNight.y * smoothstep(3.14, 2.4, abs(around));
                    c = lerp(c, lerp(half3(0.28, 0.98, 0.62), half3(0.48, 0.34, 0.92), saturate(up * 1.5 - 0.25)), Dots(at, saturate(much * 1.15)));
                }
                return c;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                half3 c = Sky(d, i.pos.xy);
                float2 off = float2(d.x - _StripBall.x, d.y - _StripBall.y) * (d.z > 0 ? 1 : 9); float r = length(off);
                // Rays, a little further round with every beat.
                float beat = _StripBeat.x, step_ = floor(beat) + smoothstep(0, 0.35, frac(beat)), turn = atan2(off.x, off.y) / 6.2832 * 28 + step_ * 0.5;
                half ray = saturate((abs(frac(turn) - 0.5) - 0.25) * r * 240 + 0.5) * smoothstep(0.70, 0.20, r) * _StripRay.w;
                c = lerp(c, saturate(c * 1.10 + _StripRay.rgb), ray);
                c = Curtain(c, d, i.pos.xy);
                // Long flat clouds with a dark underside.
                float around = atan2(d.x, d.z), h = d.y;
                float a = Noise(float2(around * 3.1 + 4, h * 30)) * 0.65 + Noise(float2(around * 9.3, h * 74 + 9)) * 0.35, below = Noise(float2(around * 3.1 + 4, (h - 0.010) * 30)) * 0.65 + Noise(float2(around * 9.3, (h - 0.010) * 74 + 9)) * 0.35;
                float where_ = smoothstep(0.03, 0.09, h) * smoothstep(0.44, 0.20, h) * smoothstep(0.17, 0.27, r) * smoothstep(3.14, 2.5, abs(around)), px = max(fwidth(a), 1e-4);
                float least = 0.56 - _StripCloud0.w;
                half cloud = saturate((a * where_ - least) / px + 0.5), under = saturate((below * where_ - least) / px + 0.5);
                half toward = saturate(d.z * 0.5 + 0.5);
                c = lerp(c, lerp(lerp(_StripCloud0.rgb, _StripCloud1.rgb, toward), lerp(_StripCloud2.rgb, _StripCloud3.rgb, toward), 1 - under), cloud);
                // The sun: a ring of white, and at sunset stripes towards the ground. Or a moon: nights further north have less of it.
                float sun = _StripBall.z * (1 + 0.048 * _StripBeat.y), edge = clamp(fwidth(r), 1e-5, 0.02), up = off.y / sun;
                half stripes = saturate((abs(frac(up * 7) - 0.5) - 0.10 - 0.42 * saturate(up)) / max(fwidth(up) * 7, 1e-4) + 0.5) * step(up, 0.75) * step(_StripBall.w, 0.5);
                half disc = saturate((sun - r) / edge + 0.5), bite = _StripBall.w > 1.5 ? saturate((length(off - float2(0.45, 0.20) * sun) - sun * 0.86) / edge + 0.5) : 1;
                c = lerp(c, _StripHalo.rgb, saturate((sun * _StripHalo.w - r) / edge + 0.5) * bite);
                c = lerp(c, lerp(lerp(_StripBall0.rgb, _StripBall1.rgb, Dots(i.pos.xy, saturate(up * 1.4 - 0.4))), _StripBall2.rgb, stripes), disc * bite);
                // Stars: four points each.
                float2 g = float2(around * 34, d.y * 40), cell = floor(g); float s = Hash(cell + 3);
                float2 f = frac(g) - 0.5 - (float2(Hash(cell + 11), Hash(cell + 27)) - 0.5) * 0.5; f.x *= length(d.xz);
                float star = (0.05 + 0.07 * s) * (0.75 + 0.25 * sin(_StripBeat.x * 3.1416 + s * 40)), shape = sqrt(abs(f.x)) + sqrt(abs(f.y));
                c = lerp(c, half3(1, 0.96, 0.80), step(1 - 0.16 * _StripNight.x, s) * step(shape, sqrt(star)) * step(_StripNight.x > 1 ? 0.16 : 0.33, h) * (1 - cloud) * step(0.01, _StripNight.x) * (1 - saturate((sun * _StripHalo.w - r) / edge + 0.5)));
                return Print(c, 1);
            }
            ENDCG
        }
    }
}
