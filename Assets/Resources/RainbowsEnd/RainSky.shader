// The sky, on the inside of a big ball: morning blue, high thin clouds, and down below a sea of clouds with the sun on it.
Shader "Arena/Rain Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rainbow.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.way = world - _WorldSpaceCameraPos;
                return o;
            }

            // How high the tops of the clouds reach at a spot, 0 to 1.
            float Tops(float2 p, float t)
            {
                p = p * 0.013 + float2(t * 0.004, 0);
                float a = Noise(p) * 0.55 + Noise(p * 2.3 + 3.1) * 0.27, b = 1 - abs(Noise(p * 4.7 + 9.2) * 2 - 1), c = 1 - abs(Noise(p * 10.3 + 1.7) * 2 - 1);
                return a + b * 0.13 + c * 0.05;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                float t = _RainSun.w;
                half3 c = Sky(way);
                half3 sun = half3(1.0, 0.74, 0.42);
                if (way.y > 0)
                {
                    // Wisps high up, and banks of cloud along the horizon.
                    float2 at = way.xz / (way.y + 0.12);
                    float wisp = Clouds(float2(at.x * 1.1 + t * 0.003, at.y * 2.6 + at.x * 0.6));
                    c = lerp(c, half3(1.02, 0.99, 0.97), smoothstep(0.50, 0.85, wisp) * 0.55 * smoothstep(0.05, 0.4, way.y));
                    float round_ = atan2(way.x, way.z);
                    float bank = Clouds(float2(round_ * 5.5 + 11 + t * 0.002, 2.0)) * 0.20 + Clouds(float2(round_ * 17, 5.0)) * 0.055 - 0.045;
                    float over = way.y - bank, puff = Clouds(float2(round_ * 14, way.y * 26));
                    half in_ = smoothstep(0.006, -0.010, over + (puff - 0.5) * 0.02);
                    half3 bright = lerp(half3(0.40, 0.51, 0.72), half3(0.82, 0.77, 0.73), saturate(puff * 1.15 + over * 5 + 0.25));
                    c = lerp(c, bright, in_ * 0.86 * smoothstep(-0.02, 0.03, way.y));
                    c += half3(5, 4, 2.6) * smoothstep(0.99955, 0.9998, dot(way, _RainSun.xyz));
                    // Far off, a bow that nobody will ever reach, round the spot across from the sun.
                    float off = degrees(acos(clamp(dot(way, -normalize(float3(_RainSun.x, 0.10, _RainSun.z))), -1, 1)));
                    float u = (42.5 - off) / 3.6;
                    if (u > 0 && u < 1)
                    {
                        half3 bow = saturate(half3(1.5 - abs(u - 0.10) * 4.2 + max(0, u - 0.8) * 2.5, 1.35 - abs(u - 0.45) * 4.0, 1.3 - abs(u - 0.80) * 3.6));
                        c += bow * smoothstep(0, 0.2, u) * smoothstep(1, 0.8, u) * 0.20 * smoothstep(0.0, 0.10, way.y);
                    }
                }
                else
                {
                    float deep = (_WorldSpaceCameraPos.y - SEA) / max(-way.y, 0.004);
                    float2 at = _WorldSpaceCameraPos.xz + way.xz * deep;
                    // Down through them step by step, until there is cloud: that makes them stand up.
                    float2 slant = way.xz / max(-way.y, 0.05) * 8, over = at - slant;
                    float above = 1;
                    for (int k = 6; k >= 0; k--)
                    {
                        float2 q = at - slant * k / 6;
                        float gap = k / 6.0 - saturate((Tops(q, t) - 0.42) * 2.6);
                        if (gap <= 0 || k == 0) { at = lerp(over, q, saturate(above / max(above - gap, 1e-4))); break; }
                        above = gap; over = q;
                    }
                    float here = Tops(at, t), lee = Tops(at + _RainSun.xz * 7, t);
                    half lit = saturate(0.55 + (here - lee) * 5.5 + (here - 0.5) * 1.3);
                    half3 sea = lerp(half3(0.22, 0.31, 0.55), half3(0.74, 0.68, 0.64), lit * lit * (3 - 2 * lit));
                    sea = lerp(sea, sea * half3(1.04, 0.94, 0.92), saturate(0.7 - here));
                    half far = 1 - exp(-deep * 0.0024);
                    c = lerp(sea, c, far * 0.85);
                }
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
