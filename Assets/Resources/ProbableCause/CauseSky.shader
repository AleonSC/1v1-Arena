// The night over the road: three flat strips of paper, a moon that is far too big, stars like little diamonds and a few clouds cut out of the same paper.
Shader "Cause/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cause.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 260.0, 1.0));
                return o;
            }

            // Stars, in a grid laid over the six sides of a cube: 1 where there is one.
            float Stars(float3 way, float grid, float some)
            {
                float3 a = abs(way);
                float side = a.x > a.y && a.x > a.z ? 0.0 : a.y > a.z ? 1.0 : 2.0;
                float2 q = side < 0.5 ? way.zy / a.x : side < 1.5 ? way.xz / a.y : way.xy / a.z;
                float ahead = side < 0.5 ? way.x : side < 1.5 ? way.y : way.z;
                q *= grid;
                float2 cell = floor(q);
                float3 id = float3(cell, side * 2.0 + step(0.0, ahead) + grid);
                float there = step(1.0 - some, Hash(id)), x = Hash(id + 11.3), y = Hash(id + 27.1), much = Hash(id + 43.7);
                float2 off = abs(q - cell - 0.2 - 0.6 * float2(x, y));
                float size = 0.030 + 0.060 * much * much * (0.8 + 0.2 * sin(_CauseMoon.w * (1.0 + 2.0 * x) + y * 40.0)), w = max(fwidth(q.x) + fwidth(q.y), 1e-4);
                w = w > 0.4 ? 0.06 : w; // where two sides meet
                return there * saturate((size - off.x - off.y) / w + 0.5);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                float up = way.y, round = atan2(way.x, way.z), t = _CauseMoon.w * 0.004;
                float3 c = lerp(SKY, SKY_TOP, Cut(up + 0.020 * sin(round * 3.0 + 1.0), 0.40, 0.0));
                c = lerp(SKY_LOW, c, Cut(up + 0.012 * sin(round * 5.0), 0.085, 0.0));
                c = lerp(c, CREAM, saturate(Stars(way, 24.0, 0.34) + Stars(way, 53.0, 0.14)) * step(0.05, up));

                float r = acos(clamp(dot(way, MOON_AT), -1.0, 1.0)), moon = saturate((0.098 - r) / max(fwidth(r), 1e-4) + 0.5);
                c = lerp(c, CREAM, moon);

                // Long and thin, and over the moon as well.
                float thick = Noise(float3(round * 3.2 + t, up * 26.0, 4.0)) * 0.72 + Noise(float3(round * 9.0 + t * 2.0, up * 60.0, 9.0)) * 0.28, low = up * (0.62 - up) * 10.4;
                float cloud = Cut(thick * saturate(low), 0.66, 0.0);
                c = lerp(c, up > 0.40 ? SKY : SKY_LOW, cloud);
                return CauseOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
