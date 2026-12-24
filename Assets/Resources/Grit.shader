// Lit surface for the sculpted models (see Model.cs): one material that can look like cloth, skin, rust, wet
// asphalt and so on, chosen per vertex, with all the detail made from one small noise texture.
//   colour.rgb = paint, colour.a = how much of the model's tint it takes
//   uv.x = Surface (see Sculpt.cs), uv.y = extra glow (or, for grass, how far it sways)
// _Fx: x = hit flash, y = how far it has rotted away, z = how bloody, w = shifts the noise so copies differ.
Shader "Arena/Grit"
{
    Properties
    {
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _Fx ("Flash, rot, blood, seed", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragBase
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define GRIT_LIT
            #include "Grit.cginc"
            half4 fragBase (v2f i) : SV_Target { return Shade(i, true); }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment fragAdd
            #pragma multi_compile_fwdadd_fullshadows
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #define GRIT_LIT
            #include "Grit.cginc"
            half4 fragAdd (v2f i) : SV_Target { return Shade(i, false); }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "Grit.cginc"

            struct v2s
            {
                V2F_SHADOW_CASTER;
                float3 local : TEXCOORD1;
                half3 localNormal : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2s vertShadow (appdata v)
            {
                v2s o;
                UNITY_INITIALIZE_OUTPUT(v2s, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.local = Metres(v.vertex.xyz) + UNITY_ACCESS_INSTANCED_PROP(Props, _Fx).w * float3(7.3, 3.1, 5.7);
                o.localNormal = v.normal;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                Rot(i.local, normalize(i.localNormal), UNITY_ACCESS_INSTANCED_PROP(Props, _Fx).y);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
