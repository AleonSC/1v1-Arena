// A burst of light where a blow lands. _What: how far it is, 0 to 1, which kind (0 hit, 1 parry, 2 block, 3 a narrow escape), and a number of its own.
Shader "Arena/Dress Ring"
{
    Properties { _What ("How far, which, any number", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Blend One One
        ZWrite Off
        ZTest Always
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            float4 _What, _Glow;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.vertex.xy * 2.0; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float k = _What.x, kind = _What.y, f = 1.0 - k, d = length(i.uv), a = atan2(i.uv.y, i.uv.x) + _What.z, r = 0.2 + 0.72 * (1.0 - f * f * f);
                float3 c = _Glow.rgb * ((1.0 - smoothstep(0.0, (kind > 2.5 ? 0.018 : 0.05) * f + 0.008, abs(d - r))) * f * (kind > 2.5 ? 1.1 : 1.8) * (kind < 0.5 || kind > 2.5 ? 1.0 : step(0.25, frac(a * (kind > 1.5 ? 2.5 : 7.0) / 3.14159))));
                if (kind < 1.5)
                {
                    float n = (a + 3.15) * (kind > 0.5 ? 5.0 : 9.0), ray = pow(Any(float2(floor(n), _What.z)), 3.0), l = ray * (0.35 + 0.6 * (1.0 - f * f)) + 0.0001;
                    c += (_Glow.rgb + 0.35) * ((1.0 - smoothstep(l * 0.2, l, d)) * smoothstep(0.25, 0.5, 0.75 - abs(frac(n) - 0.5)) * f * f * 0.95);
                    c += (_Glow.rgb * 0.7 + 0.45) * (exp(-d * d * (70.0 + k * 200.0)) * f * f * 1.6);
                }
                if (kind > 0.5 && kind < 1.5)
                {
                    float2 q = abs(i.uv);
                    c += (_Glow.rgb * 0.4 + 0.9) * ((exp(-q.y * (60.0 + k * 120.0)) * (1.0 - smoothstep(0.0, 1.0, q.x)) + exp(-q.x * (60.0 + k * 120.0)) * (1.0 - smoothstep(0.0, 1.0, q.y))) * f * f * 1.6);
                }
                return float4(c * (1.0 - smoothstep(0.9, 1.0, d)), 1.0);
            }
            ENDCG
        }
    }
}
