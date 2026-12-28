// The photograph: what stands in front of the lens, bent round by one that sees too much. Whatever is far off is out of focus, the lamps are never quite the same in
// two pictures, and somebody's thumb may be in it.
Shader "Arena/TinPage"
{
    Properties { _MainTex ("", 2D) = "white" {} _HeldA ("", 2D) = "black" {} _HeldB ("", 2D) = "black" {} }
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
            sampler2D _HeldA;
            sampler2D _HeldB;
            float4 _MainTex_TexelSize;
            float4 _Lens;   // half of what it sees, in half heights of the picture; radians to a half height; wide / high; how bent it is to the edge: tan of half its film's height
            float4 _Tape;   // seconds; how fast it's being wound back; a jolt; how much of the picture has come up yet (or is still there), 0 to 1
            float4 _Thumbs; // from the left and from the right: how far in, and whose
            float4 _Small;  // the cameras in their own hands: one point of the film, and then as in _Lens
            float4 _InsetA; // where what Red's sees goes: its middle and half its size, in half heights of the picture (TinLens.Inset). Nothing: it's off
            float4 _InsetB; // and Blue's

            // Where on the film that spot of the picture is: x and y in half heights from the middle
            float2 Bent(float2 p, float4 lens)
            {
                float r = max(length(p), 1e-4), t = min(r * lens.y, 1.45);
                float2 q = p * (tan(t) / r) / lens.w;
                return float2(q.x / lens.z, q.y) * 0.5 + 0.5;
            }

            // How far inside of a small picture that is; below 0 it isn't
            float Inside(float2 p, float4 inset)
            {
                float2 d = inset.zw - abs(p - inset.xy);
                return inset.w > 0 ? min(d.x, d.y) : -1;
            }

            // Shadows are soft: how much of a few points around it lies in the light
            static const half3 SHADE = half3(0.50, 0.50, 0.62);
            #define LIGHT(film, uv) saturate(tex2Dlod(film, float4(uv, 0, 0)).a * 2)
            #define AROUND(film, uv, x, y) (LIGHT(film, uv) * 2 + LIGHT(film, uv + float2(x, 0)) + LIGHT(film, uv - float2(x, 0)) + LIGHT(film, uv + float2(0, y)) + LIGHT(film, uv - float2(0, y)) + LIGHT(film, uv + float2(x, y) * 0.6) + LIGHT(film, uv - float2(x, y) * 0.6) + LIGHT(film, uv + float2(-x, y) * 0.6) + LIGHT(film, uv - float2(-x, y) * 0.6)) / 10

            half3 Small(float2 p)
            {
                bool red = Inside(p, _InsetA) >= 0; float4 inset = red ? _InsetA : _InsetB;
                float2 uv = Bent((p - inset.xy) * _Small.z / inset.z, _Small); float x = _Small.x / _Small.z * 2.5, y = _Small.x * 2.5;
                half3 c; half a;
                if (red) { c = tex2Dlod(_HeldA, float4(uv, 0, 0)).rgb; a = AROUND(_HeldA, uv, x, y); }
                else { c = tex2Dlod(_HeldB, float4(uv, 0, 0)).rgb; a = AROUND(_HeldB, uv, x, y); }
                return c * lerp(SHADE, 1, a);
            }

            half3 See(float2 p)
            {
                float2 uv = Bent(p, _Lens); half4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                float dim = c.a < 0.5 ? 0 : (1 - c.a) * 2;
                float y = 0.0062 / _Lens.w * _Lens.y; half3 light = lerp(SHADE, 1, AROUND(_MainTex, uv, y / _Lens.z, y));
                if (dim < 0.04) return c.rgb * light;
                // Out of focus: a round spot of whatever else is as far off. What's near doesn't run into it
                half4 sum = half4(c.rgb, 1); float at = Hash(p * 791) * 6.283;
                for (int i = 1; i < 23; i++)
                {
                    float r = sqrt(i / 22.0) * 0.0165 * dim; at += 2.39996;
                    half4 s = tex2Dlod(_MainTex, float4(Bent(p + float2(cos(at), sin(at)) * r, _Lens), 0, 0));
                    float much = s.a < 0.5 ? 0 : saturate((1 - s.a) * 9) * (1 + 2 * smoothstep(0.75, 1.0, s.g)); sum += half4(s.rgb, 1) * much;
                }
                return sum.rgb / sum.a * light;
            }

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
                float now = _Tape.x, wild = _Tape.y, tick = floor(now * 12), fast = floor(now * 24);
                float2 p = (i.uv * 2 - 1) * float2(_Lens.z, 1), q = p;
                // Wound back by hand: the film slips in its gate
                q.y += wild * ((Hash(float2(fast, 5)) - 0.5) * 0.11 + 0.02 * sin(now * 90)); q.x += wild * (Hash(float2(fast, 9)) - 0.5) * 0.03;
                bool small = max(Inside(p, _InsetA), Inside(p, _InsetB)) >= 0;
                float3 c = small ? Small(p) : See(q);
                if (!small)
                {
                    // Somebody's thumb. It's on the big lens: the small ones have their own
                    float print, much;
                    for (int k = 0; k < 2; k++)
                    {
                        float side = k == 0 ? -1 : 1; much = Finger(p, side, k == 0 ? _Thumbs.x : _Thumbs.y, print);
                        if (much <= 0) continue;
                        float who = k == 0 ? _Thumbs.z : _Thumbs.w; float3 flesh = who < 0.5 ? float3(0.94, 0.66, 0.52) : float3(0.62, 0.38, 0.25);
                        // Light comes through at its edge, and in the middle none does
                        float3 f = lerp(flesh * float3(1.20, 0.74, 0.60), flesh * 0.78, smoothstep(0.45, 1.0, much)) * (1 + 0.035 * print);
                        c = lerp(c, f, saturate(much * 1.25));
                    }
                    if (wild > 0.001)
                    {
                        // Scratches, and less colour
                        float line_ = 0; for (int j = 0; j < 3; j++) line_ += smoothstep(0.004, 0.0, abs(p.x - (Hash(float2(fast, j * 7 + 1)) * 2 - 1) * _Lens.z)) * step(0.4, Hash(float2(fast, j * 5 + 2)));
                        float grey = dot(c, float3(0.299, 0.587, 0.114)); c = lerp(c, float3(1.05, 0.95, 0.80) * grey, wild * 0.6) + line_ * wild * 0.35;
                    }
                }

                // The lamps burn a little differently in every picture
                c *= 1 + (Hash(float2(tick, 23)) - 0.5) * (0.022 + 0.30 * wild);
                float2 v = i.uv - 0.5; c *= 1 - smoothstep(0.12, 0.62, dot(v, v)) * 0.42;
                c += (Hash(floor(i.uv * float2(_Lens.z, 1) * 700) + tick * 7) - 0.5) * 0.020;

                // The lens opens, and closes again
                float open = _Tape.w;
                if (open < 1) { float r = open * open * (length(float2(_Lens.z, 1)) + 0.1); c = lerp(c, float3(0.13, 0.085, 0.075), smoothstep(r - 0.012, r + 0.002, length(p))); }
                return half4(Lin(saturate(c)), 1);
            }
            ENDCG
        }
    }
}
