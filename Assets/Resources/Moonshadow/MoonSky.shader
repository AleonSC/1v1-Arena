// The night sky, on the inside of a ball round the camera: stars, a nearly full moon, and thin cloud drawn across it.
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

            float Stars(float2 p, float many, float t)
            {
                float2 cell = floor(p), f = p - cell;
                float h = MoonHash(cell);
                if (h > many) return 0.0;
                float2 at = float2(MoonHash(cell + 17.3), MoonHash(cell + 41.7)) * 0.7 + 0.15;
                float bright = MoonHash(cell + 91.1);
                return smoothstep(0.13, 0.0, length(f - at)) * (0.2 + bright * bright) * (0.8 + 0.2 * sin(t * (1.0 + 3.0 * bright) + h * 90.0));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way), m = _MoonWay.xyz;
                float3 c = MoonSky(d);
                float t = _MoonWay.w;
                float2 dome = d.xz / max(abs(d.y) + 0.35, 0.05);
                float up = smoothstep(0.02, 0.35, d.y);
                float band = exp(-pow((dome.x * 0.6 + dome.y * 0.8 + 0.25) * 2.2, 2.0));
                c += float3(0.75, 0.85, 1.0) * (Stars(dome * 46.0, 0.10, t) * 0.8 + Stars(dome * 95.0 + 7.0, 0.09 + 0.16 * band, t) * 0.32) * up;
                c += float3(0.018, 0.024, 0.042) * band * MoonFbm(dome * 5.0) * up;

                // The moon: two and a half degrees across, with its seas
                float3 right = normalize(cross(float3(0.0, 1.0, 0.0), m)), over = cross(m, right);
                float2 q = float2(dot(d, right), dot(d, over)) / 0.042;
                float r = length(q), disc = dot(d, m) > 0.0 ? smoothstep(1.03, 0.97, r) : 0.0;
                float seas = smoothstep(0.35, 0.7, MoonFbm(q * 1.35 + 3.1)) * 0.42 + 0.12 * MoonNoise(q * 6.0);
                float3 face = float3(1.0, 0.97, 0.88) * (3.1 * (1.0 - seas) * (1.0 - 0.25 * r * r));
                float2 drift = dome * 1.5 + float2(t * 0.006, t * 0.0025);
                float cloud = smoothstep(0.46, 0.82, MoonFbm(drift + 0.35 * MoonFbm(drift * 2.0 + 5.0))) * smoothstep(-0.02, 0.2, d.y);
                c = lerp(c, face, disc);
                float near = saturate(dot(d, m));
                float3 lit = float3(0.030, 0.043, 0.068) + float3(0.42, 0.50, 0.62) * (pow(near, 24.0) * 0.32 + pow(near, 260.0) * 0.9);
                c = lerp(c, lit, cloud * (0.72 - 0.35 * disc));
                return float4(MoonOut(c), 1.0);
            }
            ENDCG
        }
    }
}
