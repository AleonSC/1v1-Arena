// The inlays lie a hair above the boards. This finds out which piece is on top, so that MaskedFloor draws only that one: it is
// see-through, and two on top of each other would hide what the floor mirrors.
Shader "Arena/MaskedDepth"
{
    SubShader
    {
        Tags { "RenderType" = "MaskedDepth" "Queue" = "Geometry-18" }
        Pass
        {
            ColorMask 0
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Masked.cginc"

            float4 vert (float4 vertex : POSITION) : SV_POSITION
            {
                float3 world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                return mul(UNITY_MATRIX_VP, float4(world, 1));
            }

            half4 frag () : SV_Target { return 0; }
            ENDCG
        }
    }
}
