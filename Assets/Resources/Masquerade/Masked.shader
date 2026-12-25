// Everything solid in the ballroom, and everybody in it. No Unity lights: the light comes from pictures baked in Blender (see Masked.cginc).
Shader "Arena/Masked"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (1 a picture, 2 costume), shines (1 flame, 2 sky)", Vector) = (0.5, 0, 0, 0)
        _Still ("Never moves", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "MaskedSolid.cginc"
            ENDCG
        }
    }
    Fallback "Diffuse"
}
