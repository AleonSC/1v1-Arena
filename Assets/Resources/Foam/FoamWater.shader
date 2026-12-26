// The water in the paddling pool: a pale blue bottom with the sun dancing on it, and the sky on top.
Shader "Arena/Foam Water"
{
    CGINCLUDE
    #pragma target 3.0
    #include "Foam.cginc"
    #include "AutoLight.cginc"

    float Wave(float2 p, float t) { return sin(p.x * 11 + t * 2.3 + sin(p.y * 7 - t)) + sin(p.y * 13 - t * 1.9 + sin(p.x * 9 + t * 1.3)) + 0.6 * sin((p.x + p.y) * 21 + t * 3.1); }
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

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; SHADOW_COORDS(1) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _FoamClock.x;
                float2 p = i.world.xz;
                float h = Wave(p, t), dx = Wave(p + float2(0.01, 0), t) - h, dy = Wave(p + float2(0, 0.01), t) - h;
                half3 n = normalize(half3(-dx * 0.55, 1, -dy * 0.55)), view = normalize(_WorldSpaceCameraPos - i.world), r = reflect(-view, n);
                half shadow = SHADOW_ATTENUATION(i), net = pow(saturate(1 - abs(sin(p.x * 9 + 1.8 * sin(p.y * 6 + t)) + sin(p.y * 10 + 1.6 * sin(p.x * 7 - t * 1.2))) * 0.8), 3);
                half3 c = half3(0.10, 0.46, 0.68) * (SUNNY * (0.8 * shadow) + Air(half3(0, 1, 0))) + half3(0.55, 0.75, 0.70) * net * shadow * 0.7;
                half edge = 0.03 + 0.97 * pow(1 - saturate(dot(n, view)), 5);
                c = lerp(c, Around(half3(r.x, abs(r.y), r.z)), edge) + SUNNY * (6 * pow(saturate(dot(r, SUN)), 260) * shadow);
                return Out(Far(c, i.world), 1);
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
            struct ShadowIn { V2F_SHADOW_CASTER; };
            ShadowIn ShadowVert(appdata_base v) { ShadowIn o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            half4 ShadowFrag(ShadowIn i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
