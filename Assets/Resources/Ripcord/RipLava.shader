// The lava: hot along its cracks, dark where it has begun to set. Far off its pieces are drawn larger, or it would only be a shimmer.
// It has to be in the depth picture too: or what goes on below it would be drawn with lines right through it.
Shader "Arena/Ripcord Lava"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half3 Hot(float2 p, float size, float t)
            {
                p /= size;
                float s = 1.0 / size;
                float2 warp = 0.7 * float2(Noise(p / 2.1 + float2(11, t * 0.11)), Noise(p / 2.1 + float2(52, -t * 0.09)));
                float c = Cracks((p + warp + float2(t * 0.05, -t * 0.035)) / 2.9) * 2.9, w = 0.5 * Noise(p / 1.4 + float2(13 + t * 0.10, t * 0.07)), slope = fwidth(c) + 1e-3;
                half3 h = half3(1.0, 0.353, 0.078);
                h = lerp(half3(1.0, 0.655, 0.149), h, Over(c, 0.34 + 0.22 * w, slope));
                h = lerp(half3(1.0, 0.941, 0.627), h, Over(c, 0.13 + 0.10 * w, slope));
                h = lerp(h, half3(0.761, 0.165, 0.063), Over(c, 0.86 + 0.5 * w, slope));
                return lerp(h, half3(0.416, 0.082, 0.094), Over(c, 1.12 + 0.5 * w, slope));
            }

            half4 frag(v2f i) : SV_Target
            {
                float far = length(i.world - _WorldSpaceCameraPos) / 0.7727, level = log2(clamp(far / 30, 1, 24)), low = floor(level);
                float2 p = i.world.xz / 0.7727;
                float t = _RipTime.x;
                half3 c = Hot(p, exp2(low), t);
                c = lerp(c, Hot(p, exp2(low + 1), t), smoothstep(0.75, 1.0, level - low));
                c = lerp(c, half3(1.0, 0.45, 0.16), 0.75 * smoothstep(120, 700, far));
                return Out(c, 0.50 + 0.22 * saturate(9 / far));
            }
            ENDCG
        }
        UsePass "Arena/Ripcord Solid/SHADOW"
    }
    Fallback Off
}
