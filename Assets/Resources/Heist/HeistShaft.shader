// Moonlight standing in the dusty air under a skylight. On a mesh with the outline of the shaft; _Box is the opening it
// comes through (x, z, half width, half depth) and _Way how far it leans for each metre down.
Shader "Arena/Heist Shaft"
{
    Properties
    {
        _Box ("Opening", Vector) = (0, 0, 1, 1)
        _Way ("Lean x, z; height of the opening; strength", Vector) = (0.4, 0.5, 5, 1)
        _Room ("Walls it stops at (x, z from; x, z to)", Vector) = (-99, -99, 99, 99)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+4" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Front
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Heist.cginc"

            float4 _Box, _Way, _Room;
            sampler2D _NightNoise;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = UnityWorldToClipPos(o.world);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, ray = normalize(i.world - eye);
                float2 at = i.screen.xy / i.screen.w;
                float solid = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, at)) / max(dot(ray, -UNITY_MATRIX_V[2].xyz), 0.05);
                // Stand the shaft up straight, and it is a box.
                float3 o = float3(eye.xz - _Way.xy * (_Way.z - eye.y) - _Box.xy, eye.y), d = float3(ray.xz + _Way.xy * ray.y, ray.y);
                d = abs(d) < 1e-5 ? 1e-5 : d;
                float3 lo = float3(-_Box.zw, 0), hi = float3(_Box.zw, _Way.z);
                float3 a = (lo - o) / d, b = (hi - o) / d;
                float3 enter = min(a, b), leave = max(a, b);
                float from = max(max(max(enter.x, enter.y), enter.z), 0), to = min(min(min(leave.x, leave.y), leave.z), solid);
                clip(to - from);
                float jitter = frac(52.9829189 * frac(dot(at * _ScreenParams.xy, float2(0.06711056, 0.00583715))));
                float sum = 0, stride = (to - from) / 7;
                for (int k = 0; k < 7; k++)
                {
                    float t = from + (k + jitter) * stride;
                    float3 q = o + d * t;
                    float2 p = eye.xz + ray.xz * t;
                    float2 side = saturate((_Box.zw - abs(q.xy)) * 3.5);
                    float dust = tex2Dlod(_NightNoise, float4(q.xy * 0.17 + q.z * 0.11 + _Time.y * float2(0.011, 0.007), 0, 0)).r;
                    sum += side.x * side.y * step(_Room.x, p.x) * step(p.x, _Room.z) * step(_Room.y, p.y) * step(p.y, _Room.w) * (0.35 + 0.65 * q.z / _Way.z) * saturate(dust * 2.2 - 0.4);
                }
                return Over(_HeistMoon.rgb * _HeistPower.x * sum * stride * _Way.w, 0, 0.02);
            }
            ENDCG
        }
    }
    Fallback Off
}
