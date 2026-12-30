// The sky over Spray Rush, on the inside of a ball around the town: the colours of the site, stars, the moon, and searchlights if it has any.
Shader "Arena/Spray Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Spray.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.way = world - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                return o;
            }

            // At most one star to a cell; they twinkle.
            float Stars(float3 d, float many, float size, float share)
            {
                float3 q = d * many, cell = floor(q), at = lerp(0.3, 0.7, Hash3(cell + 7.0));
                float seed = Hash1(cell);
                float star = saturate(1.0 - length(q - cell - at) / size) * step(1.0 - share, seed);
                return star * star * (0.35 + 1.3 * Hash1(cell + 3.0)) * (0.75 + 0.25 * sin(_Time.y * (1.0 + 2.0 * seed) + seed * 400.0));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way), moon = normalize(_SprayMoon.xyz);
                float3 c = SkyColor(d.y);
                float to = acos(clamp(dot(d, moon), -1.0, 1.0));
                float stars = Stars(d, 60.0, 0.14, 0.05) * 3.0 + Stars(d, 110.0, 0.20, 0.06) * 1.4;
                c += stars * smoothstep(0.04, 0.25, d.y) * float3(0.85, 0.85, 1.1);
                c += (_SpraySky[2].rgb + float3(0.03, 0.042, 0.024)) * (exp(-to * 9.0) * 0.8 + exp(-to * 2.4) * 0.22);

                if (_SpraySite.y > 0.5)
                    [unroll] for (int k = 0; k < 3; k++)
                    {
                        float a = 1.1 + k * 2.1, lean = 0.35 * sin(_Time.y * 0.17 + k * 2.0);
                        float3 foot = float3(cos(a), 0.0, sin(a)), side = float3(-foot.z, 0.0, foot.x), way = normalize(float3(0, 1, 0) + side * lean);
                        float3 past = cross(foot, way); // the beam lies in the plane through us with this for a normal
                        float up = dot(d, way), wide = 0.006 + 0.045 * saturate(up);
                        float beam = exp(-pow(dot(d, normalize(past)) / wide, 2.0)) * step(0.0, dot(d, foot)) * smoothstep(-0.02, 0.05, up) * (1.0 - smoothstep(0.3, 0.75, up));
                        c += _SprayEdge.rgb * beam * 0.10;
                    }

                float3 across = normalize(cross(float3(0, 1, 0), moon));
                float2 face = float2(dot(d, across), dot(d, cross(moon, across))) / 0.0612;
                float seas = smoothstep(0.50, 0.66, tex2Dlod(_SprayNoise, float4(face * 0.10 + 0.23, 0.0, 0.0)).r);
                float edge = fwidth(to);
                c = lerp(c, float3(0.95, 0.88, 1.15) * (0.92 - 0.26 * seas), 1.0 - smoothstep(0.0612 - edge, 0.0612 + edge, to));
                return SprayOut(c);
            }
            ENDCG
        }
    }
    Fallback Off
}
