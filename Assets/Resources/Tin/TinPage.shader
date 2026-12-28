// Puts what stands in front of the lens on a tape from 1996: bent round by a lens that sees too much, with the colours bleeding, lines that jitter, and a thumb on it.
Shader "Arena/TinPage"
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
            #include "Tin.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Lens;   // half of what it sees, in half heights of the picture; radians to a half height; wide / high; how bent it is to the edge: tan of half its film's height
            float4 _Tape;   // seconds; how fast it's being rewound; a jolt; how much of the picture has come up yet (or is still there), 0 to 1
            float4 _Thumbs; // from the left and from the right: how far in, and whose

            // Where on the film that spot of the screen is: x and y in half heights from the middle
            float2 Bent(float2 p)
            {
                float r = max(length(p), 1e-4), t = min(r * _Lens.y, 1.45);
                float2 q = p * (tan(t) / r) / _Lens.w;
                return float2(q.x / _Lens.z, q.y) * 0.5 + 0.5;
            }

            half3 See(float2 p)
            {
                float2 uv = Bent(p), px = abs(_MainTex_TexelSize.xy) * 1.6;
                half4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                // Edges of shadows are soft
                half a = c.a * 0.28 + 0.18 * (tex2Dlod(_MainTex, float4(uv + float2(px.x, px.y), 0, 0)).a + tex2Dlod(_MainTex, float4(uv + float2(-px.x, px.y), 0, 0)).a + tex2Dlod(_MainTex, float4(uv + float2(px.x, -px.y), 0, 0)).a + tex2Dlod(_MainTex, float4(uv - px, 0, 0)).a);
                return c.rgb * lerp(half3(0.60, 0.60, 0.70), 1, a);
            }

            static const float3 Y = float3(0.299, 0.587, 0.114), I_ = float3(0.596, -0.274, -0.322), Q = float3(0.211, -0.523, 0.312);

            float Finger(float2 p, float side, float in_, out float print)
            {
                // A big soft oval that comes in from the edge, tilted
                float wide = _Lens.z; float2 c = float2(side * (wide + 0.75 - in_ * 1.18), -0.22), d = p - c;
                float a = side * 0.42; d = float2(d.x * cos(a) - d.y * sin(a), d.x * sin(a) + d.y * cos(a));
                float r = length(d / float2(1.05, 0.80));
                print = sin(length((d - float2(-side * 0.25, 0.05)) * float2(1, 1.3)) * 74 + Noise(d * 5) * 7);
                return in_ > 0.001 ? smoothstep(1.06, 0.80, r) : 0;
            }

            half4 frag (v2f_img i) : SV_Target
            {
                float now = _Tape.x, wild = _Tape.y, high = 480; float2 uv = i.uv;
                float row = floor(uv.y * high), tick = floor(now * 30);
                // Every line starts a little too early or too late; at the bottom the heads change over
                float shake = (Hash(float2(row, tick)) - 0.5) * 0.0011 + (Noise(float2(uv.y * 9, now * 3)) - 0.5) * 0.0012;
                float foot = smoothstep(0.036, 0.0, uv.y); shake += foot * (0.020 + 0.05 * (Noise(float2(row * 0.6, tick)) - 0.5));
                float band = 0;
                if (wild > 0.001)
                {
                    // Tracking gone: bands that roll through, torn sideways
                    band = smoothstep(0.72, 0.95, sin(uv.y * 17 + now * 31) * 0.5 + 0.5 + 0.22 * (Hash(float2(row, tick)) - 0.5));
                    shake += wild * (band * 0.10 * (Hash(float2(floor(row / 3), tick)) - 0.35) + 0.008 * sin(uv.y * 60 + now * 80));
                }
                uv.x += shake + _Tape.z * 0.02 * sin(uv.y * 40 + now * 90) * (1 - uv.y);
                float2 p = (uv * 2 - 1) * float2(_Lens.z, 1); float dx = 1.0 / 360;

                // Sharp enough in brightness, and colours that run to the right
                half3 mid = See(p), l1 = See(p - float2(dx, 0)), r1 = See(p + float2(dx, 0)), l2 = See(p - float2(dx * 3.4, 0)), r2 = See(p + float2(dx * 2.0, 0)), l3 = See(p - float2(dx * 6.4, 0));
                float y = dot(mid, Y) * 0.56 + (dot(l1, Y) + dot(r1, Y)) * 0.22; y += (y - (dot(l2, Y) + dot(r2, Y)) * 0.5) * 0.34;
                half3 soft = mid * 0.22 + l1 * 0.2 + r1 * 0.12 + l2 * 0.24 + r2 * 0.05 + l3 * 0.17;
                float ci = dot(soft, I_) * 1.12, cq = dot(soft, Q) * 1.12;
                if (wild > 0.001) { float k = wild * (0.55 + band * 0.4); ci *= 1 - k; cq *= 1 - k; y = lerp(y, y * 0.86 + 0.09, wild); }
                float3 c = float3(y + 0.956 * ci + 0.621 * cq, y - 0.272 * ci - 0.647 * cq, y - 1.106 * ci + 1.703 * cq);

                // What's bright glows
                half3 g = See(p + float2(0.05, 0.03)) + See(p + float2(-0.05, 0.03)) + See(p + float2(0.0, -0.06)) + See(p + float2(0.10, -0.02)) + See(p + float2(-0.10, -0.02));
                c += max(g / 5 - 0.62, 0) * 0.42;

                // Somebody's thumb
                float print, much;
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1 : 1; much = Finger((i.uv * 2 - 1) * float2(_Lens.z, 1), side, k == 0 ? _Thumbs.x : _Thumbs.y, print);
                    if (much <= 0) continue;
                    float who = k == 0 ? _Thumbs.z : _Thumbs.w; float3 flesh = who < 0.5 ? float3(0.92, 0.58, 0.45) : float3(0.62, 0.36, 0.24);
                    // Light comes through at its edge, and in the middle none does
                    float3 f = lerp(flesh * float3(1.25, 0.70, 0.55), flesh * 0.70, smoothstep(0.45, 1.0, much)) * (1 + 0.035 * print);
                    c = lerp(c, f, saturate(much * 1.25));
                }

                // The tape itself
                float grain = Hash(float2(floor(i.uv.x * 640) + tick * 7, row + tick * 13)) - 0.5;
                c += grain * (0.045 + 0.10 * wild);
                float drop = step(0.99965, Hash(float2(row, tick + 3))) * step(Hash(float2(row + 5, tick)), i.uv.x) * step(i.uv.x, Hash(float2(row + 5, tick)) + 0.14); c = lerp(c, 0.93, drop * 0.8);
                float snow = step(1 - max(foot * 0.50, wild * band * 0.45), Hash(float2(floor(i.uv.x * 420) + tick * 3, row * 1.7 + tick * 5))); c = lerp(c, 0.82, snow * 0.75);
                c *= 0.955 + 0.09 * smoothstep(0.2, 0.8, abs(frac(i.uv.y * high) * 2 - 1));
                float2 v = i.uv - 0.5; c *= 1 - dot(v, v) * 0.42;
                c = lerp(c, float3(0.085, 0.075, 0.095) + c * 0.93, 0.8);

                // Switched on, and off again: a line, then a picture
                float open = _Tape.w;
                if (open < 1)
                {
                    float line_ = abs(i.uv.y - 0.5) * 2, h = saturate(open * 1.6 - 0.2); h = max(h * h, 0.004);
                    float in2 = step(line_, h) * step(abs(i.uv.x - 0.5) * 2, saturate(open * 5));
                    c = lerp(float3(0.02, 0.02, 0.035) + grain * 0.03, lerp(float3(0.9, 0.95, 1), c, saturate(open * 1.5 - 0.35)), in2);
                }
                return half4(Lin(saturate(c)), 1);
            }
            ENDCG
        }
    }
}
