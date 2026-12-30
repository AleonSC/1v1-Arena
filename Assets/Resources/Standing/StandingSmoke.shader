// Smoke and dust, and what bullets leave behind. StandingPuffs.cs turns the cards to the camera.
// Colour is a quarter of the light (fires go above 1), alpha how thick. uv: over the card, then how far away, and what it is:
// 0 smoke, 1 a glow, 2 a bullet hole, 3 a burn, 4 plain, 5 the shade under things.
Shader "Arena/Standing Smoke"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Cull Off ZWrite Off Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha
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
                float a = saturate(1.0 - r);
                if (kind == 2.0) { float hole = 1.0 - smoothstep(0.24, 0.36, r); return Film(Foggy(lerp(float3(0.19, 0.15, 0.12), float3(0.004, 0.003, 0.002), hole), far), i.color.a * lerp(0.75 * a, 1.0, hole)); }
                if (kind == 3.0) return Film(Foggy(float3(0.004, 0.003, 0.002), far), i.color.a * smoothstep(0.0, 0.6, a) * 0.92);
                if (kind == 4.0) return Film(Foggy(c, far), i.color.a);
                if (kind == 5.0) { float2 e = saturate(min(i.uv.xy, 1.0 - i.uv.xy) * 4.0); e = smoothstep(0.0, 1.0, e); return Film(0.0, e.x * e.y * i.color.a); }
                float puff = tex2D(_Grime, i.uv.xy * 0.33 + i.color.a * 0.05).r; // no two bits of it are alike
                a = smoothstep(0.0, 0.75, a * (0.55 + 0.9 * puff));
                return Film(lerp(c * (0.55 + 0.75 * puff), Fog, fog), a * i.color.a * smoothstep(0.25, 1.1, far));
            }
            ENDCG
        }
    }
}
