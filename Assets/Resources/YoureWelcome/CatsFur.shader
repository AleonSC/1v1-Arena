// A cat's coat. The skin is drawn once as it is and then, by further materials on the same renderer, a number of times a little
// further out each: of those only the hairs are left. CatsCoat.cs says how many. The model says where the stripes and the white
// are, the player's own colours make a ginger or a grey one of it (Art/YoureWelcome/cat.py).
Shader "Cats/Fur"
{
    Properties
    {
        _Shell ("How far out, 0 to 1", Float) = 0
        _CoatA ("Coat, and in w how wet it is", Vector) = (0.88, 0.54, 0.24, 0)
        _CoatB ("Stripes, and in w how much it bristles", Vector) = (0.69, 0.34, 0.12, 0)
        _CoatC ("What's white, and in w a glow", Vector) = (0.96, 0.92, 0.85, 0)
        _Drag ("Which way its hair is blown", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Cats.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float _Shell;
    float4 _CoatA, _CoatB, _CoatC, _Drag;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 one : TEXCOORD1; float2 two : TEXCOORD2; float4 color : COLOR; };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float4 at : TEXCOORD2;      // where on the cat, before it moved; w: how long the hair is
        float4 color : COLOR;       // stripe, white, how pink, how open
        UNITY_SHADOW_COORDS(3)
    };

    static const float LONG = 0.0125; // the longest hair, in metres

    float3 Grown(float3 world, float3 n, float len)
    {
        float k = _Shell, wet = _CoatA.w;
        len *= LONG * (1.0 - 0.55 * wet) * (1.0 + 0.9 * _CoatB.w);
        float3 way = n + (float3(0, -0.45, 0) - _Drag.xyz) * (k * (1.0 - 0.6 * _CoatB.w)); // it hangs, and lags behind
        return world + normalize(way) * (len * k);
    }

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.normal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
        o.world = Grown(mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz, o.normal, v.uv.x);
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        o.at = float4(v.one, v.two.x, v.uv.x);
        o.color = float4(v.color.rg, v.uv.y, v.color.a);
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
        return o;
    }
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

            float4 frag(v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                float far = length(_WorldSpaceCameraPos - i.world), wet = _CoatA.w, long_ = i.at.w;
                float3 p = i.at.xyz, n = normalize(i.normal);
                // Hairs: spots in a grid on the skin, thinner the further out. Wet ones stick together.
                float fine = lerp(780.0, 260.0, wet), hair = Noise(p * fine) * 0.72 + Noise(p * fine * 0.42 + 9.0) * 0.28;
                float clump = Noise(p * 130.0), tall = 0.55 + 0.45 * clump + 0.35 * hair;
                float k = _Shell / max(tall, 0.1);
                if (_Shell > 0.0) clip(hair - lerp(0.30, 0.74, k * k) + saturate(far * 0.10 - 0.25) * 0.12 - (long_ < 0.05 ? 1.0 : 0.0));

                float wild = (Noise(p * 210.0) - 0.5) * 0.35;
                float stripe = saturate((i.color.r - 0.5 + wild) * 2.4 + 0.5), white = saturate((i.color.g - 0.5 + wild) * 2.4 + 0.5);
                float3 c = lerp(Pick(_CoatA.rgb), Pick(_CoatB.rgb), stripe);
                c = lerp(c, Pick(_CoatC.rgb), white);
                c = lerp(c, float3(0.72, 0.36, 0.30), i.color.b * 0.75);
                c *= 0.90 + 0.25 * clump * lerp(1.0, 0.6, white);
                // Dark at the roots, light at the tips.
                float root = lerp(1.0, _Shell > 0.0 ? 0.52 + 0.62 * _Shell : 0.46, saturate(long_ * 3.0));
                c *= lerp(root, 0.92, saturate(far * 0.12 - 0.3) * 0.5) * (0.82 + 0.36 * hair);
                c *= lerp(1.0, 0.50, wet);

                Stuff s;
                s.color = min(c, 0.95); s.metal = 0.0; s.open = i.color.a; s.thin = 0.10 + 0.8 * i.color.b; s.fuzz = 0.9 * (1.0 - 0.6 * wet);
                s.smooth = lerp(0.20, 0.72, wet) * lerp(0.7, 1.0, _Shell); s.glow = s.color * _CoatC.w;
                s.normal = normalize(n + (float3(hair, Noise(p * fine + 31.0), clump) - 0.5) * (0.55 * saturate(1.2 - far * 0.18)));
                float4 air = CatsAir(i.world);
                return CatsOut(CatsLit(s, i.world, shadow) * air.a + air.rgb, 1.0);
            }
            ENDCG
        }

        // Only the skin itself throws a shadow, a little fatter for its hair.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow(appdata v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                if (_Shell > 0.0) o.pos = float4(0.0, 0.0, 0.0, 0.0);
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
