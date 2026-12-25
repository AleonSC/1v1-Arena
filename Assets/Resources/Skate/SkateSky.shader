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

            half4 frag (v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                // Below the horizon there's only snow, in case there's a gap in it somewhere.
                return Out(Calm(lerp(Sky(way, 0), half3(0.05, 0.045, 0.085), smoothstep(-0.03, -0.12, way.y))), 1);
            }
            ENDCG
        }
    }
}
