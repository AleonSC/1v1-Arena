// The same as Masked.shader, upside down under the floor, and only where MaskedDeep has marked the floor. It goes on as a second
// material, so what it draws always matches what's above.
Shader "Arena/MaskedMirror"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("As in Masked.shader", Vector) = (0.5, 0, 0, 0)
        _Still ("Never moves", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "MaskedMirror" "Queue" = "Geometry-19" }
        Pass
        {
            Cull Off
            Stencil { Ref 1 Comp Equal }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #define MASKED_MIRROR
            #include "MaskedSolid.cginc"
            ENDCG
        }
    }
}
