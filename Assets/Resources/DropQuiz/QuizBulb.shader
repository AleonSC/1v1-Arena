// Light bulbs, neon and lit letters.
//   colour.rgb = the light
//   colour.a   = where a bulb is on its string, twelve to a turn. 0: no bulb, but something that is simply on
Shader "Arena/Quiz Bulb"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiz.cginc"

            float4 _QuizChase; // how far the light has run along the strings, how dark the others are, all at once, how brightly

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                float n = round((v.color.a - 0.02) * 12), at = frac((n - _QuizChase.x) / 3);
                float on = v.color.a < 0.01 ? _QuizHouse.a : max(lerp(_QuizChase.y, 1, smoothstep(0.62, 0.95, 1 - abs(at - 0.5) * 0.9 + (at > 0.66 ? 0 : -0.35))), _QuizChase.z) * _QuizChase.w;
                o.color = half4(Pick(v.color.rgb), on);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                half3 c = i.color.rgb * i.color.a * (0.85 + 0.9 * facing * facing) + 0.55 * pow(facing, 6) * i.color.a;
                return Out(c + i.color.rgb * 0.04, 1);
            }
            ENDCG
        }
    }
}
