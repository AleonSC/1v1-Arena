// Fire, sparks and tracers: light that is added. StandingPuffs.cs turns the cards to the camera.
// Colour is a quarter of the light (fires go above 1), alpha how thick. uv: over the card, then how far away, and what it is:
// 0 smoke, 1 a glow, 2 a bullet hole, 3 a burn, 4 plain, 5 the shade under things.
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
                return float4(Film(c * (1.0 - fog), 1.0).rgb * (a * i.color.a * smoothstep(0.25, 1.1, far)), 0.0);
            }
            ENDCG
        }
    }
}
