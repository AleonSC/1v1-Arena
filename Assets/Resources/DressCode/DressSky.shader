// The void round the stage; and, where the floor will be, what is mirrored of it there.
Shader "Arena/Dress Sky"
{
    Properties { _Flip ("-1: in the floor", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            float _Flip;
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); return o; }
            float4 frag(v2f i) : SV_Target { return float4(Sky(normalize(i.world - _WorldSpaceCameraPos) * float3(1.0, _Flip, 1.0)), 1.0); }
            ENDCG
        }
    }
}
