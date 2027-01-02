// The can, the camcorders and whatever flies about, out of clay.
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
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float3 clay : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                float large = length(float3(unity_ObjectToWorld[0].x, unity_ObjectToWorld[1].x, unity_ObjectToWorld[2].x)); // whatever size it was made at
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; o.normal = UnityObjectToWorldNormal(v.normal);
                o.paint = float4(Real(v.color.rgb * _Own.rgb), floor(v.color.a * 255 / 20 + 0.5)); o.clay = v.vertex.xyz * large * 1.7 + (Touched() - 0.5) * 0.04;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float kind = floor(i.paint.w + 0.5), lump, high = Lumps(i.clay, Grain(i.world), lump); float3 n = Dented(normalize(i.normal), i.world, high, 0.80);
                float3 c = lerp(Lit(i.paint.rgb, n, i.world, kind, lump), i.paint.rgb * (0.9 + 0.5 * dot(n, normalize(_WorldSpaceCameraPos - i.world))), max(_Own.w, kind == 4 ? 0.6 : 0));
                return half4(Film(c), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
