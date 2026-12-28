// Red and Blue, out of clay.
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
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float3 clay : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o; float3 at = v.vertex.xyz, n = v.normal, t = Touched();
                float3 clay = Piece(at, v.uv, v.limb);
                // A thumb a bit deeper here, a bit less there; faces are left alone, or they'd twitch
                if (v.uv.y < 0.5) at += n * (Noise3(clay * 7 + t * 9) - 0.5) * 0.013;
                Bend(at, n, v.uv, v.limb);
                o.world = mul(unity_ObjectToWorld, float4(at, 1)).xyz; o.normal = UnityObjectToWorldNormal(n);
                o.paint = float4(Real(v.color.rgb), floor(v.color.a * 255 / 20 + 0.5)); o.clay = clay + (t - 0.5) * 0.035;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float lump, high = Lumps(i.clay * 1.25, Grain(i.world), lump); float3 n = Dented(normalize(i.normal), i.world, high, 0.85);
                return half4(Film(Lit(i.paint.rgb, n, i.world, floor(i.paint.w + 0.5), lump)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
