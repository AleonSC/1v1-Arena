// For a moment, as something big goes off: the picture as one drawn frame, ink and paper and nothing in between. PostFx runs it over
// the picture before its own work, the first pass and then the second.
Shader "Hidden/Arena/Sunder Frame"
{
    Properties { _MainTex ("", 2D) = "" {} }

    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag(v2f_img i) : SV_Target { return tex2D(_MainTex, i.uv); }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag(v2f_img i) : SV_Target
            {
                half grey = dot(tex2D(_MainTex, i.uv).rgb, half3(0.299, 0.587, 0.114));
                return half4(lerp(half3(0.05, 0.01, 0.05), half3(0.86, 0.84, 0.82), smoothstep(0.30, 0.36, grey)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
