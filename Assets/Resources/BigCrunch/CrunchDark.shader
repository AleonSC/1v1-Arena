// The black hole itself: black, and nothing behind it is seen.
Shader "Arena/Crunch/Dark"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Crunch.cginc"
            float4 vert(float4 vertex : POSITION) : SV_POSITION { return UnityObjectToClipPos(vertex); }
            float4 frag() : SV_Target { return float4(0.0, 0.0, 0.0, 1.0); }
            ENDCG
        }
    }
}
