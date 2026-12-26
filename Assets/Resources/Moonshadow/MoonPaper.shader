// The paper of the sliding doors, with its laths painted on. Whatever light falls on its back comes through, and so does every
// shadow in it. Cuts and holes are really cut out of it, dot by dot: their places are given in metres, across from its middle and
// up from its foot.
Shader "Moonshadow/Paper"
{
    Properties
    {
        [NoScaleOffset] _Main ("Two doors side by side; alpha: 0 for a lath", 2D) = "white" {}
        _Fold ("Loose: moves in the wind", Float) = 0
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Moon.cginc"
    #include "AutoLight.cginc"

    float4 _Rips[6]; // where, how long, and which way it runs (degrees); a hole has 1000 added
    float _Fold;
    sampler2D _Main;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };

    float3 Flap(float3 p, float3 normal, float2 uv)
    {
        return _Fold > 0.0 ? p + normal * (_Fold * sin(_MoonWay.w * 2.3 + p.y * 5.0 + p.x * 3.0) * (0.45 - abs(uv.x))) : p;
    }

    /// How far a spot is from the nearest cut's edge, in metres; less than nothing inside it.
    float Rips(float2 p)
    {
        float edge = 9.0;
        p = (floor(p * 32.0) + 0.5) / 32.0; // the dots of its texture
        for (int i = 0; i < 6; i++)
        {
            float4 r = _Rips[i];
            if (r.z <= 0.0) continue;
            bool hole = r.w > 500.0;
            float s, c;
            sincos(radians(hole ? r.w - 1000.0 : r.w), s, c);
            float2 d = p - r.xy;
            d = float2(d.x * c + d.y * s, d.y * c - d.x * s);
            float rag = (MoonNoise(p * 38.0 + i * 7.0) - 0.5) * 0.02;
            float k = saturate(1.0 - abs(d.x) / r.z);
            edge = min(edge, hole ? length(d) - r.z + rag : (abs(d.y) - 0.022 * sqrt(k) * step(abs(d.x), r.z)) + rag * 0.4 - 0.012 + max(abs(d.x) - r.z, 0.0));
        }
        return edge;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 uv : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.world = Flap(mul(unity_ObjectToWorld, v.vertex).xyz, o.normal, v.uv);
                o.pos = MoonSnap(mul(UNITY_MATRIX_VP, float4(o.world, 1.0)));
                o.uv = MoonFlat(v.uv, o.pos);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float2 uv = MoonUv(i.uv);
                clip(Rips(uv));
                float3 n = normalize(i.normal) * (facing < 0.0 ? -1.0 : 1.0);
                float4 tex = MoonDots(_Main, uv * 0.5 + float2(0.25, 0.0));
                float lath = 1.0 - tex.a;
                float3 paint = lerp(MoonLinear(i.color.rgb) * MoonTex(tex.rgb) * 1.25, float3(0.16, 0.075, 0.030), lath);
                float3 front = i.world + n * 0.12, back = i.world - n * 0.12;
                int here = MoonRoom(front), there = MoonRoom(back);
                float moon = SHADOW_ATTENUATION(i);
                float3 on = MoonFalling(front, n, here, moon * (here >= 0 ? MoonInto(here, front) : 1.0), 0.8, -1);
                float3 behind = MoonFalling(back, -n, there, moon * (there >= 0 ? MoonInto(there, back) : 1.0), 0.8, -1);
                float3 light = paint * float3(1.0, 0.92, 0.80) * on * 0.45 + paint * float3(1.55, 1.25, 0.72) * behind;
                return MoonEnd(light, i.world, 1.0);
            }
            ENDCG
        }

        // Not for the moon, whose light it lets through (MoonLook leaves it out of that), but for the camera's depth picture:
        // Unity works out from that where shadows fall.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; float3 uv : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                v.vertex = mul(unity_WorldToObject, float4(Flap(mul(unity_ObjectToWorld, v.vertex).xyz, UnityObjectToWorldNormal(v.normal), v.uv), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.pos = MoonSnap(o.pos);
                o.uv = MoonFlat(v.uv, o.pos);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                clip(Rips(MoonUv(i.uv)));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
