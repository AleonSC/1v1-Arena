// Everything in the wizards' hall that doesn't move by itself. See WizardLit.cginc for where the light comes from.
// Paint comes from the vertex colours, detail from Skins.cs.
Shader "Arena/Wizard Lit"
{
    Properties
    {
        [NoScaleOffset] _MapA ("Colour and roughness", 2D) = "gray" {}
        [NoScaleOffset] _MapB ("Bumps, dirt and holes", 2D) = "gray" {}
        [NoScaleOffset] _LightMap ("Moon, candles, openness", 2D) = "black" {}
        _Skin ("Tiling, bumps, metal, thinness", Vector) = (1, 1, 0, 0)
        _Look ("Kind (1: lamp), roughness, patchiness, light map", Vector) = (0, 0, 0, 0)
        _Tint ("Tint, how much", Vector) = (0, 0, 0, 0)
        _Cull ("Cull", Float) = 2
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #ifndef UNITY_COLORSPACE_GAMMA
            #define ARENA_LINEAR_TARGET
            #endif
            #include "ArenaArt.cginc"
            #include "WizardLit.cginc"

            float _WizTime;

            WizPoint vert(WizVertex v) { return WizPlace(v); }

            float4 frag(WizPoint i, fixed facing : VFACE) : SV_Target
            {
                float3 light = WizSurface(i.world, _WorldSpaceCameraPos, i.normal, i.along, i.uv.xy, i.uv.zw, i.color, facing > 0.0 ? 1.0 : -1.0);
                light += WizInlay(i.world, _WizTime);
                return float4(ArtOut(WizAir(light, i.world, _WorldSpaceCameraPos, i.pos.xy)), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
