// The evening sky, on a dome that goes along with every camera.
Shader "Arena/SkateSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 700, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target { return Out(Calm(Sky(normalize(i.way), 0)), 1); }
            ENDCG
        }
    }
}
