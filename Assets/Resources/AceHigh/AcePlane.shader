// Painted metal, wood and cloth. Vertex colours are the paint, alpha how glossy it is.
Shader "Arena/Ace Plane"
{
    Properties
    {
        _Tint ("Colour of plain cloth", Color) = (1, 1, 1, 1)
        _Flash ("Flash", Color) = (1, 1, 1, 0)
        _Wear ("Soot, sun, fire", Vector) = (0, 1, 0, 0)
        _Fire ("Colour of the fire", Color) = (1, 0.5, 0.2, 1)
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
            #include "AcePlane.cginc"

            half4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), to = i.world - _WorldSpaceCameraPos;
                float3 way = normalize(to), back = reflect(way, n);
                half gloss = i.color.a, cloth = step(gloss, 0.1);
                half3 paint = Pick(i.color.rgb) * lerp(half3(1, 1, 1), Pick(_Tint.rgb), cloth);
                gloss = lerp(gloss, 0.3, cloth);

                // Soot, in streaks from nose to tail
                half dirt = _Wear.x * smoothstep(0.75 - _Wear.x * 0.62, 0.95, Heaps(i.own.xz * float2(1.3, 1.6) + i.own.yy * 0.35) + 0.18);
                paint = lerp(paint, half3(0.018, 0.016, 0.016), saturate(dirt) * 0.92);
                gloss *= 1 - dirt * 0.8;

                half sun = saturate(dot(n, _AceSun.xyz)) * _Wear.y;
                half3 c = paint * (SUNLIGHT * sun + Around(n));
                half fresnel = 0.035 + 0.85 * pow(1 - saturate(dot(-way, n)), 5);
                c += Shown(back) * fresnel * gloss;
                float close = saturate(dot(back, _AceSun.xyz));
                c += SUNLIGHT * (pow(close, 24) * 0.10 + pow(close, 260) * 2.4) * gloss * _Wear.y * step(0.0, dot(n, _AceSun.xyz));
                c += SUNLIGHT * cloth * paint * saturate(-dot(n, _AceSun.xyz)) * 0.45 * _Wear.y;   // the sun through it
                c += paint * _Fire.rgb * _Wear.z * (0.6 + 0.4 * n.y);
                c = lerp(c, Pick(_Flash.rgb) * 1.6, _Flash.a);
                return Out(Haze(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
