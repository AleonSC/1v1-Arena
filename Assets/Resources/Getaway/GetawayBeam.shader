// The helicopter's lamp in the wet air: a cone from its glass (y 0) to the ground (y 1), one metre wide at both ends and stretched by _Shape.
Shader "Getaway/Beam"
{
    Properties
    {
        _Tint ("Colour, and how strong", Vector) = (0.8, 0.9, 1, 1)
        _From ("The lamp, and how wide it is", Vector) = (0, 10, 0, 0.2)
        _To ("The spot, and how wide", Vector) = (0, 0, 0, 5)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Front
        ZWrite Off
        ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            float4 _Tint, _From, _To;
            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 axis = normalize(_To.xyz - _From.xyz), a = normalize(cross(axis, float3(0.31, 0.11, 0.94))), b = cross(axis, a);
                o.world = lerp(_From.xyz, _To.xyz, v.vertex.y) + (a * v.vertex.x + b * v.vertex.z) * lerp(_From.w, _To.w, v.vertex.y);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Walks along the line of sight through the cone, from the far wall (this one) to the near one or the eye.
                float3 eye = _WorldSpaceCameraPos, way = eye - i.world, axis = _To.xyz - _From.xyz;
                float far = length(way), tall = length(axis);
                way /= far; axis /= tall;
                float sum = 0.0, stride = min(far, _To.w * 5.0) / 14.0;
                [loop] for (int k = 0; k < 14; k++)
                {
                    float3 p = i.world + way * (stride * (k + 0.5));
                    float along = dot(p - _From.xyz, axis), t = along / tall, wide = lerp(_From.w, _To.w, saturate(t));
                    float off = length(p - _From.xyz - axis * along) / max(wide, 0.05);
                    if (t < 0.0 || t > 1.0 || off > 1.0) continue;
                    sum += (1.0 - off * off) * (0.55 + 0.45 * Noise(p * 0.55 + float3(_GetTime.x * 0.7, 0.0, 0.0))) / (0.25 + t * 1.6) * stride;
                }
                // However long the way through it, it never gets brighter than this: whoever stands in it still has to see.
                float3 c = Pick(_Tint.rgb) * (_Tint.w * 0.24 * (1.0 - exp(-sum * 0.083)));
                return float4(GetOut(c, 1.0).rgb, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
