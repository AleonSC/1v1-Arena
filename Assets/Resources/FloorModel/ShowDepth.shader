// How far things are from the guard's flashlight, for its shadows: see ShowShade.cs.
Shader "Arena/Show Depth"
{
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Inlay.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }
            float4 frag(v2f i) : SV_Target { return float4(length(i.world - _TorchAt.xyz) / _TorchUp.w, 0.0, 0.0, 1.0); }
            ENDCG
        }
    }
}
