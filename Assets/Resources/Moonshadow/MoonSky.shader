// The night sky, on the inside of a ball round the camera: stars, and a large, nearly full moon.
Shader "Moonshadow/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Moon.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                o.way = world - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                return o;
            }

            /// A star is as large as a dot of the picture, or it would come and go as one looks about.
            float Stars(float2 p, float many, float t)
            {
                float2 cell = floor(p), f = p - cell;
                float h = MoonHash(cell);
                if (h > many) return 0.0;
                float2 at = float2(MoonHash(cell + 17.3), MoonHash(cell + 41.7)) * 0.7 + 0.15;
                float bright = MoonHash(cell + 91.1);
                float2 off = abs(f - at);
                return step(max(off.x, off.y), 0.11) * (0.25 + 0.75 * bright * bright) * (sin(t * (0.7 + 2.0 * bright) + h * 900.0) > -0.8 ? 1.0 : 0.4);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way), m = _MoonWay.xyz;
                float3 c = MoonSky(d);
                float2 dome = d.xz / max(abs(d.y) + 0.35, 0.05);
                c += float3(0.55, 0.65, 0.95) * Stars(dome * 24.0, 0.13, _MoonWay.w) * smoothstep(0.02, 0.3, d.y);

                // The moon: four and a half degrees to its edge, painted in forty dots, with its seas and craters
                float3 right = normalize(cross(float3(0.0, 1.0, 0.0), m)), over = cross(m, right);
                float2 q = float2(dot(d, right), dot(d, over)) / 0.078;
                q = (floor(q * 20.0) + 0.5) / 20.0;
                float r = length(q);
                if (dot(d, m) > 0.0 && r < 1.0)
                {
                    float face = 0.92 - 0.22 * smoothstep(0.45, 0.62, MoonFbm(q * 1.6 + 3.1)) - 0.10 * MoonNoise(q * 5.0 + 9.0);
                    const float3 holes[5] = { float3(-0.35, 0.3, 0.2), float3(0.42, 0.42, 0.13), float3(0.2, -0.45, 0.24), float3(-0.5, -0.35, 0.12), float3(0.62, -0.1, 0.12) };
                    for (int k = 0; k < 5; k++)
                    {
                        float2 o = q - holes[k].xy;
                        float in0 = length(o) / holes[k].z;
                        if (in0 < 1.0) face *= in0 > 0.72 ? (o.x + o.y > 0.0 ? 1.12 : 0.74) : 0.86;
                    }
                    c = float3(1.0, 0.96, 0.80) * face * (r > 0.9 ? 0.8 : 1.0) * 0.95;
                }
                return float4(MoonOut(c), 1.0);
            }
            ENDCG
        }
    }
}
