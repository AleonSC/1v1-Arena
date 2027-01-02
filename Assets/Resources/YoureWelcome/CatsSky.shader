// A late afternoon: the sun low over the neighbours' roofs, and clouds that take its colour.
Shader "Cats/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cats.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 180.0, 1.0));
                return o;
            }

            float Thick(float2 q) { float t = _CatsSun.w * 0.008; return Fbm(float3(q * float2(0.62, 1.05) + t, t * 0.6)) * 0.70 + Fbm(float3(q * float2(2.3, 3.6) + t * 1.7, 4.0)) * 0.32; }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way), c = CatsHeaven(way), l = _CatsSun.xyz;
                float up = way.y, late = _CatsSunLook.w, sun = saturate(dot(way, l));
                c += float3(9.0, 6.6, 3.6) * smoothstep(0.99930, 0.99965, sun);
                if (up > 0.0)
                {
                    float2 q = way.xz / (up + 0.16);
                    float here = Thick(q), next = Thick(q + l.xz * 0.22), cloud = smoothstep(0.50, 0.70, here) * smoothstep(0.0, 0.14, up);
                    float lit = saturate(0.55 + (here - next) * 3.2 + pow(sun, 6.0) * 0.5);
                    float3 dark = lerp(float3(0.50, 0.50, 0.60), float3(0.46, 0.36, 0.45), late), light = lerp(float3(1.55, 1.36, 1.12), float3(1.75, 1.05, 0.66), late);
                    c = lerp(c, lerp(dark, light, lit) + float3(1.6, 0.9, 0.4) * pow(sun, 24.0) * (1.0 - cloud * 0.6), cloud * 0.80);
                }
                return CatsOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
