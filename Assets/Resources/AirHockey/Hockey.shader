// Everything solid in the arcade. No Unity lights: its light comes from pictures baked in Blender (see Hockey.cginc).
//   colour.rgb = paint; colour.a = how much of _Tint it takes, or on lamps of the building itself what feeds them:
//   0 = always lit, 0.25 = the red end, 0.5 = the blue end
Shader "Arena/Hockey"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, texture is a picture, shines (1 lamp, 2 screen, 3 scoreboard)", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the building", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "HockeySolid.cginc"
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow (appdata_base v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
