// The sky over Run It Back: bands of colour, a low sun, and clouds with hard edges. On a box round the camera.
Shader "Arena/Tape Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off ZWrite Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tapes.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(i.way);
                float dots = Spread(i.pos.xy), y = max(v.y, 0.0), sun = dot(v, normalize(float3(-0.620, 0.330, -0.480)));
                // Seven bands from the horizon up, each running into the next in dots
                float3 bands[7] = { TapeHaze(v), float3(0.97, 0.70, 0.56), float3(0.86, 0.62, 0.66), float3(0.64, 0.58, 0.76), float3(0.45, 0.55, 0.80), float3(0.32, 0.46, 0.76), float3(0.24, 0.35, 0.66) };
                float at = min(pow(y, 0.72) * 8.2 + (1.0 - saturate(sun * 0.5 + 0.5)) * 1.2, 5.99);
                float3 c = bands[min(6, int(floor(at + saturate((dots - 0.5) * 0.9 + 0.5))))];
                c = lerp(c, float3(1.0, 0.86, 0.58), step(0.982 - dots * 0.012, sun) * 0.5);
                c = lerp(c, float3(1.0, 0.97, 0.80), step(0.9972, sun));
                // Clouds: long and flat, lit from below on the sunny side
                float2 q = v.xz / (v.y + 0.13) * float2(1.1, 1.9);
                q.x += _TapeNow.y * 0.006;
                float puff = TapeNoise(q) * 0.55 + TapeNoise(q * 2.3 + 7.0) * 0.30 + TapeNoise(q * 5.1 + 3.0) * 0.15, room = smoothstep(0.03, 0.16, v.y);
                float body = step(0.60, puff * room + (dots - 0.5) * 0.03), top = step(0.67, puff * room + (dots - 0.5) * 0.03);
                float3 lit = lerp(float3(0.93, 0.72, 0.72), float3(1.0, 0.85, 0.66), saturate(sun * 0.6 + 0.5));
                c = lerp(c, lit, body); c = lerp(c, float3(1.0, 0.95, 0.84), top);
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
