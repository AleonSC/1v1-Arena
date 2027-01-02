// The sky, round whichever camera looks: golden evening with the sun ahead, or low clouds over neon.
Shader "Arena/Shoulder Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION) { v2f o; o.way = vertex.xyz; o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 40.0, 1.0)); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                float3 c = Sky(d, 0.0) + SunGlow(d);
                if (!RAIN) c += float3(1.0, 0.62, 0.30) * 46.0 * smoothstep(0.99966, 0.99976, dot(d, SunWay));
                if (d.y < 0.0) c = lerp(c, Horizon(d) * 0.8, saturate(-d.y * 9.0));
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
