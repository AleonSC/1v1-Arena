// The sky, on the inside of a big ball: the sun is nearly down, and long thin clouds catch it from below.
Shader "Arena/Train Sky"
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
            #include "Train.cginc"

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
                half3 c = Evening(way);
                float up = max(way.y, 0.001);
                float2 flat_ = way.xz / (up + 0.13);
                float t = _TrainSun.w * 0.006;
                float bend = Noise(float3(flat_ * 0.5, 7)) * 1.5;
                float bank = Rough(float3(flat_.x * 0.55 + bend, 2.7, flat_.y * 1.5 - t)) * 0.68 + Noise(float3(flat_.x * 2.2 + bend, 9, flat_.y * 9 - t * 2)) * 0.32;
                float thick = smoothstep(0.47, 0.74, bank) * smoothstep(0.01, 0.12, up) * smoothstep(0.95, 0.35, up);
                float sun = pow(saturate(dot(way, _TrainSun.xyz) * 0.5 + 0.5), 3);
                half3 cloud = lerp(half3(0.78, 0.40, 0.42), half3(2.1, 1.05, 0.45), sun) * lerp(1.05, 0.55, smoothstep(0.55, 0.85, bank) * 0.8);
                c = lerp(c, cloud, thick * 0.80);
                c += half3(6.0, 3.6, 1.5) * smoothstep(0.99925, 0.99965, dot(way, _TrainSun.xyz)) * (1 - thick * 0.6);
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
