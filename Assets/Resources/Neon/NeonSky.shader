// Everything outside the glass, on the inside of a big ball: see Outside() in Neon.cginc.
Shader "Arena/Neon Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 v : POSITION)
            {
                v2f o;
                o.way = v.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.xyz * 100, 1));
                return o;
            }
            half4 frag(v2f i) : SV_Target { return Out(Outside(_WorldSpaceCameraPos, normalize(i.way)), 1); }
            ENDCG
        }
    }
    Fallback Off
}
