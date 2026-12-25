// The canal, its banks and the town. No Unity lights: the light comes from pictures baked in Blender (see Skate.cginc).
Shader "Arena/SkateSolid"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Light ("The light on it", 2D) = "white" {}
        _Look ("Smoothness, metal, kind", Vector) = (0.5, 0, 0, 0)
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
            #include "SkateSolid.cginc"
            ENDCG
        }
    }
    Fallback "Diffuse"
}
