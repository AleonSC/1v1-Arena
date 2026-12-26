// What isn't solid: fire, glow, shafts of light, shadows on the floor, and whatever a cartoon needs.
Shader "Arena/LoopsAir"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Loops.cginc"

            // uv: -1 to 1 both ways; uv1: what it is, and a number of its own
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)));
                o.color = v.color; o.uv = float4(v.uv, v.uv1);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 u = i.uv.xy; float kind = i.uv.z, seed = i.uv.w, r = length(u), a = i.color.a;
                float3 c = i.color.rgb;
                float w = max(length(fwidth(u)), 1e-4);
                if (kind < 0.5) { float k = saturate(1.0 - r); k *= k; return float4(c * k * a, 0); }                       // a glow
                if (kind < 1.5)
                {
                    // A tongue of fire, drawn anew all the time
                    float2 q = float2(u.x, u.y * 0.5 + 0.5);
                    float t = _LoopsClock.x, lick = tex2D(_LoopsBrush, float2(seed + u.x * 0.10, q.y * 0.16 - t * 0.55)).b - 0.5;
                    q.x += lick * 1.5 * q.y + sin(q.y * 5.0 - t * 9.0 + seed * 40.0) * 0.14 * q.y;
                    float body = (1.0 - q.y) * (0.45 + 1.4 * q.y) * 0.95 - abs(q.x) * 0.80, e = fwidth(body) + 1e-4;
                    float ink = saturate(body / e + 0.5), red = saturate((body - 0.050) / e + 0.5), gold = saturate((body - 0.20) / e + 0.5), core = saturate((body - 0.36) / e + 0.5);
                    float3 f = lerp(lerp(lerp(float3(0.42, 0.06, 0.10), float3(0.96, 0.30, 0.10), red), float3(1.0, 0.72, 0.16), gold), float3(1.0, 0.97, 0.72), core);
                    return float4(f * ink * a, ink * a);
                }
                if (kind < 2.5) { float edge = tex2D(_LoopsBrush, u * 0.13 + seed).r - 0.5, k = smoothstep(0.03, -0.03, r + edge * 0.10 - 0.86) * a; return float4(INK * 0.55 * k, k); }  // a shadow
                if (kind < 3.5)
                {
                    // Bang
                    float turn = atan2(u.y, u.x), spike = abs(frac(turn / 6.2832 * 9.0 + seed) - 0.5) * 2.0, out_ = lerp(0.52, 0.98 - 0.22 * Hash(floor(turn / 6.2832 * 9.0 + seed) + seed), spike);
                    float ink = saturate((out_ - r) / w + 0.5), in_ = saturate((out_ - 0.085 - r) / w + 0.5), core = saturate((out_ * 0.62 - r) / w + 0.5);
                    return float4(lerp(INK, lerp(c, CREAM, core), in_) * ink * a, ink * a);
                }
                if (kind < 4.5) { float s = tex2D(_LoopsBrush, float2(u.x * 0.22 + seed, u.y * 0.02 + _LoopsClock.x * 0.004)).b, k = saturate(1.0 - abs(u.x)) * saturate(0.5 - u.y * 0.5) * (0.4 + smoothstep(0.35, 0.6, s)); return float4(c * k * a, 0); }  // a shaft of light
                if (kind < 5.5) { float k = saturate((1.0 - abs(u.y)) * 2.2) * saturate((1.0 - abs(u.x)) * 3.0), s = tex2D(_LoopsBrush, float2(u.x * 0.3 + seed, u.y * 0.12 + seed)).r; k *= smoothstep(0.15, 0.5, s) * a; return float4(c * k, k); }  // a stroke
                if (kind < 6.5)
                {
                    // Stand here: a ring of dashes that goes round
                    float turn = atan2(u.y, u.x) / 6.2832 + _LoopsClock.x * 0.06, dash = smoothstep(0.32, 0.28, abs(frac(turn * 12.0) - 0.5)), k = saturate((0.10 - abs(r - 0.84)) / w + 0.5) * dash;
                    return float4(c * k * a, k * a * 0.85);
                }
                if (kind < 7.5) { float k = saturate((0.92 - r) / w + 0.5), in_ = saturate((0.74 - r) / w + 0.5); return float4(lerp(INK, c, in_) * k * a, k * a); }  // a dot with a line round it
                // How far along: a ring that fills up from the top, clockwise. seed: how much
                {
                    float turn = frac(atan2(u.x, u.y) / 6.2832 + 1.0), k = saturate((0.17 - abs(r - 0.80)) / w + 0.5), in_ = saturate((0.115 - abs(r - 0.80)) / w + 0.5);
                    float3 f = lerp(INK, lerp(float3(0.20, 0.18, 0.32), c, step(turn, seed)), in_);
                    return float4(f * k * a, k * a);
                }
            }
            ENDCG
        }
    }
}
