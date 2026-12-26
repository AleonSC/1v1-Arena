// The lawn, blade by blade (FoamLook.Blades). Every blade is one triangle that is put together here, never thinner than a pixel, so that it doesn't glitter.
//   vertex = its foot. normal = which way it's wide (x, z) and how tall it is (y). uv = how far its tip leans
//   colour.rgb = paint. colour.a = which corner: 0 left, 0.5 right, 1 the tip
Shader "Arena/Foam Grass"
{
    CGINCLUDE
    #pragma target 3.0
    #include "Foam.cginc"
    #include "AutoLight.cginc"

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };

    float3 Corner(appdata v, out float up)
    {
        float3 at = mul(unity_ObjectToWorld, v.vertex).xyz, wide = float3(v.normal.x, 0, v.normal.z);
        up = step(0.75, v.color.a);
        float t = _FoamClock.x, gust = 0.5 + 0.5 * sin(at.x * 0.9 - t * 1.6 + 1.7 * sin(at.z * 0.7 + t * 0.4));
        float half_ = max(length(wide), 1e-5), least = distance(at, _WorldSpaceCameraPos) * 0.0011;
        wide *= max(half_, least) / half_;
        float2 lean = v.uv + float2(-0.030, 0.012) * gust * _FoamClock.y + 0.006 * sin(t * 5 + at.x * 31 + at.z * 47) * _FoamClock.y;
        return at + (v.color.a < 0.25 ? -wide : wide) * (1 - up) + float3(lean.x, v.normal.y, lean.y) * up;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half4 color : COLOR; SHADOW_COORDS(1) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float up;
                o.world = Corner(v, up);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.color = half4(Pick(v.color.rgb), up);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 view = normalize(_WorldSpaceCameraPos - i.world);
                half shadow = SHADOW_ATTENUATION(i), tip = i.color.a, against = saturate(dot(view, -SUN) * 0.5 + 0.5);
                half3 light = SUNNY * shadow * (0.62 + half3(0.9, 1.0, 0.3) * (0.75 * against * against)) + Air(half3(0, 1, 0)) * 0.8;
                return Out(Far(i.color.rgb * light * lerp(0.45, 1.25, tip), i.world), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } // it casts none, but the shadows on it are looked up by how far away it is
            CGPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            struct ShadowIn { V2F_SHADOW_CASTER; };
            ShadowIn ShadowVert(appdata v)
            {
                ShadowIn o;
                UNITY_INITIALIZE_OUTPUT(ShadowIn, o);
                float up;
                v.vertex = mul(unity_WorldToObject, float4(Corner(v, up), 1));
                v.normal = float3(0, 1, 0);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
