// Fire, sparks and tracers: light that is added. StandingPuffs.cs turns the cards to the camera.
// Colour is a quarter of the light (fires go above 1), alpha how thick. uv: over the card, then how far away, and what it is:
// 1 a glow, 4 plain, 7 the star in front of a barrel, 8 a tracer. The others: see StandingSmoke.
Shader "Arena/Standing Glow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+6" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Standing.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = mul(UNITY_MATRIX_VP, float4(v.vertex.xyz, 1.0)); o.color = v.color; o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.uv.w + 0.5), far = i.uv.z, r = length(i.uv.xy - 0.5) * 2.0, fog = 1.0 - exp(-far * far * 0.00042);
                float3 c = i.color.rgb * 4.0;
                float a = saturate(1.0 - r); a = lerp(a, a * a, 0.5);
                if (kind == 4.0) a = 1.0;
                if (kind == 8.0) { float e = saturate(1.0 - abs(i.uv.y * 2.0 - 1.0)); a = saturate(e * 2.5) * lerp(0.15, 1.0, i.uv.x); } // a tracer: thin at its edges and fading behind
                if (kind == 7.0)
                {
                    float2 q = i.uv.xy * 2.0 - 1.0;
                    float turn = atan2(q.y, q.x), ray = pow(abs(cos(turn * 2.5)), 7.0) * 0.75 + pow(abs(cos(turn * 3.5 + 1.1)), 12.0) * 0.5;
                    a = saturate(1.0 - r / (0.3 + 0.7 * ray));
                    a = a * a * 1.6;
                }
                return float4(Film(c * (1.0 - fog), 1.0).rgb * (a * i.color.a * smoothstep(0.25, 1.1, far)), 0.0);
            }
            ENDCG
        }
    }
}
