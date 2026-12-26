// Trees and bushes: loose leaves round a few balls. The sun shines through them, and the wind moves them.
//   colour.rgb = paint
//   colour.a   = how far it swings. 0: one of the balls in the middle, where it's dark
//   normal     = that of the ball it sits on
Shader "Arena/Foam Leaf"
{
    CGINCLUDE
    #pragma target 3.0
    #include "Foam.cginc"
    #include "AutoLight.cginc"

    float4 Blown(float4 vertex, float much)
    {
        float4 at = mul(unity_ObjectToWorld, vertex);
        float t = _FoamClock.x;
        at.xyz += float3(sin(t * 2.1 + at.x * 3.1 + at.y * 4.3), 0.6 * sin(t * 2.7 + at.z * 5.1), sin(t * 1.7 + at.z * 3.7 + at.y * 2.9)) * (0.030 * much * _FoamClock.y);
        return at;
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

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 at = Blown(v.vertex, v.color.a);
                o.world = at.xyz;
                o.pos = mul(UNITY_MATRIX_VP, at);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half shadow = SHADOW_ATTENUATION(i), inside = saturate(i.color.a * 6);
                half through = saturate(0.55 - 0.45 * dot(n, SUN)) * (0.35 + 0.65 * pow(saturate(dot(view, -SUN) * 0.5 + 0.5), 2));
                half3 light = SUNNY * (saturate(dot(n, SUN) * 0.8 + 0.2) * (0.25 + 0.75 * shadow)) + SUNNY * half3(0.9, 1.1, 0.35) * through * (0.35 + 0.65 * shadow) + Air(n) * 0.75;
                return Out(Far(i.color.rgb * light * lerp(0.42, 1, inside), i.world), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_shadowcaster
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct ShadowIn { V2F_SHADOW_CASTER; };
            ShadowIn ShadowVert(appdata v)
            {
                ShadowIn o;
                UNITY_INITIALIZE_OUTPUT(ShadowIn, o);
                v.vertex = mul(unity_WorldToObject, Blown(v.vertex, v.color.a));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
