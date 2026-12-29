// The last thing Taken's picture goes through, twice. First somebody inks it: a line round everything, thicker the nearer it is, thinner
// ones along creases and between colours. Then it's printed: three plates of dots that don't quite meet, black, and paper. See
// TakenPage.cs, and Taken.cginc for what the picture's alpha means.
Shader "Taken/Page"
{
    Properties { _MainTex ("", 2D) = "white" {} }

    CGINCLUDE
    #pragma target 3.5
    #include "Taken.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float4 _Unit;    // a dot of a screen of 1080 lines, in pixels; its inverse; how wide the picture is and how high, in those
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: ink. Out comes how black it is.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            // One over how far away it is: on anything flat that changes evenly across the screen, however steep it lies.
            float Near(float2 uv)
            {
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
                #endif
                return _ZBufferParams.z * SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)) + _ZBufferParams.w;
            }
            float Leaf(float k) { return step(abs(k - 0.07), 0.02); }
            float Key(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)).a; }

            static const float2 WAYS[4] = { float2(1.0, 0.0), float2(0.0, 1.0), float2(0.7071, 0.7071), float2(0.7071, -0.7071) };
            static const float FARS[4] = { 0.75, 1.5, 2.5, 3.7 };

            float4 frag(v2f_img i) : SV_Target
            {
                float2 px = abs(_MainTex_TexelSize.xy) * _Unit.x, at = i.uv * _Unit.zw;
                // The hand that drew it isn't quite steady, nor does it always press as hard.
                float2 uv = i.uv + (float2(Noise(float3(at / 19.0, 1.0)), Noise(float3(at / 19.0, 5.0))) - 0.5) * 2.2 * px;
                float press = 0.72 + 0.56 * Noise(float3(at / 46.0, 9.0));
                float n0 = Near(uv), k0 = Key(uv), ink = 0.0;
                [unroll] for (int r = 0; r < 4; r++)
                {
                    float far = FARS[r];
                    [unroll] for (int w = 0; w < 4; w++)
                    {
                        float2 d = WAYS[w] * far * px;
                        float na = Near(uv + d), nb = Near(uv - d), ka = Key(uv + d), kb = Key(uv - d);
                        float close = max(n0, max(na, nb)), leaf = step(max(k0, max(ka, kb)), 0.14) * max(Leaf(k0), max(Leaf(ka), Leaf(kb))); // how near the nearest of them is; nothing but leaves, or leaves and the ground
                        float jump = abs(na + nb - 2.0 * n0) / close, half_ = clamp(2.5 * pow(close * 5.0, 0.36), 0.75, 3.7) * press;
                        half_ *= lerp(1.0, 0.62 * saturate(close * 14.0) + 0.28, leaf);
                        float line_ = smoothstep(lerp(0.035, 0.16, leaf), lerp(0.06, 0.26, leaf), jump) * saturate(half_ - far + 0.5);
                        line_ *= lerp(1.0, saturate(close * 20.0 - 0.7 + saturate(jump * 3.0 - 1.2)), leaf); // far off, only where a whole field of them ends
                        // Creases, and where one colour meets another. Not where something lies over it that has no lines of its own.
                        if (r < 2)
                        {
                            float bend = abs(ka + kb - 2.0 * k0), clear_ = step(0.02, min(k0, min(ka, kb)));
                            line_ = max(line_, smoothstep(0.075, 0.115, bend) * saturate(half_ * 0.55 - far + 0.6) * clear_ * saturate(close * 26.0 - 0.25));
                        }
                        ink = max(ink, line_);
                    }
                }
                return ink * step(0.02, k0);
            }
            ENDCG
        }

        // 1: print.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _TakenInk;
            float4 _Mood;    // how fast it goes, how far the plates are out of register, how blind they are; w: where a corner is cut, for later
            float4 _Edge;    // rgb: what creeps in from the edges, w: how far
            float4 _Odd;     // three numbers that change a dozen times a second, w: how dark it gets towards the corners

            // One plate: round dots that grow with the tint and close up at 1. at: in dots of a screen of 1080 lines.
            float Screen(float2 at, float2 turn, float pitch, float tint)
            {
                float2 q = float2(at.x * turn.x + at.y * turn.y, at.y * turn.x - at.x * turn.y) * (6.2832 / pitch);
                float w = 0.5 + 0.25 * (cos(q.x) + cos(q.y)), soft = 1.1 * _Unit.y / pitch * 2.0 + 0.10; // softer than print, or it would crawl when somebody turns their head
                return saturate((tint * 1.04 - (1.0 - w)) / soft + 0.5) * step(0.02, tint);
            }

            float3 Plain(float2 uv)
            {
                float3 c = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                return c;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, px = abs(_MainTex_TexelSize.xy) * _Unit.x, at = uv * _Unit.zw;
                // Three plates, each a little off, and much further when somebody has been hit on the head.
                float slip = _Mood.y; float2 swing = float2(sin(_Odd.x), cos(_Odd.y)) * slip * 5.0;
                float2 oc = (float2(1.5, -0.8) + float2(13.0, 3.0) * slip + swing) * px, om = (float2(-1.2, -1.1) - float2(11.0, 5.0) * slip + swing) * px, oy = float2(0.4, 1.3) * px;
                float3 cmy = 1.0 - float3(Plain(uv + oc).r, Plain(uv + om).g, Plain(uv + oy).b);
                float3 here = Plain(uv);
                float black = saturate((0.16 - max(here.r, max(here.g, here.b))) * 9.0); // solid black is on the black plate, not on the other three
                cmy = lerp(cmy, 0.0, black);

                // Ink, a few of its pixels together, so that its edges are smooth.
                float2 p = abs(_MainTex_TexelSize.xy) * 0.75;
                float ink = (tex2Dlod(_TakenInk, float4(uv + p, 0, 0)).r + tex2Dlod(_TakenInk, float4(uv - p, 0, 0)).r + tex2Dlod(_TakenInk, float4(uv + float2(p.x, -p.y), 0, 0)).r + tex2Dlod(_TakenInk, float4(uv + float2(-p.x, p.y), 0, 0)).r) * 0.25;
                black = max(black, smoothstep(0.26, 0.62, ink));

                // Corners, and what creeps in from the edges: a danger in its own colour, as larger dots.
                float2 v = (uv - 0.5) * float2(1.0, 1.0); float rim = dot(v, v) * 2.0;
                float creep = saturate(_Edge.w * 1.5 * saturate(rim * 1.5 - 0.42 + 0.3 * _Edge.w));
                if (_Edge.w > 0.003) cmy = lerp(cmy, 1.0 - _Edge.rgb, Screen(at, float2(0.7071, 0.7071), 11.0, creep));
                black = max(black, Screen(at, float2(0.7071, 0.7071), 9.0, saturate(_Odd.w * (rim * 1.7 - 0.36))));

                // Lines of speed, from the middle outwards.
                float2 off = (uv - 0.5) * float2(_Unit.z / _Unit.w, 1.0); float r = length(off), turn = atan2(off.y, off.x) / 6.2832 + 0.5;
                float s = turn * 120.0, cell = floor(s), h = Hash(float3(cell, floor(_Odd.z), 3.0)), from = lerp(1.05, 0.34, _Mood.x) + 0.34 * frac(h * 17.3), wide = saturate((r - from) * 1.1) * (0.18 + 0.30 * frac(h * 5.1));
                float streak = step(h, 0.55 * _Mood.x) * saturate((wide - abs(frac(s) - 0.5)) * r * _Unit.w * _Unit.x * 0.052 + 0.5) * step(0.001, wide);
                black = lerp(black, step(h, 0.24), streak); cmy = lerp(cmy, 0.0, streak);

                // Blind: hardly any ink gets through.
                cmy = lerp(cmy, float3(0.0, 0.02, 0.35), _Mood.z * 0.88); black *= 1.0 - 0.75 * _Mood.z;

                float3 tint = float3(Screen(at, float2(0.9659, 0.2588), 4.7, cmy.r), Screen(at, float2(0.2588, 0.9659), 4.7, cmy.g), Screen(at + 1.7, float2(1.0, 0.0), 4.7, cmy.b));
                tint = lerp(lerp(cmy, tint, 0.56), 1.0, smoothstep(0.90, 0.99, cmy));
                float old = Noise(float3(at * 0.021, 1.0)) * 0.6 + Noise(float3(at * 0.35, 4.0)) * 0.25 + Noise(float3(at * 1.1, 8.0)) * 0.15;
                float3 paper = float3(0.957, 0.914, 0.795) * (0.955 + 0.075 * old), c = paper;
                c *= lerp(1.0, float3(0.085, 0.640, 0.885), tint.r); c *= lerp(1.0, float3(0.905, 0.165, 0.490), tint.g); c *= lerp(1.0, float3(1.0, 0.890, 0.085), tint.b);
                c = lerp(c, float3(0.090, 0.078, 0.110), black * (0.955 + 0.045 * Noise(float3(at * 0.9, 2.0))));

                // Paper round it, and a frame that was drawn without a ruler.
                float2 in_ = min(at, _Unit.zw - at); float edge = min(in_.x + 1.6 * (Noise(float3(at.y / 60.0, 1.0, 2.0)) - 0.5), in_.y + 1.6 * (Noise(float3(at.x / 60.0, 5.0, 2.0)) - 0.5));
                c = lerp(float3(0.090, 0.078, 0.110), c, saturate((edge - 15.5) * _Unit.x + 0.5)); c = lerp(paper, c, saturate((edge - 11.0) * _Unit.x + 0.5));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
