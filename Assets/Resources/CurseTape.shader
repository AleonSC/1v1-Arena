// Makes a picture of the light in The Curse (see CurseLit.shader): a home video from 1995, at three in the morning, pushed
// until there is more grain than picture. Scripts/Scenarios/TheCurse/CurseTape.cs runs it.
Shader "Hidden/Curse Tape"
{
    Properties { _MainTex ("Light", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"
    #include "CurseTape.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // Makes the picture smaller. For the glow, the first time round, it only keeps what is bright.
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float _Least;

            float4 frag(v2f_img i) : SV_Target { return float4(TapeLess(_MainTex, i.uv, _MainTex_TexelSize.xy, _Least), 1.0); }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target
            {
                float3 c = TapeFilm(_MainTex, i.uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
