// The digital portals the cars burst out of: a ring of blocks that never settles, round a square shaft of grid lines that rushes at you.
Shader "Arena/Intro Portal"
{
    Properties
    {
        _Color ("The car's neon, as an amount of light", Vector) = (0.2, 1.2, 1.6, 1)
        _Power ("How far it is open", Float) = 1
        _Burst ("Something is coming through", Float) = 0
        _Seed ("Which one it is", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "ApexArt.cginc"

            float4 _Color;
            float _Power, _Burst, _Seed;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 own : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.own = v.vertex.xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.own.xy;
                float r = length(p), turn = atan2(p.x, -p.y) / 6.2832 + 0.5, t = _ApexTime;
                float tick = floor(t * 14.0);

                // The rim: two rows of blocks, turning against each other, each as long as it feels like just now.
                float ring = 0.0;
                for (int k = 0; k < 3; k++)
                {
                    float n = 40.0 + 16.0 * k, at = turn * n + t * (k == 1 ? -5.0 : 3.5), cell = floor(at), within = frac(at);
                    float h = ApexHash(float2(fmod(cell + n * 8.0, n) + _Seed * 7.0, tick * (k == 0 ? 0.0 : 1.0) + k * 31.0));
                    float from = 0.93 + 0.075 * k, thick = k == 0 ? 0.085 : 0.055 * step(0.45, h), out2 = k == 0 ? 0.0 : 0.10 * _Burst * h;
                    ring = max(ring, step(0.10, within) * step(within, 0.90) * step(from + out2, r) * step(r, from + out2 + thick) * (k == 0 ? 0.75 + 0.6 * h : 0.4 + h));
                }
                // Bits that have come loose.
                float2 q = floor(p * 26.0) / 26.0 + 0.019;
                float loose = step(0.965 - 0.10 * _Burst, ApexHash(q * 91.0 + tick + _Seed)) * step(1.04, r) * saturate((1.5 - r) * 2.2);

                // What is behind it: a shaft of squares.
                float3 d = normalize(mul((float3x3)unity_WorldToObject, i.world - _WorldSpaceCameraPos));
                d.z = max(abs(d.z), 0.05);
                float2 wall = float2(d.x < 0.0 ? -1.0 : 1.0, d.y < 0.0 ? -1.0 : 1.0), to = (wall - p) / (wall * max(abs(d.xy), 0.0005));
                float far = min(to.x, to.y);
                float3 hit = float3(p + d.xy * far, d.z * far);
                float side = to.x < to.y ? hit.y : hit.x, deep = hit.z + t * 9.0;
                float wide = 0.02 + far * 0.012;
                float lines = smoothstep(wide, 0.0, abs(frac(side * 2.0) - 0.5) * 0.5) + smoothstep(wide * 1.4, 0.0, abs(frac(deep * 0.8) - 0.5) * 1.25);
                float lit = step(0.80, ApexHash(floor(float2(side * 2.0 + 0.5, deep * 0.8 + 0.5)) + _Seed));
                float fade = exp(-far * 0.16);
                float3 inside = _Color.rgb * (lines * 0.9 + lit * 0.35) * fade + (_Color.rgb * 0.7 + 0.35) * (1.0 - fade) * (0.5 + 0.8 * _Burst) + 0.012;
                float full = step(r, 0.95);
                inside += (_Color.rgb * 0.8 + 0.15) * _Burst * exp(-r * 2.6) * 0.8;

                float halo = exp(-max(r - 0.95, 0.0) * 9.0) * saturate((1.5 - r) * 3.0) * (0.30 + 0.9 * _Burst) * (1.0 - full);
                float3 rim = _Color.rgb * 2.0 + 0.5;
                float block = max(ring, loose * 0.8);
                float3 light = ApexOut(inside) * full * (1.0 - saturate(ring)) + ApexOut(rim * block) * saturate(block) + ApexOut(_Color.rgb) * halo * (1.0 - saturate(block));
                float on = saturate(_Power * 5.0);
                return float4(light * on, saturate(max(full, saturate(block))) * on);
            }
            ENDCG
        }
    }
    Fallback Off
}
