// Blades and launchers. A vertex colour is the paint; its alpha says how much of the player's colour goes over it (see
// Art/Ripcord/base.py).
Shader "Arena/Ripcord Solid"
{
    Properties
    {
        _Tint ("The player's colour. Alpha: how brightly what glows does", Color) = (1, 1, 1, 1)
        _Look ("Smooth, metal, how much it glows", Vector) = (0.6, 0, 0, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
        _Edge ("Light from behind", Color) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Rip.cginc"
            #include "UnityLightingCommon.cginc"
            #include "AutoLight.cginc"

            half4 _Tint, _Flash, _Edge;
            float4 _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; UNITY_SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                UNITY_TRANSFER_SHADOW(o, float2(0, 0))
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 base = i.color.rgb * lerp(half3(1, 1, 1), Eye(_Tint.rgb), i.color.a);
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                half lit = Lit(saturate(dot(n, _WorldSpaceLightPos0.xyz)) * shadow);
                half3 c = Toned(base, lit, 1);
                // Metal: a hard bright band where it mirrors the sky, a dark one below that.
                float3 r = reflect(-view, n);
                half band = smoothstep(0.52, 0.55, r.y) * (1 - smoothstep(0.78, 0.81, r.y)), low = 1 - smoothstep(-0.12, -0.08, r.y);
                c = lerp(c, c * 0.72, low * _Look.y);
                c = lerp(c, Screen(c, half3(0.75, 0.80, 0.90)), band * (0.22 + 0.55 * _Look.y) * (0.45 + 0.55 * lit));
                half spark = smoothstep(0.955 - 0.05 * _Look.x, 0.965 - 0.05 * _Look.x, dot(n, normalize(_WorldSpaceLightPos0.xyz + view))) * lit;
                c = lerp(c, half3(1, 1, 0.97), spark * saturate(0.25 + _Look.x * 0.75));
                c = Lamps(c, base, i.world, n);
                half shines = saturate(_Look.z * 10);
                c = lerp(c, lerp(base, half3(1, 1, 1), saturate(0.35 * _Tint.a * smoothstep(0.35, 0.40, dot(n, view)))), shines);
                half away = 1 - saturate(dot(n, view));
                c = lerp(c, Screen(c, Eye(_Edge.rgb)), smoothstep(0.55, 0.60, away) * saturate(_Edge.a));
                c = lerp(c, lerp(Eye(_Flash.rgb), half3(1, 1, 1), 0.5), step(0.02, _Flash.a) * saturate(_Flash.a * (0.6 + 0.6 * away)));
                return Out(c, shines > 0.5 && _Tint.a > 0.6 ? KSHINE : KBLADE);
            }
            ENDCG
        }

        Pass
        {
            Name "SHADOW"
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
