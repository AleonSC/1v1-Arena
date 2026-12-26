// The sky over Pop 'Em: one wash of grey, darker at the top.
Shader "Arena/FairSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fair.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.vertex.xyz * 200, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                float up = saturate(d.y * 1.25 + 0.08), t = 0.82 - 0.36 * pow(up, 1.15) + 0.14 * Wash(d.xy * 3 + d.z) + 0.05 * Wash(d.xy * 11);
                return half4(t, 0, 0, 1.0 / 255);
            }
            ENDCG
        }
    }
}
