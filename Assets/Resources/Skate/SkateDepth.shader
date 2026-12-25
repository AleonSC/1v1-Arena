// Puts the ice where it is, so that nothing drawn later shows through it, but leaves alone what it mirrors.
Shader "Arena/SkateDepth"
{
    SubShader
    {
        Tags { "RenderType" = "SkateDepth" "Queue" = "Geometry-17" }
        Pass
        {
            ZTest Always
            ColorMask 0
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

            float4 vert (float4 vertex : POSITION) : SV_POSITION { return mul(UNITY_MATRIX_VP, mul(unity_ObjectToWorld, float4(vertex.xyz, 1))); }

            half4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
