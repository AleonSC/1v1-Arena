// The ink line round the things in Small Wheels: the same shape again, a little fatter, seen from inside.
Shader "Arena/Wheels Ink"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Wheels.cginc"
            struct appdata { float4 vertex : POSITION; float4 away : TEXCOORD1; };

            float4 vert(appdata v) : SV_POSITION
            {
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                p += UnityObjectToWorldNormal(v.away.xyz) * 0.007 * clamp(-mul(UNITY_MATRIX_V, float4(p, 1.0)).z, 2.5, 30.0);
                return mul(UNITY_MATRIX_VP, float4(p, 1.0));
            }

            float4 frag() : SV_Target { return float4(Shown(float3(0.09, 0.063, 0.12)), 1.0); }
            ENDCG
        }
    }
}
