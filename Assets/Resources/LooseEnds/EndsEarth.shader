// The Earth going by under the cupola, with its clouds, its air and the stars round it. Drawn on the inside of a ball round the camera.
Shader "Arena/EndsEarth"
{
    Properties
    {
        _Main ("The Earth, all round, clouds in alpha", 2D) = "black" {}
        _Orbit ("Seconds", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ends.cginc"

            sampler2D _Main;
            float _Orbit;

            static const float3 SUN = float3(-0.36, 0.74, -0.57), EARTH = float3(-1.02, -0.66, 0.10); // where it is, in Earths

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                float4 p = mul(UNITY_MATRIX_P, float4(mul((float3x3)UNITY_MATRIX_V, vertex.xyz * 50), 1));
                #if UNITY_REVERSED_Z
                p.z = p.w * 0.000001;
                #else
                p.z = p.w * 0.999999;
                #endif
                o.pos = p;
                return o;
            }

            float Luck(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }

            half3 Stars(float3 d)
            {
                float3 q = d * 90, cell = floor(q);
                float luck = Luck(cell);
                float3 at = cell + 0.5 + (float3(Luck(cell + 7), Luck(cell + 13), Luck(cell + 29)) - 0.5) * 0.7;
                float off = length(cross(at, d)), big = 0.05 + 0.10 * frac(luck * 91);
                half3 tone = lerp(half3(1, 0.80, 0.62), half3(0.70, 0.84, 1), frac(luck * 37));
                return step(0.93, luck) * smoothstep(big, big * 0.3, off) * (0.3 + 1.6 * frac(luck * 53)) * tone;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way), sun = normalize(SUN);
                float along = dot(d, EARTH), off2 = dot(EARTH, EARTH) - along * along;
                float high = sqrt(max(0, off2)) - 1; // how far over the ground this line of sight passes
                half3 c = 0;
                if (along < 0 || high > 0)
                {
                    c = Stars(d) + half3(1, 0.95, 0.85) * (pow(saturate(dot(d, sun)), 1500) * 30 + pow(saturate(dot(d, sun)), 60) * 0.10);
                    if (along > 0)
                    {
                        float3 edge = normalize(d * along - EARTH);
                        half day = saturate(dot(edge, sun) * 1.5 + 0.35);
                        c *= saturate(high * 60);
                        c += (half3(0.24, 0.55, 1.3) * exp(-high * 95) * 1.5 + half3(0.45, 0.75, 1.1) * exp(-high * 420)) * day;
                    }
                    return Out(c, 1);
                }
                float3 p = d * (along - sqrt(max(0, 1 - off2))) - EARTH; // on the ground
                float3 n = normalize(p);
                // It turns under them, along the way they fly
                const float3 axis = float3(0.33, 0.12, 0.94);
                float a = _Orbit * 0.0045 + 2.2, s, k;
                sincos(a, s, k);
                float3 ax = normalize(axis), g = n * k + cross(ax, n) * s + ax * dot(ax, n) * (1 - k);
                float2 uv = float2(atan2(g.x, g.z) * 0.15915494 + 0.5, asin(clamp(g.y, -1, 1)) * 0.31830989 + 0.5);
                float2 seam = float2(frac(uv.x + 0.5), uv.y); // where one side meets the other, the texture would think it runs back all the way
                float2 dx = abs(ddx(uv.x)) < abs(ddx(seam.x)) ? ddx(uv) : ddx(seam), dy = abs(ddy(uv.x)) < abs(ddy(seam.x)) ? ddy(uv) : ddy(seam);
                half4 ground = tex2Dgrad(_Main, uv, dx, dy);
                half3 land = Lin(ground.rgb);
                half cloud = ground.a, lit = saturate(dot(n, sun) * 1.15 + 0.08), facing = saturate(dot(n, -d));
                half sea = saturate((land.b - land.r) * 6);
                half glint = pow(saturate(dot(reflect(d, n), sun)), 40) * sea * (1 - cloud);
                c = lerp(land * 1.35, half3(0.95, 0.97, 1), cloud * 0.92) * lit * 1.55 + half3(1, 0.85, 0.6) * glint * 0.9;
                // More and more air towards its edge
                half air = pow(1 - facing, 2.6);
                c = lerp(c, half3(0.32, 0.60, 1.10) * lit * 1.4, saturate(air * 0.95 + 0.07));
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
