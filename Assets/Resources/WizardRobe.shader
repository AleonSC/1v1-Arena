// The two wizards: WizardLit, for somebody who can fade away. A blink burns them up from the edges of a noise and puts
// them back; and whatever of them is right in front of a camera isn't drawn.
Shader "Arena/Wizard Robe"
{
    Properties
    {
        [NoScaleOffset] _MapA ("Colour and roughness", 2D) = "gray" {}
        [NoScaleOffset] _MapB ("Bumps, dirt and holes", 2D) = "gray" {}
        [NoScaleOffset] _LightMap ("Unused", 2D) = "black" {}
        _Skin ("Tiling, bumps, metal, thinness", Vector) = (1, 1, 0, 0)
        _Look ("Kind (1: lamp), roughness, patchiness, light map", Vector) = (0, 0, 0, 0)
        _Tint ("Tint, how much", Vector) = (0, 0, 0, 0)
        _Gone ("How much of them isn't there", Float) = 0
        _Magic ("What the metal and the seams glow in, how much", Vector) = (0, 0, 0, 0)
        _Trim ("The colour of their seams", Vector) = (0, 0, 0, 0)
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

            float _Gone, _WizTime;
            float4 _Magic, _Trim;

            WizPoint vert(WizVertex v) { return WizPlace(v); }

            float4 frag(WizPoint i, fixed facing : VFACE) : SV_Target
            {
                float speck = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(0.06711056, 0.00583715))));
                float near = distance(i.world, _WorldSpaceCameraPos);
                float burn = ArtFbm3(float2(i.world.x + i.world.z * 0.7, i.world.y + i.world.z * 0.4) * 7.0) - _Gone * 1.1;
                clip(min((near - 0.55) * 3.0 - speck, _Gone > 0.001 ? burn : 1.0));
                float3 light = WizSurface(i.world, _WorldSpaceCameraPos, i.normal, i.along, i.uv.xy, i.uv.zw, i.color, facing > 0.0 ? 1.0 : -1.0);
                // Magic runs up through the gold on them while they cast.
                float run = 0.5 + 0.5 * sin(i.world.y * 9.0 - _WizTime * 7.0 + i.world.x * 2.0);
                float gold = max(step(0.5, _Skin.z), smoothstep(0.15, 0.08, distance(i.color.rgb, _Trim.rgb))) + 0.10 * pow(1.0 - saturate(abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)))), 3.0);
                light += _Magic.rgb * (_Magic.w * gold * (0.25 + 0.75 * run * run));
                if (_Gone > 0.001) light += float3(0.9, 1.3, 3.2) * exp(-burn * 16.0) * 1.6;
                return float4(ArtOut(WizAir(light, i.world, _WorldSpaceCameraPos, i.pos.xy)), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
