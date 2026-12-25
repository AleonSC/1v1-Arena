// Everything in the village that isn't paper or alive. Paint comes from the vertex colours (alpha: how open it is to all sides,
// baked in Blender), grain and bumps from textures.
Shader "Moonshadow/Solid"
{
    Properties
    {
        [NoScaleOffset] _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        [NoScaleOffset] _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (1 leaf, 2 lamp, 3 far off, 4 earth, 5 loose: no shade baked)", Vector) = (0.3, 0, 0, 0)
        _Glow ("Lamp: how strongly it burns", Float) = 1
        _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Moon.cginc"
    #include "AutoLight.cginc"

    sampler2D _Main, _Bumps;
    float4 _Look;
    float _Glow;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

    float3 MoonSway(float3 p, float3 normal)
    {
        if (_Look.z < 0.5 || _Look.z > 1.5) return p;
        float t = _MoonWay.w, h = saturate(p.y * 0.25) * _MoonMood.y;
        return p + float3(sin(t * 1.1 + p.x * 0.6 + p.z * 0.4) + 0.4 * sin(t * 2.7 + p.x * 2.1), 0.3 * sin(t * 1.7 + p.z), cos(t * 0.9 + p.z * 0.7)) * (0.035 * h);
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = MoonSway(mul(unity_ObjectToWorld, v.vertex).xyz, o.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.uv = v.uv;
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float3 paint = MoonLinear(i.color.rgb);
                if (_Look.z > 2.5 && _Look.z < 3.5) // hills and a castle, a long way off: only their shape
                {
                    float up = saturate(i.world.y * 0.012);
                    return float4(MoonOut(lerp(MoonSky(normalize(float3(-v.x, 0.03, -v.z))) * 0.9, paint * 0.22, 0.35 + 0.4 * up)), 1.0);
                }
                if (_Look.z > 1.5 && _Look.z < 2.5) // the paper of a lantern, brightest where the flame is
                {
                    float face = abs(dot(n, v));
                    float3 burns = MoonLampColor * float3(1.0, 1.25, 1.6) * (paint * (0.8 + 2.6 * face * face) * _Glow);
                    MoonMatter dead; dead.paint = paint * 0.6; dead.normal = n; dead.smooth = 0.0; dead.metal = 0.0; dead.ao = 0.7;
                    return MoonEnd(burns + MoonLit(dead, i.world, v, SHADOW_ATTENUATION(i), -1), i.world, 1.0);
                }
                float4 tex = tex2D(_Main, i.uv);
                // The textures are painted round mid grey, so that vertex colours come out as they were picked.
                paint *= MoonTex(tex.rgb) * 4.6;
                MoonMatter m;
                m.ao = _Look.z > 4.5 ? 0.85 : i.color.a;
                m.smooth = saturate(_Look.x * (0.55 + 0.9 * tex.a));
                m.metal = _Look.y;
                if (_Look.z > 0.5 && _Look.z < 1.5)
                {
                    // Leaves let the moon through.
                    if (facing < 0.0) n = -n;
                    float through = saturate(-dot(n, _MoonWay.xyz)) * 0.55;
                    m.normal = n; m.paint = min(paint, 0.85);
                    float moon = SHADOW_ATTENUATION(i);
                    return MoonEnd(MoonLit(m, i.world, v, moon, -1) + m.paint * MoonShineColor * (through * moon * m.ao), i.world, 1.0);
                }
                if (facing < 0.0) n = -n;
                n = MoonBumps(tex2D(_Bumps, i.uv).xyz, i.world, n, i.uv, 1.0);
                if (_Look.z > 3.5 && _Look.z < 4.5)
                {
                    // Trodden, and damp in places.
                    float damp = smoothstep(0.52, 0.75, MoonFbm(i.world.xz * 0.45));
                    paint *= (0.72 + 0.5 * MoonNoise(i.world.xz * 0.9)) * lerp(1.0, 0.62, damp);
                    m.smooth = lerp(m.smooth, 0.7, damp * 0.75);
                }
                m.paint = min(paint, 0.92);
                m.normal = n;
                return MoonEnd(MoonLit(m, i.world, v, SHADOW_ATTENUATION(i), -1), i.world, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                v.vertex = mul(unity_WorldToObject, float4(MoonSway(mul(unity_ObjectToWorld, v.vertex).xyz, v.normal), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
