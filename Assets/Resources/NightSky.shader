// The sky of Until Sunrise: stars, a moon with drifting clouds in front of it, and the sun coming up.
// Drawn on any big mesh around the camera (see Graveyard). _Color carries how far the night is along:
// red = 0..1, green = the remainder, so it survives being sent to the joiner in 8 bits a channel.
Shader "Arena/Night Sky"
{
    Properties { _Color ("Dawn (r + g / 255)", Color) = (0, 0, 0, 1) }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            float4 _Color;
            sampler2D _NightNoise;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.dir = world - _WorldSpaceCameraPos;
                o.pos = UnityWorldToClipPos(world);
                return o;
            }

            float hash (float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float cover (float2 uv)
            {
                float2 wind = _Time.y * float2(0.0035, 0.0015);
                float n = tex2Dlod(_NightNoise, float4(uv * 0.11 + wind, 0.0, 0.0)).r * 0.62;
                n += tex2Dlod(_NightNoise, float4(uv * 0.31 + wind * 2.2 + 0.37, 0.0, 0.0)).r * 0.27;
                n += tex2Dlod(_NightNoise, float4(uv * 0.9 + wind * 3.6 + 0.71, 0.0, 0.0)).g * 0.11;
                return n;
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 sent = _Color.rg;
                #ifndef UNITY_COLORSPACE_GAMMA
                sent = float2(LinearToGammaSpaceExact(sent.x), LinearToGammaSpaceExact(sent.y)); // it's a number, not a colour
                #endif
                float dawn = sent.x + sent.y / 255.0, late = dawn * dawn;
                float3 d = normalize(i.dir);
                float h = max(d.y, 0.0);
                // These two match Graveyard.MoonAt and Graveyard.SunAt.
                float3 moon = normalize(float3(-0.814, 0.5 - dawn * 0.75, -0.296));
                float3 sun = normalize(float3(1.0, lerp(-0.42, 0.24, dawn), 0.0));
                float toMoon = dot(d, moon), toSun = dot(d, sun);

                // The fog's own colour along the horizon, so the graveyard melts into it.
                float3 low = unity_FogColor.rgb;
                float3 mid = lerp(float3(0.05, 0.075, 0.14), float3(0.86, 0.42, 0.34), late);
                float3 top = lerp(float3(0.012, 0.018, 0.045), float3(0.25, 0.3, 0.52), late);
                float3 col = lerp(low, mid, smoothstep(0.0, 0.2, h));
                col = lerp(col, top, smoothstep(0.12, 0.75, h));

                // The horizon catches fire well before the sun clears it.
                float glow = pow(saturate(toSun * 0.5 + 0.5), 6.0) * smoothstep(0.05, 0.9, dawn);
                col += glow * float3(1.0, 0.42, 0.14) * exp(-h * 5.0) * 0.9;
                col += pow(saturate(toSun), 90.0) * float3(1.0, 0.7, 0.35) * dawn * 0.8;

                // Stars: one to a cell, twinkling, fading as the light comes.
                float3 q = d * 95.0, cell = floor(q);
                float seed = hash(cell);
                float3 at = 0.5 + 0.3 * (float3(hash(cell + 7.0), hash(cell + 19.0), hash(cell + 31.0)) * 2.0 - 1.0);
                float star = saturate(1.0 - length(frac(q) - at) * 9.0) * step(0.93, seed);
                star *= 0.55 + 0.45 * sin(_Time.y * (1.0 + seed * 3.0) + seed * 400.0);
                star *= smoothstep(0.05, 0.4, h) * saturate(1.0 - dawn * 2.2);
                float3 stars = star * lerp(float3(0.7, 0.85, 1.0), float3(1.0, 0.86, 0.7), frac(seed * 57.0)) * 1.6;

                // The moon: a grey-blotched disc, shine a little unevenly.
                float3 side = normalize(cross(float3(0.0, 1.0, 0.0), moon));
                float2 face = float2(dot(d, side), dot(d, cross(moon, side))) / 0.105;
                float r = length(face);
                float seas = tex2Dlod(_NightNoise, float4(face * 0.17 + 0.3, 0.0, 0.0)).r;
                float disc = smoothstep(1.0, 0.955, r) * step(0.0, toMoon);
                float3 pale = lerp(float3(1.0, 0.97, 0.88), float3(1.0, 0.55, 0.32), smoothstep(0.1, 0.8, dawn));
                seas = seas * 0.72 + tex2Dlod(_NightNoise, float4(face * 0.52 + 0.1, 0.0, 0.0)).r * 0.28;
                float3 surface = pale * lerp(0.36, 0.82, smoothstep(0.4, 0.58, seas)) * (1.0 - 0.35 * r * r);
                float veil = saturate(1.0 - dawn * 1.25);
                float3 halo = pale * (pow(saturate(toMoon), 220.0) * 0.5 + pow(saturate(toMoon), 26.0) * 0.2) * veil;

                // Clouds, thinner towards the moon's own light, with bright rims.
                float2 uv = d.xz / (h + 0.22) * 1.35;
                float c = cover(uv);
                float cloud = smoothstep(0.47, 0.7, c) * smoothstep(0.015, 0.16, h);
                float rim = saturate((c - cover(uv + (moon.xz - d.xz) * 0.22)) * 6.0 + 0.35);
                float3 shine = float3(0.05, 0.065, 0.1) + pale * rim * (0.05 + 0.6 * pow(saturate(toMoon), 9.0)) * veil;
                float under = saturate((c - cover(uv + (sun.xz - d.xz) * 0.16)) * 6.0 + 0.4);
                float3 burning = lerp(float3(0.42, 0.2, 0.28), float3(1.15, 0.56, 0.3), under * (0.4 + 0.6 * saturate(toSun * 0.6 + 0.4)));
                shine = lerp(shine, burning, smoothstep(0.0, 0.75, dawn));

                col += stars * (1.0 - disc);
                col += halo;
                col = lerp(col, surface, disc * smoothstep(-0.02, 0.05, d.y) * lerp(1.0, 0.55, dawn));
                col = lerp(col, shine, cloud * lerp(0.9, 0.42, disc));

                // The sun itself, too bright to look at.
                float ball = smoothstep(0.9968, 0.9976, toSun) * smoothstep(-0.01, 0.01, d.y);
                col = lerp(col, float3(1.6, 1.25, 0.8), ball * (1.0 - cloud * 0.4));
                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
