// Apex Rush's dusk: a low sun behind torn clouds, first stars, and the far side of the city on the horizon.
Shader "Arena/Apex Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "ApexArt.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float Cloud(float2 p)
            {
                float2 q = p + _ApexTime * float2(0.0016, 0.0007);
                float big = tex2Dlod(_ApexNoise, float4(q * 0.9, 0, 1)).b, mid = tex2Dlod(_ApexNoise, float4(q * 2.3 + 0.31, 0, 0)).b;
                float fine = tex2Dlod(_ApexNoise, float4(q * 5.1 + 0.77, 0, 0)).g;
                return big * 0.55 + mid * 0.3 + fine * 0.15;
            }

            // A row of towers against the sky. Returns how solid they are; `lit` is their windows.
            float Skyline(float around, float up, float wide, float tall, float seed, out float lit)
            {
                float at = around * wide, cell = floor(at), within = at - cell;
                float2 h = ApexHash2(float2(cell, seed));
                float roof = tall * (0.25 + 0.75 * h.x * h.x), girth = 0.30 + 0.2 * h.y;
                float shoulder = abs(within - 0.5) > girth * 0.55 ? 0.78 : 1.0; // shoulders
                float inside = step(abs(within - 0.5), girth) * step(up, roof * shoulder);
                float low = step(up, tall * (0.16 + 0.1 * ApexHash(float2(floor(at * 2.3), seed + 5.0))));
                float2 w = floor(float2(at * 9.0, up / tall * 60.0));
                lit = step(0.66, ApexHash(w + seed * 7.0)) * inside * step(0.0, up) * step(0.35, frac(at * 9.0)) * step(0.4, frac(up / tall * 60.0));
                return max(inside, low);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = ApexSky(d);
                float up = max(d.y, 0.0), toward = dot(d, ApexSunDir), side = saturate(toward * 0.5 + 0.5);

                // Stars, away from the sun.
                float3 cell = floor(d * 170.0);
                float star = ApexHash(cell.xy + cell.z * 37.0);
                float3 within = frac(d * 170.0) - 0.5;
                c += step(0.985, star) * saturate(1.0 - dot(within, within) * 9.0) * (0.6 + 0.4 * sin(_ApexTime * 2.0 + star * 900.0)) * smoothstep(0.16, 0.6, up) * (1.0 - side * 0.8) * 1.1;

                // The sun, and clouds lit from below by it.
                float disc = smoothstep(0.99925, 0.99955, toward);
                float2 sheet = d.xz / (up + 0.11);
                float thick = Cloud(sheet * 0.11), beyond = Cloud(sheet * 0.11 + ApexSunDir.xz * 0.012);
                float cover = smoothstep(0.50, 0.70, thick) * smoothstep(0.015, 0.10, up) * (1.0 - smoothstep(0.55, 0.95, up) * 0.6);
                float edge = saturate((thick - beyond) * 9.0 + 0.45);
                float3 lit = lerp(float3(0.30, 0.095, 0.24), float3(2.3, 0.74, 0.28), side * side * side) * (0.25 + 0.95 * edge);
                float3 shade = lerp(float3(0.040, 0.028, 0.085), float3(0.30, 0.085, 0.13), side * side);
                float3 cloud = lerp(lit, shade, smoothstep(0.56, 0.80, thick));
                c += float3(9.0, 4.6, 1.9) * disc * (1.0 - cover * 0.6);
                c = lerp(c, cloud, cover * 0.88);

                // The far city, two rows deep in the haze.
                float around = atan2(d.x, d.z), windows, windows2;
                float back = Skyline(around, d.y + 0.004, 30.0, 0.125, 1.0, windows);
                float3 haze = ApexSky(normalize(float3(d.x, 0.03, d.z)));
                c = lerp(c, haze * 0.60 + float3(0.012, 0.010, 0.03) + float3(0.9, 0.52, 0.26) * windows * 0.16, back);
                float front = Skyline(around + 0.7, d.y + 0.006, 21.0, 0.085, 2.0, windows2);
                c = lerp(c, haze * 0.30 + float3(0.014, 0.011, 0.03) + lerp(float3(0.9, 0.55, 0.28), float3(0.3, 0.6, 1.0), step(0.6, ApexHash(floor(around * 21.0)))) * windows2 * 0.34, front);
                c = lerp(c, haze * 0.55, smoothstep(0.035, -0.03, d.y) * 0.75);
                return float4(ApexOut(c), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
