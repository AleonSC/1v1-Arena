// The light round the outside of a fighter: a thin line, and a shine that fades outwards. It stays off the fighter itself (see the
// stencil in SunderBody.shader), and its line hides what is behind it, so that a fighter stands out from all that burns round it.
Shader "Arena/Sunder Line"
{
    Properties
    {
        _Line ("The line", Color) = (1, 1, 1, 1)
        _Halo ("The shine, and how strong", Color) = (1, 1, 1, 1)
        _Who ("As in SunderBody", Float) = 1
    }

    CGINCLUDE
    #include "Sunder.cginc"
    half4 _Line, _Halo;
    struct appdata { float4 vertex : POSITION; float4 tangent : TANGENT; };
    float4 Round(appdata v, float wide) { return Grown(mul(unity_ObjectToWorld, v.vertex).xyz, mul((float3x3)unity_ObjectToWorld, v.tangent.xyz), wide, 0.3); }
    half4 Shine(half how) { return half4(Out(Lin(_Halo.rgb), 0).rgb * (_Halo.a * how), 0); }
    ENDCG

    SubShader
    {
        Tags { "Queue" = "Geometry+20" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Stencil { Ref [_Who] Comp NotEqual }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Front

        Pass
        {
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(appdata v) : SV_POSITION { return Round(v, 2.7); }
            half4 frag() : SV_Target { return Out(Lin(_Line.rgb), 1) * _Line.a; }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(appdata v) : SV_POSITION { return Round(v, 4.5); }
            half4 frag() : SV_Target { return Shine(0.38); }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(appdata v) : SV_POSITION { return Round(v, 8); }
            half4 frag() : SV_Target { return Shine(0.16); }
            ENDCG
        }
    }
    Fallback Off
}
