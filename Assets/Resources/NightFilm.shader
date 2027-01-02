// Turns what a camera sees into a horror film from around 1930, seen through a projector, and prints the game's words on it.
// Scripts/Scenarios/UntilSunrise/NightFilm.cs runs it on the players' cameras in Until Sunrise.
Shader "Hidden/Night Film"
{
    Properties { _MainTex ("Light", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;

    // Smoothed edges can turn the camera's picture upside down on Direct3D, but not the words or the smaller pictures.
    float2 Upright(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
        #endif
        return uv;
    }
    #define FILM_LIGHT_AT(at) Upright(at)
    #include "NightFilm.cginc"
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        // The first smaller picture, in grey, along with the words.
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target { return FilmFirst(_MainTex, Upright(i.uv), abs(_MainTex_TexelSize.xy)); }
            ENDCG
        }

        // Half as big again.
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float4 frag(v2f_img i) : SV_Target { return FilmLess(_MainTex, i.uv, _MainTex_TexelSize.xy); }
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
                float3 c = FilmPicture(_MainTex, Upright(i.uv));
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
