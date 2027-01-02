// Hang Time on film, 1933: light round the two of them, glow, rain, silver, grain and scratches. The last thing that happens to the picture.
// The picture's alpha is 0 where the two of them are, and 1 elsewhere. See HangFilm.cs.
Shader "Arena/Hang Film"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Hang.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Film;  // seconds, how large a dot is in pixels, how much it flickers, how much rain leans
            float4 _Shock; // the picture turned to its negative, how much there is of the picture (0 black)

            float4 Seen(float2 uv) { return tex2Dlod(_MainTex, float4(clamp(uv, 0.001, 0.999), 0.0, 0.0)); }
            float3 Look(float3 c)
            {
                c = min(c, 4.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                return c;
            }

            /// Is one of the two within so many pixels of here, but not here?
            float Halo(float2 uv, float r)
            {
                float most = 0.0;
                for (int i = 0; i < 14; i++)
                {
                    float2 way = float2(cos(i * 0.4488), sin(i * 0.4488)) * r * _MainTex_TexelSize.xy;
                    most = max(most, 1.0 - Seen(uv + way * 0.5).a);
                    most = max(most, 0.8 * (1.0 - Seen(uv + way).a));
                }
                return most;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float now = _Film.x, dot_ = _Film.y, shaky = _Film.z;
                float2 uv = i.uv + (float2(Noise(float2(now * 7.0, 1.0)), Noise(float2(now * 7.0, 5.0))) - 0.5) * 0.0016 * shaky, px = i.uv * _MainTex_TexelSize.zw;
                float4 here = Seen(uv);
                float3 c = Look(here.rgb), glow = 0.0;
                for (int k = 0; k < 12; k++) glow += max(Look(Seen(uv + float2(cos(k * 2.4), sin(k * 2.4)) * (2.0 + k * 2.4) * dot_ * _MainTex_TexelSize.xy).rgb) - 0.55, 0.0);
                c += glow * 0.13;
                c = lerp(c, 0.92, Halo(uv, 3.2 * dot_) * 0.75 * here.a);
                c += Halo(uv, 16.0 * dot_) * 0.05 * here.a;
                float colour = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));

                // Rain, three sheets of it
                float lean = 0.09 + _Film.w;
                float2 q = float2(uv.x * _MainTex_TexelSize.z / _MainTex_TexelSize.w, uv.y);
                q = float2(q.x * cos(lean) - q.y * sin(lean), q.x * sin(lean) + q.y * cos(lean));
                for (int s = 0; s < 3; s++)
                {
                    float2 r = q * float2(16.0 + s * 13.0, 1.6 + s * 1.3) + float2(s * 3.7, now * (3.3 - s * 0.5));
                    float2 cell = floor(r), f = r - cell;
                    c += step(0.72, Hash2(cell + s * 9.0)) * (1.0 - smoothstep(0.0, 0.05, abs(f.x - 0.3 - 0.4 * Hash2(cell + 1.0)))) * smoothstep(0.0, 0.35, f.y) * (1.0 - smoothstep(0.65, 1.0, f.y)) * (0.15 - 0.03 * s);
                }

                float light = Grey(c);
                if (colour < 0.12)
                {
                    light = lerp(light, smoothstep(0.0, 0.95, light), 0.55) * 1.05;
                    c = light * float3(1.0, 0.985, 0.95);
                }
                c += (Hash2(floor(px) + floor(now * 24.0) * 17.0 % 512.0) - 0.5) * 0.085 * (1.0 - 0.5 * light);
                float2 v = i.uv - 0.5;
                c *= 1.0 - dot(v, v) * 1.15;
                c *= 1.0 - 0.03 * shaky * Hash1(floor(now * 18.0));
                float scratch = Hash1(floor(now * 6.0));
                c += 0.10 * shaky * (1.0 - smoothstep(0.0, 1.2, abs(uv.x - scratch) * _MainTex_TexelSize.z / dot_)) * step(0.72, Hash1(floor(now * 6.0) + 4.0));
                c = lerp(c, 1.0 - c, _Shock.x) * _Shock.y;
                return HangOut(saturate(c), 1.0);
            }
            ENDCG
        }
    }
}
