// The last thing Ripcord's picture goes through: somebody inks it, sets what shines aglow, lets a fire burn round the beasts, and when
// it matters cuts in whoever shouts. See RipPage.cs, and Rip.cginc for what the picture's alpha says.
Shader "Arena/Ripcord Page"
{
    Properties { _MainTex ("", 2D) = "white" {} }

    CGINCLUDE
    #pragma target 3.5
    #include "Rip.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    float4 _Unit;    // a dot of a screen of 1080 lines, in pixels; its inverse; how wide the picture is and how high, in those
    float4 _RipInk;  // what ink does to a colour; w: how thick the lines are
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

    float4 Pic(float2 uv) { return tex2Dlod(_MainTex, float4(uv, 0, 0)); }
    float3 Lum(float3 c) { return dot(c, float3(0.30, 0.59, 0.11)); }

    // One over how far away it is: on anything flat that changes evenly across the screen, however steep it lies.
    float Near(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
        #endif
        return _ZBufferParams.z * SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)) + _ZBufferParams.w;
    }

    static const float2 WAYS[4] = { float2(1, 0), float2(0, 1), float2(0.7071, 0.7071), float2(0.7071, -0.7071) };
    static const float FARS[4] = { 0.8, 1.6, 2.5, 3.4 };

    // Which way something faces, from how its depth runs across the screen: see Near.
    float3 Facing(float2 slope, float2 at, float n) { return normalize(float3(slope, n - dot(slope, at))); }

    // How black it is there.
    float Ink(float2 uv)
    {
        float2 px = abs(_MainTex_TexelSize.xy) * _Unit.x;
        float n0 = Near(uv), k0 = Pic(uv).a, ink = 0;
        [unroll] for (int r = 0; r < 4; r++)
        {
            float far = FARS[r];
            [unroll] for (int w = 0; w < 4; w++)
            {
                float2 d = WAYS[w] * far * px, dot_ = abs(_MainTex_TexelSize.xy), e_ = floor(d / dot_ + 0.5) * dot_; // what a spot is can't be read from between two of them
                float na = Near(uv + d), nb = Near(uv - d), ka = Pic(uv + e_).a, kb = Pic(uv - e_).a, most = max(k0, max(ka, kb));
                float close = max(n0, max(na, nb)), jump = abs(na + nb - 2 * n0) / close; // the nearest of them says how thick a line is
                jump *= 1 - 0.9 * step(max(abs(k0 - KDUST), max(abs(ka - KDUST), abs(kb - KDUST))), 0.01); // a cloud of dust is one thing, whatever it is made of
                float beast = step(0.75, most) * step(most, 0.95), half_ = _RipInk.w * 0.72 * clamp(12.4 * close, 0.42, 1.5) * (1 - 0.35 * beast);
                float line_ = smoothstep(0.045, 0.075, jump) * saturate(half_ * 1.35 - far + 0.6);
                if (r < 2) line_ = max(line_, smoothstep(0.045, 0.055, abs(ka + kb - 2 * k0)) * step(most, 0.5) * step(0.15, most) * step(0.01, min(k0, min(ka, kb))) * saturate(half_ - far + 0.75));
                ink = max(ink, line_);
            }
        }
        // Creases: where it faces another way on one side than on the other. Fur and feathers have too many of those.
        float2 e = px * 1.1, tall = 1 / float2(unity_CameraProjection[0][0], unity_CameraProjection[1][1]), at = (uv * 2 - 1) * tall, s = 2 * tall * e;
        float l = Near(uv - float2(e.x, 0)), o = Near(uv + float2(e.x, 0)), u = Near(uv - float2(0, e.y)), v = Near(uv + float2(0, e.y));
        float gx = (o - l) / (2 * s.x), gy = (v - u) / (2 * s.y);
        float a = dot(Facing(float2((n0 - l) / s.x, gy), at, n0), Facing(float2((o - n0) / s.x, gy), at, n0)), b = dot(Facing(float2(gx, (n0 - u) / s.y), at, n0), Facing(float2(gx, (v - n0) / s.y), at, n0));
        float smooth_ = step(max(max(l, o), max(u, v)) - min(min(l, o), min(u, v)), 0.08 * n0), crease = 1 - smoothstep(0.62, 0.78, min(a, b));
        ink = max(ink, crease * smooth_ * step(k0, 0.75) * step(0.01, abs(k0 - KDUST)) * saturate(n0 * 14 - 0.2) * 0.75);
        return ink * step(k0, 0.93);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // 0: ink
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target { return Ink(i.uv); }
            ENDCG
        }

        // 1: where the beasts are, small: the first in red, the second in green
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float2 Beast(float2 uv) { float k = Pic(uv).a; return float2(step(abs(k - 0.80), 0.04), step(abs(k - 0.90), 0.04)); }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = abs(_MainTex_TexelSize.xy);
                return float4((Beast(i.uv + p * float2(-1.5, -0.5)) + Beast(i.uv + p * float2(0.5, -1.5)) + Beast(i.uv + p * float2(1.5, 0.5)) + Beast(i.uv + p * float2(-0.5, 1.5))) * 0.25, 0, 1);
            }
            ENDCG
        }

        // 2: what shines, small
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 _AuraA, _AuraB;
            float3 Glow(float2 uv)
            {
                float4 c = Pic(uv);
                float shines = saturate((c.a - 0.5) * 4) * step(c.a, 0.76) * 0.40, light = smoothstep(0.96, 0.99, c.a) * 0.85, a = step(abs(c.a - 0.80), 0.04), b = step(abs(c.a - 0.90), 0.04);
                return Eye(c.rgb) * (shines + light) + _AuraA.rgb * (a * 0.16 * _AuraA.w) + _AuraB.rgb * (b * 0.16 * _AuraB.w);
            }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = abs(_MainTex_TexelSize.xy);
                return float4((Glow(i.uv + p * float2(-1.5, -0.5)) + Glow(i.uv + p * float2(0.5, -1.5)) + Glow(i.uv + p * float2(1.5, 0.5)) + Glow(i.uv + p * float2(-0.5, 1.5))) * 0.25, 1);
            }
            ENDCG
        }

        // 3: blurs, one way at a time
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 _Blur; // which way; how far, in this picture's own dots
            float4 frag(v2f_img i) : SV_Target
            {
                float2 d = abs(_MainTex_TexelSize.xy) * _Blur.xy;
                float4 c = 0; float all = 0;
                [unroll] for (int k = -6; k <= 6; k++) { float x = k * 0.42, w = exp(-0.5 * x * x); c += Pic(i.uv + d * (x * _Blur.z)) * w; all += w; }
                return c / all;
            }
            ENDCG
        }

        // 4: all of that together. From here on colours stay as they look.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _Ink, _MaskA, _MaskB, _BloomA, _BloomB;
            float4 _AuraA, _AuraB;  // what burns round each beast; w: how strongly
            float4 _AuraFar;        // how far off each of them is; how fast they burn
            float4 _Hush;           // what the world is tinted while a beast wakes, and how much

            float3 Burn(float3 c, float f, float n, float4 of, float there)
            {
                float a = step(0.36, f + n), b = step(0.78, f + n);
                a = smoothstep(0.34, 0.38, f + n); b = smoothstep(0.75, 0.81, f + n);
                float k = 0.30 * of.w * there;
                c = lerp(c, Screen(lerp(c, of.rgb * 0.9, k * 0.6), of.rgb * k), a);
                k = 0.42 * of.w * there;
                return lerp(c, Screen(lerp(c, of.rgb * 0.9, k * 0.6), of.rgb * k), b);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, p = abs(_MainTex_TexelSize.xy), at = uv * _Unit.zw;
                float4 pic = Pic(uv);
                float3 c = Eye(pic.rgb);
                bool beast = pic.a > 0.75 && pic.a < 0.95;
                float ink = tex2Dlod(_Ink, float4(uv, 0, 0)).r;
                if (ink > 0.01)
                {
                    // Ink is the darkest of what's next to it, darker still.
                    float2 q = p * _Unit.x * 1.3;
                    float3 low = min(min(Eye(Pic(uv + float2(q.x, 0)).rgb), Eye(Pic(uv - float2(q.x, 0)).rgb)), min(Eye(Pic(uv + float2(0, q.y)).rgb), Eye(Pic(uv - float2(0, q.y)).rgb)));
                    c = lerp(c, min(low, c) * _RipInk.rgb, ink * saturate(max(Near(uv), max(Near(uv + q), Near(uv - q))) * 40 + 0.12));
                }
                if (!beast) c = lerp(c, Lum(c) * _Hush.rgb, _Hush.w);
                float far = 1 / max(Near(uv), 1e-4), t = _RipTime.x;
                float3 fp = float3(at.x / 30, at.y / 62, 0);
                float2 one = tex2Dlod(_MaskA, float4(uv - float2(0, 5 / _Unit.w), 0, 0)).rg, two = tex2Dlod(_MaskB, float4(uv - float2(0, 9 / _Unit.w), 0, 0)).rg, f = one * 1.9 + two * 0.9;
                if (max(f.x, f.y) > 0.1 && pic.a < 0.95)
                {
                    float2 n;
                    n.x = Noise(fp - float3(0, t * 2.6, -t * 0.5)) * 0.62 + Noise(fp * 2.1 - float3(3, t * 5.0, 0)) * 0.36;
                    n.y = Noise(fp + float3(9, -t * 2.6, t * 0.5)) * 0.62 + Noise(fp * 2.1 - float3(7, t * 5.0, 3)) * 0.36;
                    n *= 0.46 * saturate(f * 2.2);
                    if (!beast) { c = Burn(c, f.x, n.x, _AuraA, step(_AuraFar.x - 1.6, far)); c = Burn(c, f.y, n.y, _AuraB, step(_AuraFar.y - 1.6, far)); }
                }
                c = Screen(c, tex2Dlod(_BloomA, float4(uv, 0, 0)).rgb * 0.55 + tex2Dlod(_BloomB, float4(uv, 0, 0)).rgb * 0.8);
                return float4(saturate(c), 1);
            }
            ENDCG
        }

        // 5: smooth edges, then whatever is laid over the picture
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _Kid;
            float4 _Lines;     // where they run to, how many there are, what they start from
            float4 _LineTone;  // their colour; w: changes a dozen times a second
            float4 _Grade;     // dark corners, how colourful, a flash, how black
            float4 _Cut;       // how far it has come in; who, 0 comes from the left; how far its lines have run; how sharp the picture behind it still is
            float4 _CutTone, _CutDark;

            float3 Smooth(float2 uv)
            {
                float2 p = abs(_MainTex_TexelSize.xy);
                float3 m = Pic(uv).rgb, nw = Pic(uv + p * float2(-0.5, 0.5)).rgb, ne = Pic(uv + p * float2(0.5, 0.5)).rgb, sw = Pic(uv + p * float2(-0.5, -0.5)).rgb, se = Pic(uv + p * float2(0.5, -0.5)).rgb;
                float l = Lum(m).x, a = Lum(nw).x, b = Lum(ne).x, c = Lum(sw).x, d = Lum(se).x, low = min(l, min(min(a, b), min(c, d))), high = max(l, max(max(a, b), max(c, d)));
                if (high - low < 0.035) return m;
                float2 way = float2((c + d) - (a + b), (a + c) - (b + d));
                way = clamp(way / (min(abs(way.x), abs(way.y)) + max((a + b + c + d) * 0.03125, 0.0078)), -8, 8) * p;
                float3 one = 0.5 * (Pic(uv + way * -0.16667).rgb + Pic(uv + way * 0.16667).rgb), two = one * 0.5 + 0.25 * (Pic(uv - way * 0.5).rgb + Pic(uv + way * 0.5).rgb);
                float k = Lum(two).x;
                return k < low || k > high ? one : two;
            }

            // Lines that all run to one spot, so many of them, from so far out.
            float Run(float2 at, float2 to, float n, float inner, float share, float wide, float seed)
            {
                float2 off = at - to;
                float r = length(off * float2(1, 1.25)), s = (atan2(off.y, off.x) / 6.2831853 + 0.5) * n, cell = floor(s), h = Hash(float2(cell, seed)), h2 = Hash(float2(cell + 71, seed));
                float from = inner * (0.75 + 1.0 * frac(h * 17.3)), thick = saturate((r - from) / 900) * wide * (0.35 + 0.65 * h2);
                return step(h, share) * step(from, r) * saturate((thick - abs(frac(s) - 0.5)) * r * _Unit.x * 6.2831853 / n + 0.5);
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, at = uv * _Unit.zw;
                float3 c = Smooth(uv);
                float2 v = (uv - 0.5) * float2(1.1, 1);
                c *= 1 - _Grade.x * smoothstep(0.41, 0.80, length(v));
                c = lerp(Lum(c), c, _Grade.y);
                if (_Lines.z > 0.01) c = lerp(c, _LineTone.rgb, Run(at, _Lines.xy * _Unit.zw, 170, _Lines.w, _Lines.z, 0.9, _LineTone.w) * saturate(_Lines.z * 1.6) * 0.85);
                c = lerp(c, float3(1, 1, 1), _Grade.z);
                if (_Cut.x > 0.001)
                {
                    // Everything is counted from the side it comes from, and from the top.
                    float across = _Cut.y > 0.5 ? _Unit.z - at.x : at.x, down = _Unit.w - at.y, off = (1 - _Cut.x) * 1150;
                    float edge = (lerp(700, 960, (down + 20) / 1120) - off - across) * 0.974;
                    c *= 1 - 0.28 * smoothstep(-70, 30, edge) * step(edge, 0);
                    float in_ = saturate(edge * _Unit.x + 0.5);
                    if (edge > -14)
                    {
                        float2 q = float2(across, down), face = float2(480 - off * 0.3, 330);
                        float3 back = lerp(_CutDark.rgb, _CutTone.rgb, smoothstep(0, 1.1, down / _Unit.w + 0.25 * (1 - across / _Unit.z)));
                        back = lerp(back, float3(1, 0.98, 0.94), Run(q, face, 90, 330, 0.55, 0.9, _Cut.z) * 0.75);
                        back = lerp(back, _CutDark.rgb, Run(q, face, 60, 420, 0.5, 0.9, _Cut.z + 5) * 0.8);
                        c = lerp(c, back, in_);
                        c = lerp(c, float3(0.063, 0.071, 0.122), saturate((11 - abs(edge)) * _Unit.x + 0.5));
                        c = lerp(c, float3(1, 0.98, 0.94), saturate((5.5 - abs(edge)) * _Unit.x + 0.5));
                    }
                    // Whoever shouts, an arm out over its edge. They come in a little later than the panel does.
                    float side = _Cut.y > 0.5 ? 1 : -1;
                    float2 slid = uv - float2(side * off * 1.25 / _Unit.z, 0), shade = slid + float2(side * -12, 14) / _Unit.zw;
                    float under = 0;
                    [unroll] for (int k = 0; k < 4; k++) under += tex2Dlod(_Kid, float4(shade + WAYS[k] * 3 / _Unit.zw * (k < 2 ? 1 : -1), 0, 0)).a * 0.25;
                    c *= 1 - 0.44 * under * step(abs(shade.x - 0.5), 0.5);
                    float4 kid = tex2Dlod(_Kid, float4(slid, 0, 0));
                    c = lerp(c, kid.rgb / max(kid.a, 0.01), kid.a * step(abs(slid.x - 0.5), 0.5));
                }
                c *= 1 - _Grade.w;
                return Out(c, 1);
            }
            ENDCG
        }

        // 6: whoever is cut in, by themselves: how much of them is there goes into the alpha. Colours stay as they look.
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = abs(_MainTex_TexelSize.xy) * _Unit.x * 1.3;
                float4 m = Pic(i.uv), a = Pic(i.uv + float2(p.x, 0)), b = Pic(i.uv - float2(p.x, 0)), c = Pic(i.uv + float2(0, p.y)), d = Pic(i.uv - float2(0, p.y));
                float ink = Ink(i.uv), there = step(0.01, m.a);
                // Next to them there's nothing yet, whose colour doesn't count.
                float3 low = min(min(a.a > 0.01 ? Eye(a.rgb) : 1, b.a > 0.01 ? Eye(b.rgb) : 1), min(c.a > 0.01 ? Eye(c.rgb) : 1, d.a > 0.01 ? Eye(d.rgb) : 1));
                if (there > 0.5) low = min(low, Eye(m.rgb));
                if (low.r + low.g + low.b > 2.99) low = float3(0.2, 0.15, 0.2);
                float cover = max(there, ink);
                return float4(lerp(there > 0.5 ? Eye(m.rgb) : low * _RipInk.rgb, low * _RipInk.rgb, ink) * cover, cover);
            }
            ENDCG
        }
    }
    Fallback Off
}
