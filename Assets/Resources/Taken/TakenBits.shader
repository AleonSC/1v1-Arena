// Everything small that flies about in Taken: puffs, sparks, splinters, rays. One mesh of squares that TakenFx.cs writes anew every
// frame; here they turn to whoever looks, and are drawn with a line of ink round them.
Shader "Taken/Bits"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        // No lines of what's behind: the key goes to nothing
        Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Taken.cginc"

            // vertex: its middle; normal: which way it is long, in metres, or nothing; uv: the corner, -1 to 1; more: half its size, how far it's turned;
            // tangent: what it is (TakenFx.Shape), its age from 0 to 1, a number of its own, how bright
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 tangent : TANGENT; float2 uv : TEXCOORD0; float2 more : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 what : TEXCOORD1; float3 world : TEXCOORD2; float2 size : TEXCOORD3; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz, p = v.vertex.xyz; float s = sin(v.more.y), c = cos(v.more.y);
                float2 q = float2(v.uv.x * c - v.uv.y * s, v.uv.x * s + v.uv.y * c) * v.more.x;
                // Smoke and sparks right in front of an eye would be all it sees.
                if (v.tangent.x < 2.5) q *= saturate((dot(p - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz) - 0.25) / 1.3);
                if (dot(v.normal, v.normal) > 1e-8)
                {
                    // A streak: along its own way, as wide as it's told, facing the eye
                    float3 side = normalize(cross(v.normal, _WorldSpaceCameraPos - p) + 1e-5);
                    o.world = p + v.normal * v.uv.y + side * (v.uv.x * v.more.x); o.size = float2(v.more.x, length(v.normal));
                }
                else { o.world = p + right * q.x + up * q.y; o.size = v.more.xx; }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.uv = v.uv; o.what = v.tangent; o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv; float what = floor(i.what.x + 0.5), age = i.what.y, odd = i.what.z, r = length(q), a = atan2(q.y, q.x), pixel = max(length(fwidth(q)) * 0.7, 1e-4);
                float ink = pixel * 1.6 * _ScreenParams.y / 1080.0, in_, inner; // how far inside its edge a spot is, and how far inside the second colour
                float3 c = i.color.rgb, two = Shade(c);
                if (what < 0.5) // a puff of smoke: bumps all round, dark below
                {
                    float bumps = 0.80 + 0.13 * abs(sin(a * 3.0 + odd * 6.3)) + 0.06 * abs(sin(a * 5.0 + odd * 21.0));
                    in_ = bumps - r; inner = 0.62 * bumps - length(q - float2(-0.16, 0.22));
                    // It goes in holes.
                    in_ = min(in_, (Noise(float3(q * 2.1, odd * 40.0)) - age * age * 1.25 + 0.18) * 0.9);
                }
                else if (what < 1.5) { float ray = 0.34 + 0.62 * pow(abs(cos(a * 2.0)), 9.0); in_ = ray - r; inner = 0.45 * ray - r; two = c; c = 1.0; ink *= 0.8; } // a spark
                else if (what < 2.5) { float2 b = abs(q) - float2(0.95, 0.24 + 0.3 * frac(odd * 7.0)); in_ = -max(b.x, b.y + 0.12 * q.x); inner = in_ - 0.12 + 0.3 * q.y; } // a splinter
                else if (what < 3.5) { in_ = (1.0 - abs(q.x)) * 0.9 - saturate(q.y * 0.5 + 0.3) * 0.5; inner = in_ - 0.35; two = c; c = 1.0; ink = 0.0; } // a streak
                else if (what < 4.5) { float wide = 0.16 * (1.0 - age) + 0.01, line_ = 0.86 + 0.05 * sin(a * 9.0 + odd * 6.0); in_ = wide - abs(r - line_); inner = in_ - wide * 0.45; two = c; c = 1.0; } // a ring
                else if (what < 5.5) // a flash with points
                {
                    float n = 9.0, t = a / 6.2832 * n + odd * 5.0, point_ = abs(frac(t) - 0.5) * 2.0, long_ = 0.62 + 0.36 * Hash(float3(floor(t), odd, 1.0)), star = lerp(0.42, long_, point_ * point_);
                    in_ = star - r; inner = star * 0.62 - r; two = c; c = 1.0;
                }
                else if (what < 6.5) // a ball of something unhealthy: white, the player's colour, and black bubbles round it
                {
                    in_ = 0.60 + 0.05 * sin(a * 7.0 + _TakenMoon.w * 17.0) - r; inner = 0.36 - r; two = c; c = 1.0;
                    float bubble = 0.0; [unroll] for (int k = 0; k < 7; k++) { float b = k * 0.8976 + _TakenMoon.w * (k % 2 ? 3.0 : -2.2); bubble = max(bubble, step(length(q - float2(cos(b), sin(b)) * (0.78 + 0.05 * sin(_TakenMoon.w * 9.0 + k))), 0.05 + 0.028 * (k % 3))); }
                    if (bubble > 0.5) { in_ = max(in_, 0.2); c = 0.0; two = 0.0; }
                }
                else { in_ = 0.9 - r; inner = 0.5 - r; two = c; c = 1.0; ink *= 0.6; } // a small light
                float there = saturate(in_ / pixel + 0.5); clip(there - 0.004);
                c = lerp(two, c, saturate(inner / pixel + 0.5));
                c = lerp(0.0, c, saturate((in_ - ink) / pixel + 0.5));
                c = TakenFar(c, i.world);
                if (_TakenEyes.y > 0.5) c = Thermal(i.what.w);
                return TakenOut(c, there);
            }
            ENDCG
        }
    }
    Fallback Off
}
