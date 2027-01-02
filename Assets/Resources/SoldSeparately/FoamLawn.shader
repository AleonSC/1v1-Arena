// The ground under the grass, and all the lawns beyond the fence.
Shader "Arena/Foam Lawn"
{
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
                float2 p = i.world.xz;
                float2 out_ = max(abs(p) - float2(4.65, 6.45), 0);
                half yard = step(out_.x + out_.y, 0), fuzz = Noise(p * 90) * 0.5 + Noise(p * 23) * 0.5, blotch = Noise(p * 0.8);
                half3 c = lerp(half3(0.070, 0.180, 0.020), half3(0.125, 0.265, 0.034), Stripe(p.x)) * lerp(1.1, 0.78, yard);
                c *= (0.55 + 0.75 * fuzz) * (0.85 + 0.3 * blotch);
                // Where people stand and run all summer it wears thin
                float2 mat = abs(float2(p.x, abs(p.y) - 3.1)) - float2(1.625, 1.05);
                c = lerp(c, half3(0.17, 0.13, 0.055), yard * 0.45 * smoothstep(0.35, 0.0, max(mat.x, mat.y)) * smoothstep(0.35, 0.75, fuzz + 0.3 * blotch));
                half3 light = SUNNY * (0.62 * SHADOW_ATTENUATION(i)) + Air(half3(0, 1, 0)) * 0.7;
                return Out(Far(c * light, i.world), 1);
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
