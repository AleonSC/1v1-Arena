// One of the men of Loose Ball, all there. See GiantsMan.cginc.
Shader "Arena/Giants Man"
{
    Properties { _Digits ("Digits", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "GiantsMan.cginc"
            float4 frag(v2f i) : SV_Target { return Film(Fog(Dressed(i, SHADOW_ATTENUATION(i)), i.world), 1.0); }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex shade
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "GiantsMan.cginc"
            struct cast { V2F_SHADOW_CASTER; };
            cast shade(appdata v) { cast o; float3 p, n; Move(v, p, n); v.vertex = float4(p, 1.0); v.normal = n; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(cast i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
