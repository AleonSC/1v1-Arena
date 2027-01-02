// The same as SkateSolid.shader, upside down under the ice, and only where SkateDeep has marked the ice. It goes on as a second
// material, so what it draws always matches what's above.
Shader "Arena/SkateMirror"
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
        Tags { "RenderType" = "SkateMirror" "Queue" = "Geometry-19" }
        Pass
        {
            Cull Off
            Stencil { Ref 1 Comp Equal }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define SKATE_MIRROR
            #include "SkateSolid.cginc"
            ENDCG
        }
    }
}
