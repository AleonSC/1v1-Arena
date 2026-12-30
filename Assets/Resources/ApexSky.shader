// Apex Rush's skies: over the city a low sun behind torn clouds, first stars and the far side of town on the horizon. Elsewhere
// a storm over a harbour, sunrise in the mountains, a hot afternoon in the desert, or the Earth from above.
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
            #pragma multi_compile _ APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #pragma multi_compile _ APEX_INTRO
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

            float Mist(float2 p) { return tex2Dlod(_ApexNoise, float4(p, 0, 0)).b; }
            float Blot(float2 p) { return tex2Dlod(_ApexNoise, float4(p, 0, 0)).g; }

            float3 Stars(float3 d, float amount)
            {
                float3 cell = floor(d * 190.0), within = frac(d * 190.0) - 0.5;
                float star = ApexHash(cell.xy + cell.z * 37.0);
                return lerp(float3(0.7, 0.85, 1.0), float3(1.0, 0.85, 0.65), ApexHash(cell.yz)) * step(1.0 - 0.015 * amount, star) * saturate(1.0 - dot(within, within) * 9.0)
                    * (0.35 + 1.6 * pow(ApexHash(cell.zx), 4.0)) * (0.75 + 0.25 * sin(_ApexTime * 2.0 + star * 900.0));
            }

            #if defined(APEX_HARBOUR)
            float3 Scene(float3 d, float3 c, float up, float toward, float side)
            {
                float2 sheet = d.xz / (up + 0.16);
                float thick = Cloud(sheet * 0.10), roll = Cloud(sheet * 0.23 + 0.4), around = atan2(d.x, d.z);
                float3 town = ApexSky(normalize(float3(d.x, 0.02, d.z)));
                c = lerp(c, c * 0.45 + lerp(float3(0.030, 0.052, 0.068), town, 0.55 * smoothstep(0.75, 0.05, up)) * 0.62 * (1.0 - smoothstep(0.40, 0.62, thick)), smoothstep(0.02, 0.16, up) * 0.85);
                c *= 0.65 + 0.75 * roll;
                // Lightning inside the cloud, out at sea, and down into the water. Somewhere else every time.
                float place = floor(_ApexTime * 0.2) * 0.137, east = d.x + 0.35 - 0.9 * (frac(place * 7.0) - 0.5), rise = d.y - 0.27;
                float bolt = exp(-east * east * 9.0 - rise * rise * 21.0) * step(0.0, d.z);
                c += float3(0.42, 0.50, 0.72) * bolt * (0.35 + smoothstep(0.40, 0.70, roll)) * _ApexBolt;
                float zig = east - 0.02 + 0.095 * (Blot(float2(d.y * 0.9, 0.3 + place)) - 0.5) + 0.05 * (Blot(float2(d.y * 3.1, 0.7 + place)) - 0.5);
                c += float3(5.0, 5.6, 7.5) * smoothstep(0.0032, 0.0008, abs(zig)) * step(0.0, d.y) * step(d.y, 0.30) * step(0.0, d.z) * _ApexBolt;
                float windows, shore = Skyline(around, d.y + 0.002, 26.0, 0.060, 4.0, windows), kind = ApexHash(floor(around * 26.0).xx);
                float3 signs = kind > 0.7 ? float3(0.2, 0.9, 1.0) : kind > 0.4 ? float3(1.0, 0.12, 0.55) : float3(1.0, 0.62, 0.30);
                return lerp(c, town * 0.35 + signs * windows * 0.55, shore * smoothstep(0.35, 0.75, ApexHeading(d, float2(0.75, 0.66))));
            }
            #elif defined(APEX_PASS)
            float3 Scene(float3 d, float3 c, float up, float toward, float side)
            {
                float dawn = ApexHeading(d, ApexSunDir.xz), around = atan2(d.x, d.z);
                c += Stars(d, 1.2) * smoothstep(0.25, 0.7, up) * (1.0 - dawn) * 0.8; // the last ones
                float full = dot(d, float3(-0.76488, 0.37010, -0.51815));
                c += float3(0.75, 0.78, 0.85) * smoothstep(0.99950, 0.99966, full) * (0.45 + 0.75 * Mist(d.xy * 9.0)) * 0.7;
                c += float3(22.0, 11.0, 5.0) * smoothstep(0.99925, 0.99960, toward);
                float2 sheet = float2(dot(d.xz, float2(0.90, 0.44)), dot(d.xz, float2(-0.44, 0.90)) * 0.42) / (up + 0.10);
                float thick = Cloud(sheet * 0.13), beyond = Cloud(sheet * 0.13 + float2(0.012, 0.0)), edge = saturate((thick - beyond) * 9.0 + 0.5);
                float cover = smoothstep(0.50, 0.70, thick) * smoothstep(0.03, 0.12, up) * (1.0 - smoothstep(0.55, 0.95, up) * 0.7);
                float3 lit = lerp(float3(0.85, 0.36, 0.52), float3(2.6, 1.05, 0.50), side * side) * (0.35 + 0.9 * edge), shade = lerp(float3(0.20, 0.17, 0.38), float3(0.70, 0.30, 0.36), side * side);
                c = lerp(c, lerp(lit, shade, smoothstep(0.58, 0.82, thick)), cover * 0.85);
                // Range behind range.
                float3 low = ApexSky(normalize(float3(d.x, 0.04, d.z)));
                for (int n = 0; n < 3; n++)
                {
                    float k = float(n), q = around * (2.2 + k * 1.3) + k * 3.7;
                    float ridge = (0.155 - 0.036 * k) * (0.35 + 0.65 * Mist(float2(q * 0.060, 0.17 + k * 0.3)) + 0.35 * abs(frac(q * 1.3 + Blot(float2(q * 0.3, 0.6)) * 0.6) - 0.5));
                    float snow = smoothstep(0.35, 0.65, Blot(float2(q * 0.35 + d.y * 1.5, d.y * 3.0)));
                    float3 slope = lerp(float3(0.150, 0.165, 0.330), float3(0.95, 0.42, 0.36), (1.0 - dawn) * smoothstep(0.35, 0.9, d.y / max(ridge, 0.01)) * 0.8) + 0.06 * snow;
                    c = lerp(c, lerp(low * 0.72, slope, 0.40 + 0.2 * k), smoothstep(ridge + 0.0015, ridge - 0.0015, d.y));
                }
                return c;
            }
            #elif defined(APEX_MESA)
            float3 Scene(float3 d, float3 c, float up, float toward, float side)
            {
                float2 sheet = d.xz / (up + 0.13);
                float thick = Cloud(sheet * 0.17 + 0.2), beyond = Cloud(sheet * 0.17 + 0.2 + ApexSunDir.xz * 0.016), around = atan2(d.x, d.z);
                float cover = smoothstep(0.545, 0.66, thick) * smoothstep(0.02, 0.12, up), edge = saturate((thick - beyond) * 8.0 + 0.55);
                c += float3(26.0, 20.0, 12.0) * smoothstep(0.99930, 0.99965, toward);
                c = lerp(c, lerp(float3(0.62, 0.62, 0.72), float3(2.1, 1.78, 1.42), edge), cover * 0.86);
                // Tables of rock, two rows deep.
                float3 low = ApexSky(normalize(float3(d.x, 0.03, d.z)));
                for (int n = 0; n < 2; n++)
                {
                    float k = float(n), q = around * (3.0 + k * 1.9) + k * 5.1, a = Mist(float2(q * 0.05, 0.31 + k * 0.23));
                    float ridge = (0.050 - 0.016 * k) * (0.25 + 0.95 * smoothstep(0.48, 0.53, a) + 0.45 * smoothstep(0.60, 0.63, a) + 0.1 * Blot(float2(q * 0.4, 0.8)));
                    c = lerp(c, lerp(low, float3(0.46, 0.20, 0.17), 0.42 + 0.25 * k), smoothstep(ridge + 0.001, ridge - 0.001, d.y));
                }
                return c;
            }
            #elif defined(APEX_ORBIT)
            float3 Scene(float3 d, float3 c, float up, float toward, float side)
            {
                float across = dot(d, float3(0.35053, 0.62094, 0.70107)) * 3.4, band = exp(-across * across); // the Milky Way
                float dust = Mist(float2(atan2(d.x, d.z) * 0.32, d.y * 0.6)) * 0.6 + Blot(float2(d.x * 1.1 + d.z, d.y * 1.7) * 0.9) * 0.4;
                c += lerp(float3(0.030, 0.040, 0.075), float3(0.120, 0.085, 0.080), dust) * band * smoothstep(0.30, 0.75, dust) * 1.3;
                c += Stars(d, 2.2 + 5.0 * band) * 1.7;
                float4 earth = ApexEarth(d, true);
                c = c * (1.0 - earth.a) + earth.rgb;
                return c + (float3(60.0, 56.0, 50.0) * smoothstep(0.99955, 0.99975, toward) + float3(3.0, 2.76, 2.4) * pow(side, 5000.0)) * (1.0 - earth.a);
            }
            #endif

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 c = ApexSky(d);
                float up = max(d.y, 0.0), toward = dot(d, ApexSunDir), side = saturate(toward * 0.5 + 0.5);
                #ifdef APEX_COUNTRY
                return float4(ApexNight(ApexOut(Scene(d, c, up, toward, side)), d), 1.0);
                #else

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
                return float4(ApexNight(ApexOut(c), d), 1.0);
                #endif
            }
            ENDCG
        }
    }
    Fallback Off
}
