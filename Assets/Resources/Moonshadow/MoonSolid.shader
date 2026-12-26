// Everything in the village that isn't paper or alive. Paint comes from the vertex colours (alpha: how open it is to all sides,
// baked in Blender), the grain from textures of 64 by 64 dots.
Shader "Moonshadow/Solid"
{
    Properties
    {
        [NoScaleOffset] _Main ("Texture; alpha: holes, in leaves and lattice", 2D) = "gray" {}
        _Look ("Shine, unused, kind (1 leaf, 2 lamp, 3 far off, 5 loose: no shade baked, 6 lattice)", Vector) = (0, 0, 0, 0)
        _Glow ("Lamp: how strongly it burns", Float) = 1
        _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Moon.cginc"
    #include "AutoLight.cginc"

    sampler2D _Main;
    float4 _Look;
    float _Glow;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };

    bool Kind(float k) { return abs(_Look.z - k) < 0.5; }

    float3 MoonSway(float3 p)
    {
        if (!Kind(1.0)) return p;
        float t = _MoonWay.w, h = saturate(p.y * 0.25) * _MoonMood.y;
        return p + float3(sin(t * 1.1 + p.x * 0.6 + p.z * 0.4) + 0.4 * sin(t * 2.7 + p.x * 2.1), 0.3 * sin(t * 1.7 + p.z), cos(t * 0.9 + p.z * 0.7)) * (0.045 * h);
    }

    /// Leaves and bars are holes with something in between.
    void Holes(float a) { if (Kind(1.0) || Kind(6.0)) clip(a - 0.5); }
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

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 uv : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = MoonSway(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                // Not the fields beyond the walls: such large ones would tip up out of the ground.
                if (!Kind(3.0)) o.pos = MoonSnap(o.pos);
                o.uv = MoonFlat(v.uv, o.pos);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float3 paint = MoonLinear(i.color.rgb);
                if (Kind(3.0)) // hills and a castle, a long way off: only their shape
                    return float4(MoonOut(lerp(MoonNight, paint, 0.45 + 0.35 * saturate(i.world.y * 0.012))), 1.0);
                float4 tex = MoonDots(_Main, MoonUv(i.uv));
                Holes(tex.a);
                // The textures are painted round mid grey, so that vertex colours come out as they were picked.
                paint *= MoonTex(tex.rgb) * 4.6;
                MoonMatter m;
                m.paint = min(paint, 0.92);
                m.shine = _Look.x;
                m.ao = Kind(5.0) ? 0.85 : 0.35 + 0.65 * i.color.a;
                float moon = SHADOW_ATTENUATION(i);
                if (Kind(2.0)) // the paper of a lantern, brightest where the flame is
                {
                    float face = abs(dot(n, v));
                    m.normal = n; m.paint *= 0.6; m.ao = 0.7;
                    return MoonEnd(MoonLampColor * float3(1.0, 1.25, 1.6) * (paint * (0.8 + 2.4 * face * face) * _Glow) + MoonLit(m, i.world, v, moon, -1), i.world, 1.0);
                }
                if (facing < 0.0) n = -n;
                // A sheet of leaves stands for a whole crown of them, which mostly looks up.
                if (Kind(1.0)) { n = normalize(n * 0.35 + float3(0.0, 1.0, 0.0)); moon = 0.35 + 0.65 * moon; }
                m.normal = n;
                return MoonEnd(MoonLit(m, i.world, v, moon, -1), i.world, 1.0);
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

            struct v2f { V2F_SHADOW_CASTER; float3 uv : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                v.vertex = mul(unity_WorldToObject, float4(MoonSway(mul(unity_ObjectToWorld, v.vertex).xyz), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                if (!Kind(3.0)) o.pos = MoonSnap(o.pos);
                o.uv = MoonFlat(v.uv, o.pos);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                Holes(MoonDots(_Main, MoonUv(i.uv)).a);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
