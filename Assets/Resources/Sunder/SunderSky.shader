// The sky, on the inside of a big ball: dusk, long clouds lit from below, first stars, a thin moon.
Shader "Arena/Sunder Sky"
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
            #include "Sunder.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.way = world - _WorldSpaceCameraPos;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                half3 c = Dusk(way);
                float up = max(way.y, 0.001);
                // Stars where it is dark enough, each with a blink of its own.
                float2 at = way.xz / (1 + up) * 90;
                float2 cell = floor(at);
                float one = Hash(cell), far = length(at - cell - 0.25 - 0.5 * float2(Hash(cell + 17), Hash(cell + 43)));
                c += step(0.86, one) * saturate(1 - far * (5 + 40 * (1 - one))) * smoothstep(0.18, 0.6, up) * (0.6 + 0.4 * sin(_SunderSun.w * (1 + one * 3) + one * 80)) * half3(0.8, 0.9, 1.1);
                // The moon, away from the sun, with the rest of it just to be seen.
                float3 moon = normalize(float3(-_SunderSun.x * 0.8 + 0.35, 0.42, -_SunderSun.z * 0.8));
                float3 side = normalize(cross(float3(0, 1, 0), moon));
                float2 m = float2(dot(way, side), dot(way, cross(moon, side))) / 0.055;
                float disc = dot(way, moon) > 0 ? smoothstep(1.02, 0.98, length(m)) : 0;
                float bright = smoothstep(0.93, 1.03, length(m - float2(0.42, -0.2)));
                c = lerp(c, c + half3(0.03, 0.035, 0.05) + bright * half3(1.0, 0.94, 0.82) * 1.1, disc);
                // Clouds in long bands, on fire towards the sun.
                float2 flat_ = way.xz / (up + 0.16);
                float bank = Clouds(float2(flat_.x * 0.55 + _SunderSun.w * 0.006, flat_.y * 1.5)), thick = smoothstep(0.50, 0.78, bank) * smoothstep(0.015, 0.14, up) * smoothstep(1.0, 0.45, up);
                float thin = Clouds(float2(flat_.x * 0.55 + 0.05 * _SunderSun.x, flat_.y * 1.5 + 0.09 * _SunderSun.z) + 0.03);
                float sun = pow(saturate(dot(way, _SunderSun.xyz) * 0.5 + 0.5), 3);
                half3 cloud = lerp(half3(0.055, 0.05, 0.11), half3(1.25, 0.42, 0.24), sun * (0.35 + 0.65 * saturate((bank - thin) * 9 + 0.5)));
                c = lerp(c, cloud, thick * 0.85);
                c += half3(3.0, 1.9, 0.9) * smoothstep(0.99935, 0.99965, dot(way, _SunderSun.xyz)) * (1 - thick);
                return Out(Stage(c), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
