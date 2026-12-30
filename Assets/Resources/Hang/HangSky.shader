// The night over Hang Time: a full moon behind clouds, and searchlights that look for somebody. On a box round the camera (HangView.cs).
Shader "Arena/Hang Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Geometry+30" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Hang.cginc"
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Behind everything, however far away that is
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = 0.0;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                return o;
            }

            float Beam(float3 d, float turn, float lean)
            {
                float c = (atan2(d.x, d.z) - turn) * cos(d.y * 2.0) - d.y * lean;
                return exp(-abs(c) * (26.0 - d.y * 14.0)) * smoothstep(-0.02, 0.1, d.y) * (1.0 - smoothstep(0.2, 1.1, d.y));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way), e = float3(d.x, d.y, abs(d.z));
                float y = max(d.y, -0.05), now = _HangNow.x;
                float light = lerp(0.52, 0.10, pow(saturate(y * 1.35), 0.55));
                float2 p = e.xz / (y + 0.22);
                float c = Cloud(p * 1.3 + 3.0 + float2(now * 0.008, 0.0));
                light += (c - 0.42) * 0.36 * smoothstep(-0.02, 0.25, y);
                float away = acos(clamp(dot(e, normalize(float3(-0.42, 0.40, 0.8))), -1.0, 1.0));
                light += 0.42 * exp(-away * 7.0) + 0.18 * exp(-away * 2.2);
                light = lerp(light, 0.93 - 0.12 * Cloud(e.xy * 22.0), 1.0 - smoothstep(0.062, 0.066, away));
                light = lerp(light, light * 0.55, (1.0 - smoothstep(0.0, 0.08, away)) * smoothstep(0.5, 0.62, Cloud(p * 3.0 + float2(now * 0.02, 0.0))));
                light += 0.34 * (Beam(d, 0.55, 0.7 * sin(now * 0.23) + 0.1) + Beam(d, -0.5, 0.7 * sin(now * 0.19 + 2.0) - 0.1) + Beam(d, 0.1, 0.9 * sin(now * 0.15 + 4.0)));
                return HangOut(light.xxx, 1.0);
            }
            ENDCG
        }
    }
}
