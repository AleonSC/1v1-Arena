// The sky of either place, painted from the horizon up. What is drawn is a box round the camera.
Shader "Arena/Ripcord Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(appdata_base v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.vertex.xyz * 40, 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                float e = d.y;
                half3 c;
                if (_RipTime.w < 0.5)
                {
                    c = lerp(half3(0.984, 0.925, 0.796), half3(0.663, 0.863, 0.949), smoothstep(-0.03, 0.10, e));
                    c = lerp(c, half3(0.290, 0.659, 0.910), smoothstep(0.06, 0.30, e));
                    c = lerp(c, half3(0.122, 0.435, 0.816), smoothstep(0.25, 0.62, e));
                }
                else
                {
                    c = lerp(half3(1.0, 0.541, 0.235), half3(0.847, 0.251, 0.235), smoothstep(-0.01, 0.07, e));
                    c = lerp(c, half3(0.478, 0.145, 0.376), smoothstep(0.05, 0.17, e));
                    c = lerp(c, half3(0.173, 0.102, 0.306), smoothstep(0.14, 0.33, e));
                    c = lerp(c, half3(0.071, 0.051, 0.173), smoothstep(0.30, 0.60, e));
                    // Stars, the more of them the higher up.
                    float2 at = float2(atan2(d.x, d.z), asin(clamp(d.y, -1, 1))) * 26, cell = floor(at);
                    float2 off = frac(at) - 0.2 - 0.6 * Hash2(cell + 3);
                    float size = 0.018 + 0.05 * pow(Hash(cell + 9), 5), there = step(Hash(cell + 31), 0.75 * smoothstep(0.12, 0.45, e));
                    c = Screen(c, half3(0.8, 0.75, 1.0) * (there * (1 - Over(length(off), size, fwidth(at.y))) * (0.75 + 0.25 * sin(_RipTime.x * 1.7 + cell.x * 3))));
                }
                return Out(c, 0);
            }
            ENDCG
        }
    }
    Fallback Off
}
