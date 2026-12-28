// The polished floor. The hall and everybody in it are drawn once more upside down below it, and it lets through as much of that as it
// would reflect.
Shader "Belt/Floor"
{
    CGINCLUDE
    #pragma target 3.0
    #include "Belt.cginc"
    #include "AutoLight.cginc"
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend One SrcAlpha, Zero One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half4 color : COLOR; SHADOW_COORDS(2) };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = v.uv; o.color = half4(Pick(v.color.rgb), 1);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                half3 v = normalize(_WorldSpaceCameraPos - i.world);
                half back = 0.16 + 0.72 * pow(1 - saturate(v.y), 3.5);
                // Poured in big fields, with a thin line between them
                float2 f = abs(frac(i.world.xz / 3.0 + 0.5) - 0.5) * 3.0, w = fwidth(i.world.xz);
                half gap = max(smoothstep(0.004 + w.x, 0.002, f.x), smoothstep(0.004 + w.y, 0.002, f.y));
                back *= 1 - 0.7 * gap; back *= 0.92 + 0.16 * Noise(i.world * 1.3);
                half3 fall = Bright(tex2D(_BeltLight, i.uv).rgb) * lerp(0.62, 1, shade) * _BeltClock.y;
                half3 c = i.color.rgb * (1 - 0.35 * gap) * fall * (1 - back * 0.9);
                return half4(Out(c, 1).rgb, back);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            struct v2s { V2F_SHADOW_CASTER; };
            v2s vertShadow (appdata v) { v2s o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
