// The can and whatever flies about.
Shader "Arena/TinThing"
{
    Properties { _Own ("What its white parts look like; w: how much of that is glow", Vector) = (1, 1, 1, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            float4 _Own;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; o.normal = UnityObjectToWorldNormal(v.normal);
                o.paint = float4(Real(v.color.rgb * _Own.rgb), floor(v.color.a * 255 / 20 + 0.5));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float kind = floor(i.paint.w + 0.5);
                float3 c = kind == 4 ? i.paint.rgb * 1.6 : lerp(Lit(i.paint.rgb, normalize(i.normal), i.world, kind), i.paint.rgb * 1.5, _Own.w);
                return half4(Film(c), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
