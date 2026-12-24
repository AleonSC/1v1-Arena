// Paints one surface into a texture, in three steps (see ArenaPaint.cginc). Run by Skins.cs, never drawn in the world.
Shader "Hidden/Arena/Art Paint"
{
    Properties { _MainTex ("Heights", 2D) = "black" {} }

    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "ArenaArt.cginc"
    #include "ArenaPaint.cginc"

    sampler2D _MainTex;
    float _Kind, _Texel, _Relief;

    // Colour and roughness.
    float4 fragTone(v2f_img i) : SV_Target
    {
        ArtPaint p = PaintSkin(_Kind, i.uv);
        return float4(p.tone, p.rough);
    }

    // Heights, kept in a finer format for the next step.
    float4 fragHeight(v2f_img i) : SV_Target
    {
        ArtPaint p = PaintSkin(_Kind, i.uv);
        return float4(p.high, p.mask, 0.0, 1.0);
    }

    float4 fragBump(v2f_img i) : SV_Target { return ArtBump(_MainTex, i.uv, _Texel, _Relief); }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragTone
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragHeight
            ENDCG }
        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBump
            ENDCG }
    }
    Fallback Off
}
