// Whoever plays, up on their ledge: what they wear in the living room (Den.shader has the same properties), drawn in two tones. _Part
// says what sort of thing it is: where two of those meet, RipPage.shader draws a line.
Shader "Arena/Ripcord Kid"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Look ("See Den.shader", Vector) = (0.5, 0, 0, 0)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Trim ("Second tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Cell ("Texture size and place", Vector) = (1, 1, 0, 0)
        _Part ("What the picture's alpha is", Float) = 0.3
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

            sampler2D _Main;
            half4 _Look, _Tint, _Trim, _Glow;
            float4 _Cell;
            float _Part;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 color : COLOR; UNITY_SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv * _Cell.xy + _Cell.zw;
                o.color = v.color;
                UNITY_TRANSFER_SHADOW(o, float2(0, 0))
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                // Coarser than the texture is: a drawing has no weave.
                half4 tex = _Look.z > 0.5 ? tex2Dbias(_Main, float4(i.uv, 0, 0)) : tex2Dbias(_Main, float4(i.uv, 0, 3));
                half a = i.color.a;
                half3 tint = a > 0.25 ? lerp(Eye(_Trim.rgb), Eye(_Tint.rgb), saturate(a * 2 - 1)) : half3(1, 1, 1), base, pic = Eye(tex.rgb);
                if (_Look.w > 2.5 && _Look.w < 3.5) clip(tex.a - 0.5);
                if (_Look.z > 1.5) base = a > 0.75 ? lerp(Eye(_Tint.rgb), Eye(_Trim.rgb), smoothstep(0.35, 0.65, tex.r)) : tint * i.color.rgb;
                else base = tint * i.color.rgb * (_Look.z > 0.5 ? pic : lerp(half3(1, 1, 1), pic * 2, 0.35));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                half lit = Lit((dot(n, _WorldSpaceLightPos0.xyz) * 0.85 + 0.15) * shadow);
                half3 c = Toned(base, lit, 1);
                half gloss = smoothstep(0.955, 0.965, dot(n, normalize(_WorldSpaceLightPos0.xyz + view))) * lit * smoothstep(0.35, 0.6, _Look.x);
                c = lerp(c, half3(1, 1, 0.98), gloss * 0.7);
                c = Rim(Lamps(c, base, i.world, n), n, view);
                if (_Look.w > 0.5 && _Look.w < 1.5) c = lerp(base, half3(1, 1, 1), 0.25);
                c = Screen(c, Eye(_Glow.rgb));
                return Out(c, _Part);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            sampler2D _Main;
            half4 _Look;
            float4 _Cell;
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.uv = v.texcoord.xy * _Cell.xy + _Cell.zw; return o; }
            float4 frag(v2f i) : SV_Target
            {
                if (_Look.w > 2.5 && _Look.w < 3.5) clip(tex2D(_Main, i.uv).a - 0.5);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
