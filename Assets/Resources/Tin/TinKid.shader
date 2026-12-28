// Red and Blue.
Shader "Arena/TinKid"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 limb : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o; float3 at = v.vertex.xyz, n = v.normal;
                Bend(at, n, v.uv, v.limb);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz; o.normal = UnityObjectToWorldNormal(n);
                o.paint = float4(Real(v.color.rgb), floor(v.color.a * 255 / 20 + 0.5));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal);
                return half4(Film(Lit(i.paint.rgb, n, i.world, floor(i.paint.w + 0.5))), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
