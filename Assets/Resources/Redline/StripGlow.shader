// Lamps, neon and whatever else shines by itself: one flat colour. They all blink a little with the beat.
Shader "Arena/StripGlow"
{
    Properties { _On ("How brightly", Float) = 1 }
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
                half3 c = Loud(v.color.rgb, 1.35);
                o.color = c / max(max(c.r, max(c.g, c.b)), 0.02);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal); if (dot(n, view) < 0) n = -n;
                half middle = Dots(i.pos.xy, saturate(dot(n, view) * 2.2 - 1.35 + 0.25 * _StripBeat.y));
                half3 c = lerp(i.color * 0.24 + half3(0.05, 0.04, 0.10), lerp(i.color, i.color * 0.35 + 0.65, middle), _On);
                return Print(lerp(Air(c, i.world), c, 0.6), Key(i.world, n) * step(_On, 0.4));
            }
            ENDCG
        }
    }
}
