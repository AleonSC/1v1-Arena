// Light and water in the air of Loose Ball. Its corners say what it is (the last of the four numbers): 0 rain, 1 the glow round a floodlight, 2 the star of a
// kick, 3 spray, 4 the ring round the ball that says it can dash again.
Shader "Arena/Giants Fx"
{
    Properties { _Tint ("Tint", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Tags { "LightMode" = "Always" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "GiantsAir.cginc"
            float4 _Tint; // colour, and how much of it is there

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; float4 uv : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.color = v.color; o.uv = v.uv;
                if (v.uv.w < 0.5)
                {
                    // A box full of drops round whoever looks. More: which corner, and how fast this one falls
                    float3 size = float3(80.0, 44.0, 64.0), eye = _WorldSpaceCameraPos + float3(0.0, 4.0, 30.0), p = v.vertex.xyz * size;
                    p.y -= _GiantsSun.w * v.uv.z; p.x += _GiantsSun.w * v.uv.z * 0.10;
                    p += floor((eye - p) / size + 0.5) * size;
                    float3 down = normalize(float3(0.10, -1.0, 0.0)), side = normalize(cross(down, p - _WorldSpaceCameraPos));
                    p += down * v.uv.y * (1.5 + 0.02 * v.uv.z) + side * v.uv.x * 0.022;
                    o.world = p;
                    o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                    return o;
                }
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv.xy;
                float r = length(q);
                if (i.uv.w < 0.5)
                {
                    float3 v = normalize(i.world - _WorldSpaceCameraPos);
                    float a = 0.20 * smoothstep(1.0, 0.2, abs(q.y)) * smoothstep(5.0, 16.0, length(i.world - _WorldSpaceCameraPos)) * (0.55 + 1.5 * saturate(v.y * 3.0 + 0.2));
                    return float4(float3(0.72, 0.80, 0.80) * a, a * 0.35);
                }
                if (i.uv.w < 1.5)
                {
                    float a = exp(-r * 7.0) * 0.85 + exp(-r * 2.6) * 0.20;
                    a *= smoothstep(1.0, 0.55, r);
                    a += 0.10 * exp(-abs(q.y) * 38.0) * smoothstep(1.0, 0.0, abs(q.x));
                    return float4(float3(1.0, 0.86, 0.62) * a * _Tint.a, 0.0);
                }
                if (i.uv.w < 2.5)
                {
                    float turn = atan2(q.y, q.x) / 6.28318 * 13.0, k = floor(turn + 0.5), long_ = 0.62 + 0.38 * Any(float2(k, 3.0)), spike = abs(turn - k) * 2.0;
                    float out_ = lerp(long_, 0.46, spike), in_ = lerp(long_ * 0.66, 0.30, spike);
                    float a = smoothstep(0.012, -0.012, r - out_), b = smoothstep(0.012, -0.012, r - in_);
                    return float4(lerp(float3(1.0, 0.42, 0.08), float3(1.0, 0.95, 0.80), b), 1.0) * a * _Tint.a;
                }
                if (i.uv.w < 3.5)
                {
                    float a = smoothstep(1.0, 0.1, r) * (0.35 + 0.65 * Noise(q * 3.1 + i.world.xz)) * _Tint.a;
                    return float4(_Tint.rgb * a, a);
                }
                float ring = smoothstep(0.045, 0.02, abs(r - 0.90)) * _Tint.a;
                return float4(_Tint.rgb * ring, ring * 0.6);
            }
            ENDCG
        }
    }
}
