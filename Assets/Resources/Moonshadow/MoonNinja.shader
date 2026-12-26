// The ninja: one mesh, bent here by the bones of MoonBody.cs. Its paint's alpha says how shiny it is; past a half it is steel.
Shader "Moonshadow/Ninja"
{
    Properties
    {
        [NoScaleOffset] _Main ("Cloth", 2D) = "gray" {}
        [NoScaleOffset] _Bumps ("Bumps", 2D) = "bump" {}
        _Tint ("The player's colour", Vector) = (1, 1, 1, 1)
        _State ("Flash, shadow (0..1), poison, own body", Vector) = (0, 0, 0, -1)
    }

    CGINCLUDE
    #pragma target 3.5
    #define MOON_NINJA
    #include "Moon.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main, _Bumps;
    float4 _Tint, _State;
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

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 uv : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(MoonCorner v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                MoonBend(v);
                o.world = v.vertex.xyz;
                o.normal = v.normal;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.uv = float3(v.uv, v.weigh.y);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float4 tex = tex2D(_Main, i.uv.xy);
                float cloth = step(i.color.a, 0.12);
                float3 paint = MoonLinear(i.color.rgb);
                paint = lerp(paint, MoonLinear(_Tint.rgb) * 0.8, i.uv.z);
                paint *= lerp(1.0, MoonTex(tex.rgb) * 4.6, cloth * 0.85);
                paint = lerp(paint, float3(0.10, 0.22, 0.05), _State.z * 0.35);
                if (cloth > 0.5) n = MoonBumps(tex2D(_Bumps, i.uv.xy).xyz, i.world, n, i.uv.xy, 0.7);
                MoonMatter m;
                m.metal = step(0.51, i.color.a);
                m.smooth = m.metal > 0.5 ? saturate(i.color.a * 0.95) : i.color.a * 1.6;
                m.paint = paint * (1.0 - _State.y * 0.97);
                m.normal = n;
                m.ao = 0.9;
                float moon = SHADOW_ATTENUATION(i);
                float3 light = MoonLit(m, i.world, v, moon, (int)_State.w);
                // A thin line of sky along the edges, so that somebody in black can be told from the night behind them.
                float rim = pow(1.0 - saturate(dot(n, v)), 3.2);
                float3 sky = lerp(float3(0.085, 0.125, 0.21), MoonLinear(_Tint.rgb) * 0.24, 0.22);
                light += sky * rim * (0.6 + 0.9 * moon) * saturate(n.y * 0.5 + 0.7) * (1.0 - _State.y);
                light += float3(0.9, 0.85, 0.75) * _State.x * (0.05 + rim * 0.8);
                light += float3(0.13, 0.05, 0.28) * _State.y * rim * 1.6;
                return MoonEnd(light, i.world, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert(MoonCorner v)
            {
                v2f o;
                MoonBend(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
