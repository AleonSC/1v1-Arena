// Makes a film from 1903 of what BullStage has lit: brown and white, only the strongest colours tinted by hand afterwards and never quite where they
// belong, with grain, dust, scratches and a frame that has worn edges. The numbers are those of the mock-up, Mockups/TinBull/finish.py, in dots of
// a picture 1080 high.
Shader "Arena/Bull Page"
{
    Properties { _MainTex ("", 2D) = "white" {} _Grain ("", 2D) = "gray" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _Grain;
            float4 _Page; // the picture's shape; the number of this frame of the film; how much of it moves, 0 or 1; 1: colours are linear
            float4 _Iris; // where the shutter is open, and how far (in heights of the picture); how much lighter this frame is

            float4 Rough(float2 p) { return tex2Dlod(_Grain, float4(p, 0, 0)); }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            float3 Seen(float2 uv)
            {
                float3 c = min(tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb, 6.0);
                c = 1.0 - exp(-c * 1.12); // the film can't take any more
                return pow(max(c, 0.0), 0.4545);
            }
            float Grey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 one = float2(1.0 / (1080.0 * _Page.x), 1.0 / 1080.0), uv = i.uv;
                float n = _Page.y, moves = _Page.z;
                // It never lies quite still in the projector
                uv += (float2(Hash(float2(n, 3.0)), Hash(float2(n, 7.0))) - 0.5) * one * 1.6 * moves;
                float2 px = uv / one; // from the bottom left

                // A little out of focus, and light runs out of what is bright
                float3 g = Seen(uv) * 0.28;
                for (int k = 0; k < 6; k++) { float a = k * 1.0472; g += Seen(uv + float2(cos(a), sin(a)) * one * 1.5) * 0.12; }
                float bloom = 0.0;
                for (int k = 0; k < 10; k++) { float a = k * 2.39996, r = 5.0 + 2.6 * k; bloom += max(Grey(Seen(uv + float2(cos(a), sin(a)) * one * r)) - 0.55, 0.0) * 0.1; }
                float t = saturate((Grey(g) - 0.05) * 1.3);
                t = pow(t, 0.98) + bloom * 0.6;
                float3 base = float3(pow(t, 0.92), pow(t, 1.02) * 0.95, pow(t, 1.18) * 0.82) * 0.97 + float3(0.045, 0.038, 0.032);

                // Tinted by hand, a little beside it
                float4 slip = Rough(px / 2600.0 + 0.13);
                float2 off = uv - float2(4.0 + (slip.b - 0.5) * 9.0, -2.5 + (slip.g - 0.5) * 5.0) * one;
                float3 hue = 0.0; float much = 0.0;
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 2.39996, r = 1.9 * sqrt(k + 0.2) * 1.25;
                    float3 c = Seen(off + float2(cos(a), sin(a)) * one * r);
                    float most = max(c.r, max(c.g, c.b)), least = min(c.r, min(c.g, c.b)), m = saturate(((most - least) / (most + 0.02) - 0.27) * 3.4);
                    hue += c / (most + 0.02) * m / 9.0; much += m / 9.0;
                }
                float wash = clamp(1.0 + (Rough(px / 1500.0 + 0.5).b - 0.5) * 1.1, 0.6, 1.25), tint = saturate(much * 0.85 * wash);
                float3 f = base * (1.0 - tint) + pow(max(base, 0.0), 0.8) * (hue / max(much, 0.05) * 1.18) * tint;

                // Worn: darker outside, uneven from side to side, grain
                float2 q = abs(i.uv * 2.0 - 1.0);
                f *= 1.0 - 0.6 * saturate((pow(q.x, 2.2) + pow(q.y, 2.2)) * 0.5);
                f *= 1.0 + (Rough(float2(px.x / 3000.0, 0.21)).b - 0.5) * 0.22;
                f *= _Iris.w;
                float2 seat = float2(Hash(float2(n, 11.0)), Hash(float2(n, 17.0)));
                f += (Rough(px / 256.0 + seat).r - 0.5) * 0.105 + (Rough(px / 560.0 + seat.yx).r - 0.5) * 0.05;

                // Scratches, that stay for a moment, and dust, that is gone with the next frame
                for (int k = 0; k < 5; k++)
                {
                    float2 id = float2(k * 13.0 + 1.0, floor(n / (9.0 + k * 5.0)));
                    float x = Hash(id) * 1080.0 * _Page.x + (Rough(float2(px.y / 5200.0, Hash(id + 3.0))).b - 0.5) * 26.0, from = Hash(id + 5.0) * 1080.0;
                    f += saturate(1.0 - abs(px.x - x)) * (0.04 + 0.11 * Hash(id + 9.0)) * step(from, px.y) * step(px.y, from + 260.0 + 700.0 * Hash(id + 6.0));
                }
                float2 cell = floor(px / 130.0), dust = float2(Hash(cell + n * 0.37), Hash(cell.yx + n * 0.71 + 5.0));
                if (moves > 0.5 && Hash(cell + n * 1.7 + 9.0) > 0.86)
                {
                    float2 d = px - (cell + 0.12 + 0.76 * dust) * 130.0;
                    float a = dust.x * 6.28, long_ = 1.0 + 1.6 * dust.y;
                    d = float2(d.x * cos(a) + d.y * sin(a), (d.y * cos(a) - d.x * sin(a)) * long_);
                    f += (dust.y > 0.45 ? -0.5 : 0.38) * saturate(1.2 + 4.0 * dust.x * dust.x - length(d));
                }

                // The shutter, and the frame
                float2 mid = (i.uv - _Iris.xy) * float2(_Page.x, 1.0);
                f *= saturate((_Iris.z - length(mid) + (Rough(i.uv * 1.7).g - 0.5) * 0.01) * 160.0);
                float2 size = float2(1080.0 * _Page.x, 1080.0), at = i.uv * size, in_ = min(at, size - at);
                float edge = 46.0 - length(max(46.0 - in_, 0.0)) + (Rough(at / 900.0 + floor(n / 3.0) * 0.17 * moves).b - 0.5) * 9.0;
                f = saturate(f) * saturate((edge - 4.0) / 2.5);
                if (_Page.w > 0.5) f = pow(max(f, 0.0), 2.2);
                return float4(f, 1.0);
            }
            ENDCG
        }
    }
}
