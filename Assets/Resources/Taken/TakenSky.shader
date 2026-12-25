// The night over the farm: stars, the moon, thin clouds. Towards the end the east goes red.
Shader "Taken/Sky"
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
            #include "Taken.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 260.0, 1.0));
                return o;
            }

            // One size of stars, in a grid laid over the six sides of a cube.
            float3 Stars(float3 way, float grid, float some)
            {
                float3 a = abs(way);
                float side = a.x > a.y && a.x > a.z ? 0.0 : a.y > a.z ? 1.0 : 2.0;
                float2 q = side < 0.5 ? way.zy / a.x : side < 1.5 ? way.xz / a.y : way.xy / a.z;
                float sign_ = side < 0.5 ? way.x : side < 1.5 ? way.y : way.z;
                q *= grid;
                float2 cell = floor(q);
                float3 id = float3(cell, side * 2.0 + step(0.0, sign_) + grid);
                float there = step(1.0 - some, Hash(id)), x = Hash(id + 11.3), y = Hash(id + 27.1), much = Hash(id + 43.7);
                float r = length(q - cell - 0.2 - 0.6 * float2(x, y)), size = 0.024 + 0.046 * much * much;
                float w = max(fwidth(q.x) + fwidth(q.y), 1e-4) * 0.7;
                w = w > 0.4 ? 0.06 : w; // where two sides meet
                float dot_ = saturate((size - r) / w + 0.5) * min(1.0, size / w);
                float blink = 0.75 + 0.25 * sin(_TakenMoon.w * (2.0 + 4.0 * x) + y * 40.0);
                return lerp(float3(0.70, 0.82, 1.15), float3(1.15, 0.95, 0.75), y * y) * (there * dot_ * (0.25 + 2.2 * much * much * much) * blink);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way), c = TakenHeaven(way);
                float up = way.y, dawn = _TakenSky.x, dark = saturate(1.0 - dawn * 1.7) * smoothstep(0.02, 0.30, up);
                // The Milky Way, from one side to the other.
                float3 axis = normalize(float3(0.52, 0.42, -0.74));
                float off = dot(way, axis), dust = Fbm(way * 5.0 + 3.0), band = exp(-off * off * 16.0) * (0.35 + 1.1 * dust) * lerp(0.62, 1.0, smoothstep(0.66, 0.30, Fbm(way * 8.5) * exp(-off * off * 60.0)));
                c += float3(0.030, 0.036, 0.056) * (band * dark);
                float3 stars = Stars(way, 26.0, 0.42) + Stars(way, 61.0, 0.30 + 0.35 * saturate(band)) * 0.5;

                // Clouds, thin and slow, lit by the moon.
                float2 flat_ = way.xz / (max(up, 0.0) + 0.18);
                float t = _TakenMoon.w * 0.006, thick = Fbm(float3(flat_ * float2(0.75, 1.35) + t, t * 0.7)), fine = Fbm(float3(flat_ * float2(2.6, 4.4) + t * 2.0, 4.0));
                float cloud = smoothstep(0.47, 0.76, thick * 0.74 + fine * 0.28) * smoothstep(0.0, 0.16, up);
                float moon = saturate(dot(way, MOON_AT));
                float3 lit = float3(0.050, 0.068, 0.100) + float3(0.30, 0.38, 0.52) * (pow(moon, 9.0) * 0.45 * (1.0 - dawn)) + float3(1.1, 0.42, 0.22) * (dawn * pow(saturate(dot(normalize(float3(way.x, 0.0, way.z) + 1e-4), float3(0.97, 0.0, 0.24)) * 0.5 + 0.5), 2.0) * 0.8);
                c += stars * (dark * (1.0 - cloud) * (1.0 - smoothstep(0.985, 0.998, moon)));

                // The moon, a few days off full, with its seas.
                float3 side = normalize(cross(float3(0, 1, 0), MOON_AT)), top = cross(MOON_AT, side);
                float2 q = float2(dot(way, side), dot(way, top)) / 0.026;
                float r = length(q), w = max(fwidth(r), 1e-3), disc = saturate((1.0 - r) / w) * step(0.0, dot(way, MOON_AT));
                float bulge = sqrt(saturate(1.0 - r * r)), sea = smoothstep(0.42, 0.62, Fbm(float3(q * 1.7, 2.0)));
                float shone = smoothstep(-0.10, 0.45, dot(float3(q, bulge), normalize(float3(-0.55, 0.15, 0.62))));
                c = lerp(c, float3(1.75, 1.72, 1.55) * (shone * lerp(1.0, 0.52, sea)) + c * 0.5, disc * (1.0 - 0.75 * dawn));
                c = lerp(c, lit, cloud * 0.62);
                // The sun itself, once it's over.
                float sun = saturate(dot(way, normalize(float3(0.97, lerp(-0.10, 0.055, saturate(dawn * 2.0 - 1.0)), 0.24))));
                c += float3(5.0, 2.3, 0.8) * (smoothstep(0.99935, 0.99965, sun) + 0.10 * pow(sun, 220.0)) * saturate(dawn * 2.0 - 1.0);

                if (_TakenEyes.y > 0.001) c = lerp(c, Thermal(0.03 + 0.10 * cloud), _TakenEyes.y);
                return TakenOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
