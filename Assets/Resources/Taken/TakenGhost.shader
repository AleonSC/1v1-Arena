// What the alien's heat pulse leaves behind for a moment: somebody's warmth, through walls and all.
Shader "Taken/Ghost"
{
    Properties { _Color ("Colour, and in w how strong", Vector) = (1, 0.4, 0.2, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off ZTest Always
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Taken.cginc"

            float4 _Color;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float rim = 1.0 - abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                float line_ = 0.75 + 0.25 * sin(i.world.y * 90.0 + _TakenMoon.w * 12.0);
                return float4(TakenOut(Pick(_Color.rgb) * (_Color.w * line_ * (0.10 + 1.5 * rim * rim)), 0.0).rgb, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
