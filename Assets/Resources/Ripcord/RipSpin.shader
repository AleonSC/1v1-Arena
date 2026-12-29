// A blade spinning too fast to see: the shell its teeth sweep over, in what its colours come to, with streaks drawn round it.
// export.py works both out: a vertex colour is the paint as in RipSolid, uv.x how much of the way round there is something at that
// spot, uv.y how far out it is.
Shader "Arena/Ripcord Spin"
{
    Properties
    {
        _Tint ("The player's colour", Color) = (1, 1, 1, 1)
        _Spin ("How fast it looks 0..1, where the streaks are, how many", Vector) = (1, 0, 6, 1)
        _Edge ("Light round the rim", Color) = (0, 0, 0, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
    }
    CGINCLUDE
    #include "Rip.cginc"
    float4 _Spin;
    // Only what a brush would leave of it: a streak behind every tooth, long at the rim and gone near the middle, so that the blade
    // itself is seen between them. As it slows down they get shorter, and then there are none.
    float There(float full, float out_, float turn)
    {
        float streak = 0.5 + 0.5 * sin(turn * _Spin.z + out_ * 5 - _Spin.y);
        return min(full - 0.08, streak - lerp(1.02, lerp(0.90, 0.40, smoothstep(0.35, 0.95, out_)), _Spin.x));
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityLightingCommon.cginc"
            #include "AutoLight.cginc"

            half4 _Tint, _Edge, _Flash;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 local : TEXCOORD2; half4 color : COLOR; UNITY_SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.local = float4(v.vertex.xy, v.uv);
                o.color = v.color;
                UNITY_TRANSFER_SHADOW(o, float2(0, 0))
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float turn = atan2(i.local.y, i.local.x), out_ = i.local.w;
                clip(There(i.local.z, out_, turn));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 base = i.color.rgb * lerp(half3(1, 1, 1), Eye(_Tint.rgb), i.color.a);
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                half lit = Lit(saturate(dot(n, _WorldSpaceLightPos0.xyz)) * shadow);
                float w = fwidth(out_) + 0.02, a = sin(turn * _Spin.z + out_ * 5 - _Spin.y), b = sin(turn * (_Spin.z * 2 + 1) - out_ * 9 - _Spin.y * 1.3);
                half3 c = Toned(base, lit, 1);
                c = lerp(c, Screen(c, half3(0.34, 0.36, 0.42)), smoothstep(0.55, 0.62, a) * smoothstep(0.30 - w, 0.30 + w, out_));
                c = lerp(c, c * 0.74, smoothstep(0.62, 0.70, b) * smoothstep(0.45 - w, 0.45 + w, out_));
                c = lerp(c, half3(1, 1, 0.98), smoothstep(0.90, 0.93, a) * smoothstep(0.84 - w, 0.84 + w, out_) * (0.35 + 0.65 * lit));
                c = Lamps(c, base, i.world, n);
                half rim = smoothstep(0.88 - w, 0.88 + w, out_);
                c = lerp(c, lerp(Eye(_Edge.rgb), half3(1, 1, 1), 0.25 * step(0.2, a)), rim * saturate(_Edge.a));
                c = lerp(c, lerp(Eye(_Flash.rgb), half3(1, 1, 1), 0.6), saturate(_Flash.a * 0.9));
                return Out(c, KBLADE);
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
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { V2F_SHADOW_CASTER; float4 local : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) o.local = float4(v.vertex.xy, v.uv); return o; }
            float4 frag(v2f i) : SV_Target
            {
                clip(There(i.local.z, i.local.w, atan2(i.local.y, i.local.x)));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
