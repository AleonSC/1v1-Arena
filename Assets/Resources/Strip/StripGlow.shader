// Lamps, neon and whatever else shines by itself. Alpha says how brightly.
Shader "Arena/StripGlow"
{
    Properties { _On ("How brightly, on top of that", Float) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            float _On;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 color : TEXCOORD1; half3 normal : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = Pick(v.color.rgb) * (v.color.a * 14);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half face = abs(dot(normalize(i.normal), view));
                // Off, there's still glass to see.
                half3 c = i.color * _On * (0.55 + 0.45 * face) + Pick(half3(0.16, 0.16, 0.18)) * LitAt(i.world.xz, 3) * saturate(1 - _On) + Sky(reflect(-view, normalize(i.normal))) * 0.12 * saturate(1 - _On);
                return Out(Calm(Air(c, i.world)), 1);
            }
            ENDCG
        }
    }
}
