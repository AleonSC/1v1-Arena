// Everything in the yard that isn't a plant or water: the house, the fence, the toys, the blaster, the darts.
//   colour.rgb = paint
//   colour.a   = how much of the sky it sees
Shader "Arena/Foam Solid"
{
    Properties
    {
        _Paint ("Colour on top of its own", Color) = (1, 1, 1, 1)
        _Look ("Smoothness, how much of it is metal, shines by itself", Vector) = (0.25, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Foam.cginc"
    #include "AutoLight.cginc"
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

            half4 _Paint, _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 paint = i.color.rgb * Lin(_Paint.rgb), n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half open = saturate(i.color.a), smooth = _Look.x, facing = saturate(dot(n, view)), shadow = SHADOW_ATTENUATION(i);
                half3 light = SUNNY * (saturate(dot(n, SUN)) * shadow) + Air(n) * (open * (0.3 + 0.7 * open));
                half3 c = paint * light * (1 - _Look.y * 0.6);
                half3 r = reflect(-view, n), spec = lerp(half3(0.04, 0.04, 0.04), paint, _Look.y);
                half edge = pow(1 - facing, 5), sheen = smooth * smooth;
                c += Around(r) * lerp(spec, max(smooth, spec), edge * 0.8) * (sheen * open);
                c += SUNNY * spec * (pow(saturate(dot(r, SUN)), 5 + 420 * sheen * smooth) * smooth * (1 + 14 * sheen) * shadow * saturate(dot(n, SUN) * 6));
                c = lerp(c, paint * 1.5, _Look.z);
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
