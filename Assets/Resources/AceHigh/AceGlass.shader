// The canopies.
Shader "Arena/Ace Glass"
{
    Properties
    {
        _Flash ("Flash", Color) = (1, 1, 1, 0)
        _Wear ("Soot, sun, fire", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "AcePlane.cginc"

            half4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), way = normalize(i.world - _WorldSpaceCameraPos);
                if (dot(n, way) > 0) n = -n;
                float3 back = reflect(way, n);
                half fresnel = 0.06 + 0.9 * pow(1 - saturate(dot(-way, n)), 4);
                half3 c = Shown(back) * fresnel + SUNLIGHT * pow(saturate(dot(back, _AceSun.xyz)), 300) * 4 * _Wear.y;
                half a = saturate(0.14 + fresnel * 0.8 + _Wear.x * 0.4);
                c += Pick(i.color.rgb) * 0.05;
                c = lerp(c, Pick(_Flash.rgb) * a, _Flash.a);
                return Out(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
