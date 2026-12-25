// The sky, on the inside of a big ball: a clear morning with long, soft clouds.
Shader "Arena/Wire Sky"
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
            #include "Wire.cginc"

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
                half3 c = Morning(way);
                float up = max(way.y, 0.001);
                float2 flat_ = way.xz / (up + 0.22);
                float t = _WireSun.w * 0.008;
                float bank = Rough(float3(flat_.x * 0.9 + t, 1.3, flat_.y * 2.1)) * 0.7 + Noise(float3(flat_.x * 6 + t * 3, 4, flat_.y * 9)) * 0.3;
                float thick = smoothstep(0.46, 0.80, bank) * smoothstep(0.02, 0.22, up) * smoothstep(1.0, 0.5, up);
                float sun = pow(saturate(dot(way, _WireSun.xyz) * 0.5 + 0.5), 4);
                c = lerp(c, lerp(half3(0.78, 0.88, 0.95), half3(1.35, 1.12, 0.86), sun), thick * 0.75);
                c += half3(4.0, 3.1, 2.0) * smoothstep(0.9990, 0.9996, dot(way, _WireSun.xyz)) * (1 - thick * 0.7);
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
