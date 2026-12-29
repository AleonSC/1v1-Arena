// What the alien's heat pulse leaves behind for a moment: somebody's warmth, through walls and all. Strokes, with a hard edge.
Shader "Taken/Ghost"
{
    Properties { _Color ("Colour, and in w how strong", Vector) = (1, 0.4, 0.2, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha, Zero One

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
                float edge = 1.0 - abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world))), much = saturate(_Color.w * 1.8);
                float rim = Crisp(edge, 0.62), stroke = Strokes(i.world.y + 0.12 * _TakenMoon.w, 0.45 * much, 9.0);
                float3 c = lerp(Ink(0, 4, 2), Ink(0, 1, 3), rim);
                return TakenOut(c, saturate(max(stroke * 0.85, rim * 0.9)) * step(0.04, much) * lerp(0.5, 1.0, much));
            }
            ENDCG
        }
    }
    Fallback Off
}
