// Smoke, fire, sparks, blood and flashes. ShoulderPuffs.cs turns the cards to the camera. Colour is a quarter of a light's strength;
// alpha: how much is there. uv: over the card, then a number of its own, and what it is:
// 0 smoke, 1 fire that cools to smoke (the third number's whole part: how cold), 2 a glow, 3 a streak, 4 a drop, 5 a flash of a gun.
Shader "Arena/Shoulder Puff"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Cull Off ZWrite Off Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.world = v.vertex.xyz; o.pos = mul(UNITY_MATRIX_VP, float4(v.vertex.xyz, 1.0)); o.color = v.color; o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.uv.w + 0.5), r = length(i.uv.xy - 0.5) * 2.0, own = frac(i.uv.z), soft = smoothstep(0.15, 0.7, length(i.world - _WorldSpaceCameraPos));
                float3 c = Paint(i.color.rgb) * 4.0;
                if (kind == 2.0) { float g = saturate(1.0 - r); return Out(c * g * g * i.color.a * 4.0, 0.0); }
                if (kind == 3.0) { float g = saturate(1.0 - abs(i.uv.y - 0.5) * 2.0) * smoothstep(0.0, 0.3, i.uv.x) * smoothstep(1.0, 0.85, i.uv.x); return Out(c * g * i.color.a * 14.0, 0.0); }
                if (kind == 4.0) { float g = (1.0 - smoothstep(0.7, 1.0, r)) * i.color.a; return Out(c * 0.25 * g * (RAIN ? 0.25 : 1.0), g); }
                if (kind == 5.0)
                {
                    float2 q = i.uv.xy - 0.5; float a = atan2(q.y, q.x), spike = 0.35 + 0.65 * pow(abs(sin(a * 2.5 + own * 20.0)), 3.0);
                    float g = saturate(1.0 - r / spike); return Out((c * g * 9.0 + 14.0 * pow(g, 4.0)) * i.color.a, 0.0);
                }
                float2 p = i.uv.xy * 0.34 + own * float2(7.0, 3.0);
                float puff = tex2D(_ShNoise, p + _ShNow.x * 0.012).r * 0.6 + tex2D(_ShNoise, p * 2.7).g * 0.4;
                float a = smoothstep(0.02, 0.6, (1.0 - r) * (0.45 + 1.1 * puff)) * i.color.a * soft;
                float3 lit = RAIN ? float3(0.045, 0.04, 0.045) : lerp(float3(0.42, 0.36, 0.34), float3(1.3, 0.78, 0.42), saturate(0.5 + (i.uv.x - i.uv.y * 0.2 - 0.4) * 0.8)), smoke = Paint(i.color.rgb) * lit * (0.55 + 0.9 * puff);
                if (kind == 1.0)
                {
                    float heat = 1.35 - floor(i.uv.z) * 0.05 - (1.0 - puff) * 1.15 - r * 0.35;
                    float3 fire = lerp(lerp(float3(0.12, 0.008, 0.0), float3(1.0, 0.13, 0.012), saturate(heat * 3.0)), float3(1.0, 0.62, 0.22), saturate(heat * 2.0 - 0.6)) * saturate(heat * 2.6) * 15.0;
                    return Out(Hazy(smoke, i.world) * a + fire * a, a);
                }
                return Out(Hazy(smoke, i.world) * a, a);
            }
            ENDCG
        }
    }
}
