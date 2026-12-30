// Low cloud over the ruins, with a late sun behind it.
Shader "Arena/Standing Sky"
{
    Properties { _Grime ("Clouds", 2D) = "white" {} }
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
            #include "Standing.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.way = w - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                return o;
            }
            float4 frag(v2f i) : SV_Target { return Film(SkyLight(normalize(i.way)), 1.0); }
            ENDCG
        }
    }
}
