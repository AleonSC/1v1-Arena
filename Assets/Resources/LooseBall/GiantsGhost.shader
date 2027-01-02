// One of the men of Loose Ball who stands between us and the ball: first only how far away he is, so that he doesn't show his insides, and
// then a thin picture of him, clearer at the edges. See GiantsMan.cginc.
Shader "Arena/Giants Ghost"
{
    Properties { _Digits ("Digits", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "Always" }
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "GiantsMan.cginc"
            float4 frag(v2f i) : SV_Target { return 0.0; }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            ZWrite Off
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "GiantsMan.cginc"
            float4 frag(v2f i) : SV_Target
            {
                float edge = 1.0 - saturate(abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world))));
                return Film(Fog(Dressed(i, 0.8), i.world), lerp(lerp(0.10, 0.62, edge * edge * edge), 1.0, _Look.z));
            }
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
