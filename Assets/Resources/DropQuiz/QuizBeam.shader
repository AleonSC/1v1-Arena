// The light of a spotlight, in the air.
//   uv.y = 0 at the lamp, 1 at the far end
Shader "Arena/Quiz Beam"
{
    Properties { _Tint ("Colour", Color) = (1, 1, 1, 1) }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiz.cginc"

            half4 _Tint;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half along : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.along = v.uv.y;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                half dust = 0.85 + 0.15 * sin(i.world.x * 7 + i.world.y * 5 + _Time.y * 0.8);
                half k = facing * facing * (1 - i.along) * (0.25 + 0.75 * exp(-i.along * 3)) * dust * _Tint.a;
                return Out(Lin(_Tint.rgb) * k, 0);
            }
            ENDCG
        }
    }
}
