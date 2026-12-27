// The finished picture on the arcade cabinet, for its glass: what DenVector.shader has drawn, with a little glow round whatever is bright.
Shader "Arena/DenVectorGlass"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("What DenVector has drawn", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Den.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            half4 frag (v2f_img i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb, halo = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 way = float2(cos(k * 0.785398), sin(k * 0.785398)) * _MainTex_TexelSize.xy;
                    halo += max(0, tex2D(_MainTex, i.uv + way * 3).rgb - 0.35) + max(0, tex2D(_MainTex, i.uv + way * 7).rgb - 0.35) * 0.6;
                }
                return Out(Pick(saturate(c + halo * 0.06)), 1);
            }
            ENDCG
        }
    }
}
