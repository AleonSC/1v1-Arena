// The water: shallow and dark, a mirror for the sky, for every column that still stands, and for the lamps.
Shader "Arena/Sunder Water"
{
    Properties
    {
        _Wake0 ("Where a fighter stirs it, how high above it, how hard", Vector) = (0, 0, 0, 0)
        _Wake1 ("The other one", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            float4 _Wake0, _Wake1;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            float2 Slope(float2 p)
            {
                const float e = 0.12;
                float t = _SunderSun.w;
                float2 a = p * 0.55 + float2(t * 0.22, t * 0.13), b = p * 1.7 + float2(-t * 0.31, t * 0.24);
                float h = Noise(a) + 0.35 * Noise(b);
                return float2(Noise(a + float2(e, 0)) + 0.35 * Noise(b + float2(e * 3, 0)) - h, Noise(a + float2(0, e)) + 0.35 * Noise(b + float2(0, e * 3)) - h) / e;
            }

            // Rings that run out from under a fighter who flies low.
            float2 Rings(float2 p, float4 wake, out float foam)
            {
                float2 d = p - wake.xy;
                float far = length(d), low = saturate(1 - wake.z / 7) * wake.w, reach = low * exp(-far * 0.2) * saturate(far * 0.7);
                float wave = sin(far * 3.1 - _SunderSun.w * 13);
                foam = low * smoothstep(0.55, 1, wave) * exp(-far * 0.42) * saturate(far - 0.4) * smoothstep(0.35, 0.75, Noise(p * 3.3 + _SunderSun.w));
                return d / max(far, 0.05) * cos(far * 3.1 - _SunderSun.w * 13) * reach * 0.55;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 to = i.world - _WorldSpaceCameraPos;
                float far = length(to);
                float3 way = to / far;
                float foam0, foam1;
                float2 slope = Slope(i.world.xz) * 0.055 / (1 + far * 0.012) + Rings(i.world.xz, _Wake0, foam0) + Rings(i.world.xz, _Wake1, foam1);
                float3 n = normalize(float3(-slope.x, 1, -slope.y)), back = reflect(way, n);
                back.y = abs(back.y) + 0.004;

                half3 mirror = Dusk(normalize(back));
                // The columns, met by the mirrored ray.
                float a = max(dot(back.xz, back.xz), 1e-5), best = 1e4;
                for (int k = 0; k < COLUMNS; k++)
                {
                    float4 c = _SunderColumn[k];
                    float2 o = i.world.xz - c.xy;
                    float b = dot(o, back.xz), d = b * b - a * (dot(o, o) - c.z * c.z * 0.86);
                    if (d < 0) continue;
                    float t = (-b - sqrt(d)) / a;
                    if (t < 0 || t > best) continue;
                    float high = back.y * t;
                    if (high > c.w * 0.93) continue;
                    best = t;
                    half2 side = normalize(o + back.xz * t);
                    half3 stone = half3(0.055, 0.045, 0.062) * (SUNLIGHT * saturate(dot(side, _SunderSun.xz)) * 1.2 + 0.55);
                    mirror = lerp(stone, Dusk(normalize(float3(back.x, 0.01, back.z))), 1 - exp(-(t + far) * 0.005));
                }
                // The lamps, drawn out by the ripples.
                for (int l = 0; l < LAMPS; l++)
                {
                    float3 lamp = _SunderLampAt[l].xyz - i.world;
                    float gap = length(lamp), k = saturate(1 - gap * _SunderLampAt[l].w);
                    mirror += _SunderLamp[l].rgb * (pow(saturate(dot(back, lamp / max(gap, 1e-3))), 60) * 1.6 + 0.05) * k;
                }
                half fresnel = 0.05 + 0.95 * pow(1 - saturate(dot(-way, n)), 4);
                half3 deep = half3(0.012, 0.035, 0.05) + half3(0.05, 0.10, 0.10) * Sunlit(i.world) * 0.5;
                half3 c = lerp(deep, mirror, saturate(fresnel + 0.18));
                c += SUNLIGHT * pow(saturate(dot(back, _SunderSun.xyz)), 420) * 3 * Sunlit(i.world);
                c = lerp(c, half3(0.55, 0.50, 0.55), saturate(foam0 + foam1) * 0.75);
                return Out(Stage(Haze(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
