// What lies flat on something: shadows under feet, blood, bullet holes. uv: -1 to 1 across; uv1: x what it is, y a number of its own.
Shader "Arena/HushMark"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-40" }
        Pass
        {
            Cull Off ZWrite Off Offset -2, -2 Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hushed.cginc"
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; float3 world : TEXCOORD1; };
            v2f vert (float4 vertex : POSITION, float2 uv : TEXCOORD0, float2 uv1 : TEXCOORD1, half4 color : COLOR)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = float4(uv, uv1); o.color = color;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy), a = atan2(i.uv.y, i.uv.x), own = i.uv.w * 6.2832;
                if (i.uv.z < 0.5) { half k = saturate(1 - r); return half4(0, 0, 0, k * k * (3 - 2 * k) * i.color.a); }
                float3 light = _HushMood.y > 0.5 ? _HushMood.z * 0.9 + 0.05 : AirLight(i.world, half3(0, 1, 0), float4(0, 1, 0, 1));
                if (i.uv.z < 1.5) // blood: a blot, and a shine on it
                {
                    float edge = 0.6 + 0.08 * sin(a * 2 + own) + 0.045 * sin(a * 5 + own * 2.3) + 0.02 * sin(a * 11 + own * 4.1);
                    float in_ = smoothstep(edge, edge - 0.08, r);
                    for (int k = 1; k < 5; k++) // and a few drops that went further
                    {
                        float b = own * (k * 1.7 + 0.6), far = 0.7 + 0.2 * frac(own * k * 0.37);
                        float small = 0.03 + 0.05 * frac(own * k * 0.71);
                        in_ = max(in_, smoothstep(small, small * 0.6, length(i.uv.xy - float2(cos(b), sin(b)) * far)));
                    }
                    in_ *= i.color.a;
                    half3 c = Pick(half3(0.42, 0.02, 0.03)) * light + light * 0.05 * smoothstep(0.3, 0.05, length(i.uv.xy - float2(-0.2, 0.25)));
                    c = Night(c, Bright(light), distance(_WorldSpaceCameraPos, i.world), Gloom(), 0);
                    return half4(Out(c, 1).rgb * in_, in_);
                }
                // A hole in a tile: dark in the middle, chipped round it.
                float chip = 0.55 + 0.2 * sin(a * 5 + own) + 0.12 * sin(a * 9 + own * 3);
                half hole = smoothstep(0.26, 0.2, r), rim = smoothstep(chip, chip - 0.08, r);
                half3 c = lerp(Pick(half3(0.62, 0.6, 0.56)) * light, 0.004, hole);
                c = Night(c, Bright(light), distance(_WorldSpaceCameraPos, i.world), Gloom(), 0);
                return half4(Out(c, 1).rgb * rim, rim) * i.color.a;
            }
            ENDCG
        }
    }
}
