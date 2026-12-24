// Zombie Survival's moonlit sky on a dome around the camera: drifting clouds, twinkling stars, and fires below the horizon.
Shader "Arena/City Sky"
{
    Properties
    {
        _Moon ("Direction to the moon", Vector) = (0.68, 0.6, -0.42, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _GritTex;
            float4 _Moon;

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.dir = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz * 50 + _WorldSpaceCameraPos, 1));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 1e-6;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                return o;
            }

            float hash (float3 p)
            {
                p = frac(p * 0.3183 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir), moon = normalize(_Moon.xyz);
                float up = max(d.y, 0.0), toMoon = saturate(dot(d, moon));

                half3 fog = unity_FogColor.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                fog = LinearToGammaSpace(fog);
                #endif
                half3 col = lerp(fog, half3(0.055, 0.07, 0.125), smoothstep(0.0, 0.3, up));
                col = lerp(col, half3(0.018, 0.024, 0.055), smoothstep(0.2, 0.85, up));

                // The city is still burning.
                float around = atan2(d.z, d.x);
                float fires = 0.5 + 0.5 * sin(around * 2.0 + 0.6) * sin(around * 3.0 - 1.1);
                col += half3(0.42, 0.15, 0.045) * fires * exp(-up * 11.0) * (0.9 + 0.1 * sin(_Time.y * 1.7 + around * 5.0));

                // Two sheets of cloud on a flat ceiling, brighter toward the moon.
                float2 ceiling = d.xz / (d.y + 0.12);
                float a = tex2Dlod(_GritTex, float4(ceiling * 0.055 + _Time.x * float2(0.05, 0.02), 0, 1)).g;
                float b = tex2Dlod(_GritTex, float4(ceiling * 0.16 + _Time.x * float2(0.11, 0.05), 0, 1)).g;
                float cloud = smoothstep(0.44, 0.74, a * 0.72 + b * 0.32) * smoothstep(0.02, 0.2, up);

                // One star at most in each little cell, somewhere inside it.
                float3 at = d * 120.0, cell = floor(at);
                float pick = hash(cell);
                float3 centre = cell + 0.25 + 0.5 * float3(hash(cell + 3.1), hash(cell + 7.7), hash(cell + 11.3));
                float star = step(0.93, pick) * smoothstep(0.24, 0.0, length(at - centre)) * smoothstep(0.08, 0.4, up);
                star *= 0.55 + 0.45 * sin(_Time.y * (1.0 + pick * 2.0) + pick * 90.0);
                col += star * lerp(half3(0.7, 0.8, 1.0), half3(1.0, 0.9, 0.75), frac(pick * 57.0)) * (1.0 - cloud) * 0.8;

                half3 silver = half3(0.62, 0.7, 0.92);
                half3 lit = half3(0.05, 0.058, 0.09) + silver * (pow(toMoon, 6.0) * 0.16 + pow(toMoon, 40.0) * 0.35) + half3(0.16, 0.06, 0.02) * fires * exp(-up * 5.0);
                col = lerp(col, lit * (0.6 + 0.8 * b), cloud * 0.85);

                // The moon itself, with a ring of haze.
                float disc = smoothstep(0.99655, 0.99675, dot(d, moon));
                float3 side = normalize(cross(float3(0, 1, 0), moon)), top = cross(moon, side);
                float2 face = float2(dot(d, side), dot(d, top));
                float seas = tex2Dlod(_GritTex, float4(face * 3.6 + 0.31, 0, 1)).g;
                half3 surface = half3(1.0, 0.98, 0.92) * lerp(0.72, 1.12, smoothstep(0.2, 0.8, seas));
                col = lerp(col, surface, disc * (1.0 - cloud * 0.7));
                col += silver * (pow(toMoon, 900.0) * 0.3 + pow(toMoon, 90.0) * 0.16 + pow(toMoon, 12.0) * 0.07) * (1.0 - disc * 0.8);

                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                return half4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
