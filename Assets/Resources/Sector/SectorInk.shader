// The line round the gun, the drones and the rival: the thing itself a little larger, from behind.
Shader "Arena/Sector Ink"
{
    Properties { _Line ("Colour, and how thick for each metre away", Vector) = (0.027, 0.024, 0.059, 0.003) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Front

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            float4 _Line;
            struct appdata { float4 vertex : POSITION; float4 out0 : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz, n = mul((float3x3)unity_ObjectToWorld, v.out0.xyz);
                n /= max(length(n), 0.0001);
                w += n * _Line.w * clamp(length(w - _WorldSpaceCameraPos), 0.35, 40.0);
                o.world = w;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                return o;
            }
            float4 frag(v2f i) : SV_Target { return Shown(Haze(_Line.rgb, i.world), 1.0); }
            ENDCG
        }
    }
}
