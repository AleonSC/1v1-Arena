// The blankets of No Picnic: checks in cream and their owner's colour, a little faded.
Shader "Arena/Picnic Cloth"
{
    Properties { _Team ("Whose colour", Vector) = (1, 0, 0, 1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Picnic.cginc"
            #include "AutoLight.cginc"

            float4 _Team;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 at : TEXCOORD2; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                o.at = v.vertex.xz;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 k = step(0.5, frac(i.at / 0.46));
                float3 c = lerp(float3(0.97, 0.94, 0.85), _Team.rgb, (k.x + k.y) * 0.5);
                c = lerp(c, float3(0.95, 0.9, 0.8), 0.4 * Noise(i.at * 3.0));
                return float4(Haze(WashGround(c, Lit(normalize(i.normal), i.world, SHADOW_ATTENUATION(i))), i.world), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
