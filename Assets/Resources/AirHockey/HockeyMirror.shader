// The same as Hockey.shader, upside down under the ice, and only where HockeyDeep has marked the ice. It goes on as a second
// material, so what it draws always matches what's above.
Shader "Arena/HockeyMirror"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("As in Hockey.shader", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the building", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "HockeyMirror" "Queue" = "Geometry-19" }
        Pass
        {
            Cull Front
            Stencil { Ref 1 Comp Equal }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define HOCKEY_MIRROR
            #include "HockeySolid.cginc"
            ENDCG
        }
    }
}
