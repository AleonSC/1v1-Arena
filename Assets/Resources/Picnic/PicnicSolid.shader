// Everything solid in No Picnic: bugs, what gets in their way, lunch, the two children, trees.
//   the points' colour: red, green, blue, and whether it takes the colour of whoever it belongs to
//   TEXCOORD0: how much it swings, and when; -1 for a wing
Shader "Arena/Picnic Solid"
{
    Properties
    {
        _Team ("Whose colour, and how much", Vector) = (1, 1, 1, 0)
        _Walk ("How far it has walked", Float) = 0
    }
    CGINCLUDE
    #pragma target 3.5
    #include "Picnic.cginc"
    #include "PicnicSolid.cginc"
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : TEXCOORD2;
                float3 at : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.at = v.vertex.xyz;
                o.color = Hue(v);
                v.vertex.xyz = Limbs(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float lit = Lit(normalize(i.normal), i.world, SHADOW_ATTENUATION(i));
                return float4(Haze(Wash(Blotched(i.color, i.at), lit), i.world), 1.0);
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
            #pragma multi_compile_instancing
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                v.vertex.xyz = Limbs(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
