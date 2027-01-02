// The arcade round the machine, out of focus. A box round whoever looks.
Shader "Push/Air"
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
            #include "Push.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz * 40 + _WorldSpaceCameraPos, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 r = normalize(i.way);
                half3 c = 0;
                // A few looks next to each other, or the blur would show its squares
                for (int k = 0; k < 5; k++) c += Arcade(normalize(r + 0.014 * float3(sin(k * 2.4), cos(k * 1.7), cos(k * 2.4)) * k), 2.6);
                return Out(Calm(c * 0.2 * 0.55), 1);
            }
            ENDCG
        }
    }
}
