// Draws the picture: ink where the keys jump, warm greys and two colours of paint, and then everything that happens to a film in ninety years.
// See Fair.cginc for what's in _MainTex, which is up to twice as wide and high as the screen.
Shader "Arena/FairPage"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Fair.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Page;  // how thick a line is at most, in its pixels; how many of those make one on screen; how worn the film is; a flash
            float4 _Iris;  // the circle that's left of the picture: where, how large (in heights), and wide / high
            float4 _Odd;   // three numbers that change a dozen times a second, and one that does all the time

            half4 At(float2 uv) { return tex2Dlod(_MainTex, float4((floor(uv * _MainTex_TexelSize.zw) + 0.5) * abs(_MainTex_TexelSize.xy), 0, 0)); }

            half3 Paint(half4 c)
            {
                half3 grey = c.r * half3(1, 0.955, 0.86);
                // Shadows of the two colours are deeper, not greyer
                half3 dye = c.g > 0.75 ? half3(0.10, 0.29, 0.80) : half3(0.86, 0.13, 0.09);
                return c.g < 0.25 ? grey : dye * (c.r * 1.08 + 0.02);
            }

            half4 frag (v2f_img i) : SV_Target
            {
                float2 size = _MainTex_TexelSize.zw, px = abs(_MainTex_TexelSize.xy), at = i.uv * size / _Page.x;
                // A hand draws it, not a ruler, and again for every other picture
                float2 hand = float2(Wash(at / 34 + _Odd.xy), Wash(at / 34 + _Odd.yx + 31)) * px * _Page.x * 0.95;
                float2 uv = i.uv + hand;

                half4 mid = At(uv);
                half3 c = Paint(mid);
                if (_Page.y > 1.2) c = (Paint(At(uv + px * float2(0.5, 0.5))) + Paint(At(uv + px * float2(-0.5, 0.5))) + Paint(At(uv + px * float2(0.5, -0.5))) + Paint(At(uv - px * float2(0.5, 0.5)))) * 0.25;

                // How thick, first: that's up to whatever is nearest here
                float key = floor(mid.a * 255 + 0.5), pen = mid.b, r = _Page.x; int k;
                for (k = 0; k < 6; k++) { float a = k * 1.0472; pen = max(pen, At(uv + float2(cos(a), sin(a)) * px * r * 0.8).b); }
                // And then how much of a circle that size is somebody else
                float round_ = 0, crease = 0, reach = max(r * pen, 0.9);
                for (k = 0; k < 16; k++)
                {
                    float a = k * 2.39996, d = sqrt((k + 0.5) / 16);
                    float o = floor(At(uv + float2(cos(a), sin(a)) * d * px * reach).a * 255 + 0.5), jump = abs(o - key);
                    float both = step(0.5, min(o, key));
                    // Up to 4 apart, and in the same ten: one thing's own edge
                    float own = step(abs(floor(o / 10) - floor(key / 10)), 0.5) * step(9.5, min(o, key));
                    round_ += both * step(0.5, jump) * (1 - own);
                    crease += both * step(0.5, jump) * own * step(d, 0.62);
                }
                float wob = 0.75 + 0.5 * Noise(at / 11 + _Odd.xy), ink = smoothstep(0.4, 3.4, round_ * wob) * smoothstep(0.02, 0.12, pen);
                ink = max(ink, 0.88 * smoothstep(0.5, 2.6, crease * wob) * smoothstep(0.08, 0.45, pen));
                c = lerp(c, half3(0.055, 0.05, 0.045), ink);

                // The film
                float2 v = i.uv * 2 - 1, s = i.uv * size / _Page.y;
                c *= 1 - 0.42 * pow(saturate(dot(v * v, half2(0.72, 0.68))), 1.7);
                c = c * (0.985 + 0.03 * _Odd.z) + 0.012;
                c += (Hash(floor(s / max(1, size.y / _Page.y / 900)) + _Odd.w * 917) - 0.5) * 0.085 * _Page.z;
                float2 tile = floor(s / (size.y / _Page.y) * 9 + _Odd.xy * 3), in_ = frac(s / (size.y / _Page.y) * 9 + _Odd.xy * 3) - 0.5;
                float spot = Hash(tile + _Odd.x * 7), big = 0.012 + 0.03 * frac(spot * 91);
                if (spot > 0.985) c = lerp(c, frac(spot * 377) > 0.45 ? half3(0.06, 0.055, 0.05) : half3(0.95, 0.92, 0.84), smoothstep(big, big * 0.6, length(in_ * float2(1, 0.6 + frac(spot * 53)))) * 0.7 * _Page.z);
                float line_ = abs(i.uv.x - frac(_Odd.x * 0.37)) * size.x / _Page.y / max(1, size.y / _Page.y / 900);
                c += 0.10 * _Page.z * step(line_, 0.8) * step(0.35, Noise(float2(i.uv.y * 5, _Odd.y))) * step(0.4, frac(_Odd.y * 0.61));
                c = lerp(c, half3(1, 0.97, 0.88), _Page.w);

                float edge = length((i.uv - _Iris.xy) * float2(_Iris.w, 1)) - _Iris.z;
                c = lerp(c, half3(0.045, 0.04, 0.035), saturate(edge * size.y / _Page.y * 0.5 + 0.5));
                return half4(Lin(saturate(c)), 1);
            }
            ENDCG
        }
    }
}
