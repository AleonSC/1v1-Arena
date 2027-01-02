// The lawn's blades. CatsGrass.cs lays the same few patches of them all over the garden; where they stand, how long they are and
// whether there are any is looked up here, in the garden's own plan.
Shader "Cats/Grass"
{
    Properties { _Reach ("From how far away it thins out, and where it is gone, in metres; how wide a blade is", Vector) = (9, 12, 1, 0) }

    CGINCLUDE
    #pragma target 3.5
    #include "Cats.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float4 _Reach;

    // The blade stands on vertex.xz; vertex.y is how far up it this corner is, uv.x how far to the side, uv.y a number of its own.
    struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float4 more : TEXCOORD1;    // how far up the blade, its own number, how dry, how long
        UNITY_SHADOW_COORDS(2)
    };

    float3 Blade(appdata v, out float4 more)
    {
        float2 at = mul(unity_ObjectToWorld, float4(v.vertex.x, 0.0, v.vertex.z, 1.0)).xz;
        float own = frac(v.uv.y + Hash2(floor(at * 40.0)) * 0.37), up = v.vertex.y;
        float3 lawn = tex2Dlod(_CatsLawn, float4(at / (2.0 * GARDEN) + 0.5, 0, 0)).rgb;
        float far = length(at - _WorldSpaceCameraPos.xz);
        float there = step(own * 0.98 + 0.01, lawn.g) * saturate((_Reach.y - far) / max(_Reach.y - _Reach.x, 1e-3));
        float vary = frac(own * 7.31), tall = lerp(0.046 + 0.034 * vary, 0.30 + 0.17 * vary, lawn.r) * smoothstep(0.0, 0.35, there);
        float turn = own * 41.0, lean = (0.25 + 0.55 * frac(own * 3.77)) * lerp(0.5, 0.42, lawn.r);
        float2 way = float2(cos(turn), sin(turn)), side = float2(-way.y, way.x);

        // Always some of its width to the eye.
        float2 eye = normalize(at - _WorldSpaceCameraPos.xz + 1e-4);
        side = normalize(lerp(side, float2(-eye.y, eye.x) * sign(dot(side, float2(-eye.y, eye.x)) + 1e-4), 0.55));

        float2 wind = Wind(at) * lerp(0.16, 0.30, lawn.r);
        float3 push = Pushed(at);
        float2 off = way * lean + wind + push.xz * lerp(0.8, 1.05, lawn.r);
        float bend = up * up, down = min(length(off) * 0.45, 0.8) * bend;
        down = max(down, saturate(push.y) * 0.55 * up);
        float3 p = float3(at.x, 0.0, at.y);
        p.xz += off * (tall * bend) + side * (v.uv.x * _Reach.z * lerp(1.0, 1.7, lawn.r) * step(0.001, tall));
        p.y = tall * (up - down * 0.8) - 0.004;
        more = float4(up, own, lawn.b, lawn.r);
        return p;
    }

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.world = Blade(v, o.more);
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
        return o;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off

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
                float up = i.more.x, own = i.more.y, long_ = i.more.w;
                float3 l = _CatsSun.xyz, v = normalize(_WorldSpaceCameraPos - i.world), c = Lawn(i.world.xz, i.more.z) * (0.72 + 0.56 * frac(own * 5.13));
                c = lerp(c, c * float3(1.45, 1.20, 0.75), up * up * (0.35 + 0.5 * long_) * frac(own * 9.7)); // some tips have gone yellow
                float deep = lerp(lerp(0.34, 0.14, long_), 1.0, saturate(up * 1.25)), through = pow(saturate(dot(v, -l) * 0.5 + 0.5), 3.0);
                float3 lit = c * CatsAround(float3(0.0, 0.9, 0.0)) * (deep * CatsOpen(i.world));
                lit += c * _CatsSunLook.rgb * (shadow * deep * (0.42 + 0.95 * through * up));
                lit += _CatsSunLook.rgb * (shadow * up * up * 0.035 * pow(saturate(dot(reflect(-l, normalize(float3(own - 0.5, 1.6, frac(own * 3.3) - 0.5))), v)), 12.0) * 6.0);
                float4 air = CatsAir(i.world);
                return CatsOut(lit * air.a + air.rgb, 1.0);
            }
            ENDCG
        }

        // For the camera's depth, which shadows are worked out from. It throws none: see CatsGrass.cs.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow(appdata a)
            {
                v2s o;
                float4 more;
                struct Corner { float4 vertex; float3 normal; }; Corner v;
                v.vertex = mul(unity_WorldToObject, float4(Blade(a, more), 1.0));
                v.normal = float3(0, 1, 0);
                TRANSFER_SHADOW_CASTER(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
