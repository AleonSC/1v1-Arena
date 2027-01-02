// The last thing a picture goes through: ink along every edge, and paper. Edges are where the alpha of the other shaders jumps: see Key in Strip.cginc.
Shader "Arena/StripPage"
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
            #include "Strip.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Page;  // how fast it goes, how far the page is turned (0 to 1), how big the burst round the edges is, and how thick a thin line is in pixels
            float4 _Burst; // its colour; and where the road ends, up from the bottom
            float4 _Odd;   // three numbers that change a dozen times a second; and where the road ends, from the left

            // Always in the middle of a pixel: halfway between two there's a colour that is nowhere.
            float At(float2 uv) { return tex2Dlod(_MainTex, float4((floor(uv * _MainTex_TexelSize.zw) + 0.5) * abs(_MainTex_TexelSize.xy), 0, 0)).a; }
            // How sharply it bends there: nothing for whatever lies flat, however steep.
            float Bend(float2 uv, float2 d, float k) { return abs(At(uv + d) + At(uv - d) - 2 * k); }
            float Cross(float2 uv, float2 d, float k) { return max(Bend(uv, float2(d.x, 0), k), Bend(uv, float2(0, d.y), k)); }
            float Slant(float2 uv, float2 d, float k) { return max(Bend(uv, d, k), Bend(uv, float2(d.x, -d.y), k)); }

            half4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv, size = _MainTex_TexelSize.zw, px = abs(_MainTex_TexelSize.xy), pen = px * _Page.w;
                float2 at = uv * size;
                // The hand that drew it isn't quite steady, and the colours were printed a hair beside the lines.
                float2 hand = (float2(Noise(at / (_Page.w * 17) + _Odd.xy), Noise(at / (_Page.w * 17) + _Odd.yx + 31)) - 0.5) * pen * 1.1;
                half3 c = tex2Dlod(_MainTex, float4(uv + pen * 0.45, 0, 0)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif

                float2 q = uv + hand; float k = At(q);
                // The nearer an edge the more of these circles reach it: that makes a line that is dark in the middle and soft at its sides.
                float one = Cross(q, pen * 0.75, k), two = Slant(q, pen * 0.95, k), three = Cross(q, pen * 1.95, k), four = Slant(q, pen * 1.90, k);
                // Far away only the largest shapes are worth a line, and only a thin one.
                float far = saturate((k - 0.60) * 5) * step(k, 0.97), near = saturate((0.60 - k) * 8), least = lerp(0.022, 0.085, far), most = least * 1.7;
                float ink = lerp(1, 0.6, far) * (0.75 * smoothstep(least, most, one) + 0.35 * smoothstep(least, most, two)) + near * (0.45 * smoothstep(0.05, 0.08, three) + 0.40 * smoothstep(0.05, 0.08, four));
                ink = saturate(ink) * step(0.01, k);
                c = lerp(c, half3(0.055, 0.030, 0.120), ink);

                // Lines of speed, from the end of the road outwards.
                float2 off = (uv - float2(_Odd.w, _Burst.w)) * float2(size.x / size.y, 1); float r = length(off), turn = atan2(off.y, off.x) / 6.2832 + 0.5;
                float s = turn * 110, cell = floor(s), h = Hash(float2(cell, floor(_Odd.z))), from = lerp(1.10, 0.40, _Page.x) + 0.40 * frac(h * 17.3);
                float half_ = saturate((r - from) * 0.9) * (0.20 + 0.30 * frac(h * 5.1));
                half streak = step(h, 0.50 * _Page.x + 0.02) * step(0.02, _Page.x) * saturate((half_ - abs(frac(s) - 0.5)) * r * size.y * 0.057 + 0.5) * step(0.001, half_);
                c = lerp(c, h < 0.13 ? half3(0.055, 0.030, 0.120) : half3(1.0, 0.99, 0.93), streak * 0.92);

                // A burst: spikes that reach in from all sides.
                if (_Page.z > 0.01)
                {
                    s = turn * 34; cell = floor(s); h = Hash(float2(cell, 5 + floor(_Odd.x)));
                    float edge = length(float2(0.5 * size.x / size.y, 0.5)), tip = lerp(edge * 1.02, edge * (0.50 + 0.30 * h), _Page.z);
                    float in_ = (r - tip) / max(edge - tip, 1e-3) * 0.62 - abs(frac(s) - 0.5), line_ = 5 * _Page.w / max(r * size.y * 0.185, 1);
                    c = lerp(c, half3(0.055, 0.030, 0.120), step(0, in_));
                    c = lerp(c, lerp(_Burst.rgb, half3(1, 0.97, 0.75), step(0.34, in_)), step(line_, in_));
                }

                // Paper, and more ink towards the corners.
                c *= 0.965 + 0.05 * Noise(at * 0.45) * Noise(at * 0.11 + 9) + 0.02 * Hash(at);
                float2 v = uv - 0.5; c = lerp(c, half3(0.10, 0.05, 0.22), 0.55 * Dots(at, saturate(dot(v, v) * 1.5 - 0.36)));
                // Turning the page: dots that run together.
                if (_Page.y > 0.001) c = lerp(c, half3(0.055, 0.030, 0.120), Dots(at, saturate(_Page.y * 2.2 - (1 - uv.x) * 0.8 - 0.25), size.y / 17));
                return half4(Lin(saturate(c)), 1);
            }
            ENDCG
        }
    }
}
