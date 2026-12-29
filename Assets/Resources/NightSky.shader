// The sky of Until Sunrise, as a black and white film has it: stars, a moon with drifting clouds in front of it, and the sun coming up.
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
                float toMoon = acos(clamp(dot(d, moon), -1.0, 1.0)), toSun = acos(clamp(dot(d, sun), -1.0, 1.0));
                float veil = saturate(1.0 - dawn * 1.25);

                // A painted cloth with a lamp behind it. All of this is light: 1 is white.
                float clear = lerp(0.016, 0.16, late) + 0.13 * exp(-toMoon * 5.0) * veil + 0.42 * exp(-toSun * 2.2) * smoothstep(0.05, 0.9, dawn);

                // Stars: one to a cell, twinkling, fading as the light comes.
                float3 q = d * 95.0, cell = floor(q);
                float seed = hash(cell);
                float3 at = 0.5 + 0.3 * (float3(hash(cell + 7.0), hash(cell + 19.0), hash(cell + 31.0)) * 2.0 - 1.0);
                float star = saturate(1.0 - length(frac(q) - at) * 7.0) * step(0.95, seed);
                star *= 0.55 + 0.45 * sin(_Time.y * (1.0 + seed * 3.0) + seed * 400.0);
                star *= smoothstep(0.05, 0.4, h) * saturate(1.0 - dawn * 2.2);

                // The moon: too bright for the film, with a few seas that just show.
                float3 side = normalize(cross(float3(0.0, 1.0, 0.0), moon));
                float2 face = float2(dot(d, side), dot(d, cross(moon, side))) / 0.135;
                float seas = tex2Dlod(_NightNoise, float4(face * 0.17 + 0.3, 0.0, 0.0)).r * 0.72 + tex2Dlod(_NightNoise, float4(face * 0.52 + 0.1, 0.0, 0.0)).r * 0.28;
                float disc = smoothstep(1.0, 0.96, length(face)) * step(toMoon, 1.0);
                float surface = lerp(0.7, 1.25, smoothstep(0.4, 0.58, seas)) * lerp(1.0, 0.3, smoothstep(0.1, 0.8, dawn));

                // Clouds, lit through by whatever stands behind them, with bright rims.
                float2 uv = d.xz / (h + 0.22) * 1.35;
                float c = cover(uv), cloud = smoothstep(0.42, 0.66, c) * smoothstep(0.0, 0.14, h);
                float rim = saturate((c - cover(uv + (moon.xz - d.xz) * 0.22)) * 6.0 + 0.35), under = saturate((c - cover(uv + (sun.xz - d.xz) * 0.16)) * 6.0 + 0.4);
                float shine = 0.045 + (0.05 + 0.34 * exp(-toMoon * 2.0)) * (0.45 + 0.75 * rim) * veil + (0.10 + 0.75 * under * exp(-toSun * 1.3)) * smoothstep(0.0, 0.75, dawn);

                float light = lerp(clear + star * 0.8 * (1.0 - disc), surface, disc * smoothstep(-0.02, 0.05, d.y));
                light = lerp(light, shine, cloud * lerp(0.92, 0.16, disc));
                // The sun itself, too bright to look at.
                light = lerp(light, 2.4, smoothstep(0.082, 0.070, toSun) * smoothstep(-0.01, 0.01, d.y) * (1.0 - cloud * 0.3));

                // The fog's own colour along the horizon, so the graveyard melts into it.
                float behind = exp(-toMoon * 2.0) * veil + 0.7 * exp(-toSun * 2.0) * late;
                #ifdef UNITY_COLORSPACE_GAMMA
                light = pow(max(light, 0.0), 1.0 / 2.2);
                behind *= 0.45;
                #endif
                float3 col = lerp(unity_FogColor.rgb * (1.0 + 1.2 * behind), light.xxx, smoothstep(0.0, 0.24, h));
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
