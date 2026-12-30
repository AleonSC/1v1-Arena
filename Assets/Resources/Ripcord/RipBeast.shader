// A beast, drawn like everything else, but it shines by itself a little. How it moves is baked into its texture coordinates (see
// Art/Ripcord/beasts.py), and so is where it goes up in flames: the ends of feathers, manes and tails burn away and grow back.
// What burns round it isn't drawn here: RipPage.shader does that, wherever the picture's alpha says there's a beast.
Shader "Arena/Ripcord Beast"
{
    Properties
    {
        _Shine ("What it glows with", Color) = (1, 1, 1, 1)
        _Move ("Where in its movement it is, how far that goes, its size", Vector) = (0, 1, 1, 0)
        _Show ("How much of it is there, how solid, how bright", Vector) = (1, 1, 1, 0)
        _Aura ("How wildly it burns", Vector) = (0, 0, 1, 0)
        _Whose ("Which player's: 0 or 1", Float) = 0
    }
    CGINCLUDE
    #include "Rip.cginc"

    half4 _Shine;
    float4 _Move, _Show, _Aura;
    float _Whose;

    struct appdata
    {
        float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR;
        float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float2 uv3 : TEXCOORD3; float2 uv4 : TEXCOORD4; float2 uv5 : TEXCOORD5;
    };

    // Where a spot is as the beast moves. rest: where it was made, in metres.
    float3 Place(appdata v, out float3 rest, out half burn)
    {
        float s = sin(_Move.x - v.uv0.x) * _Move.y, k = cos(_Move.x - v.uv0.x) * _Move.y;
        // The mesh is mirrored on its way into Unity; these numbers aren't. And they are in metres, however the file was scaled.
        float3 to = float3(-v.uv1.x, v.uv1.y, v.uv2.x) * s + float3(-v.uv2.y, v.uv3.x, v.uv3.y) * (s * s) + float3(-v.uv4.x, v.uv4.y, v.uv5.x) * k;
        float size = length(float3(unity_ObjectToWorld[0][0], unity_ObjectToWorld[1][0], unity_ObjectToWorld[2][0])), metre = _Move.z / max(size, 1e-5);
        rest = v.vertex.xyz / max(metre, 1e-5);
        float3 world = mul(unity_ObjectToWorld, v.vertex).xyz + mul((float3x3)unity_ObjectToWorld, to) * metre;
        burn = v.uv5.y > 1.5 ? v.uv5.y - 2 : v.uv5.y; // 2 more: too thin to have anything burning round it
        // What burns flutters.
        float t = _RipTime.x * (2.2 + _Aura.z);
        float3 lick = float3(Noise(rest.yz * 3.1 + t), Noise(rest.xy * 3.7 + float2(5, -t)) * 0.7 + 0.7, Noise(rest.xz * 3.3 - t)) * 0.5;
        return world + lick * (burn * 0.13 * _Move.z);
    }

    // Below 0: not there yet. It comes out of the blade from the feet up.
    float There(float4 local)
    {
        float rough = Noise(local.yw * 7 + 3) * 0.3 + Noise(local.yw * 17 + local.x * 9) * 0.2 + 0.5;
        return _Show.x * 1.35 - local.x - rough * 0.3;
    }

    // How far a spot is from being burnt away, below 0 it is.
    float Left(float4 local, half burn)
    {
        float t = _RipTime.x * (1.6 + _Aura.z);
        float2 p = float2(local.y * 5 + local.z * 6, local.w * 5 - t);
        float fire = Noise(p) * 0.3 + Noise(p * 2.7 + float2(3, -t * 0.8)) * 0.2 + 0.5;
        return 1.08 - burn * (0.42 + 1.05 * fire);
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

            struct v2f { float4 pos : SV_POSITION; float4 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 local : TEXCOORD2; half4 color : COLOR; UNITY_SHADOW_COORDS(3) };
            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float3 rest; half burn;
                o.world = float4(Place(v, rest, burn), burn);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world.xyz, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.local = float4(v.uv0.y, rest);
                o.color = v.color;
                UNITY_TRANSFER_SHADOW(o, float2(0, 0))
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half burn = i.world.w;
                float there = There(i.local), left = Left(i.local, burn), t = _RipTime.x;
                clip(min(there, left));
                float3 p = i.world.xyz;
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - p), shine = Eye(_Shine.rgb), base = i.color.rgb;
                UNITY_LIGHT_ATTENUATION(shadow, i, p);
                half surge = saturate(_Show.z * 1.5 - 1.5), sun = dot(n, _WorldSpaceLightPos0.xyz) * 0.8 + 0.2, lit = smoothstep(0.30, 0.35, sun * (0.35 + 0.65 * shadow));
                half3 c = lerp(base * _RipDark.rgb, base * _RipPale.rgb, lit);
                c = lerp(c, lerp(c, shine, 0.35), (1 - lit) * 0.35); // its own light, in its own shade
                half gloss = smoothstep(0.945, 0.955, dot(n, normalize(_WorldSpaceLightPos0.xyz + view))) * lit;
                c = lerp(c, Screen(c, half3(0.45, 0.45, 0.42)), gloss);
                half away = 1 - saturate(dot(n, view));
                c = lerp(c, lerp(shine, half3(1, 1, 1), 0.30), smoothstep(0.66, 0.70, away) * smoothstep(0.02, 0.12, dot(n, _RipBack.xyz)) * 0.72);

                // Veins of light run up through it, brighter when it uses its power.
                float2 a = i.local.yw * 5.5 + i.local.z * 1.7, b = i.local.zw * 5.5 - i.local.y * 1.3;
                float vein = 1 - abs(lerp(Noise(a), Noise(b + 11), 0.5 + 0.5 * sin(i.local.z * 4)));
                half run = smoothstep(0.35, 0.45, sin(i.local.x * 9 - t * 3.1 + Noise(i.local.yz * 3) * 2.5));
                c = lerp(c, lerp(shine, half3(1, 1, 1), 0.45), smoothstep(0.945, 0.965, vein) * saturate(0.28 * run + surge));

                // What glows by itself, and what burns.
                c = lerp(c, lerp(shine, half3(1, 1, 1), 0.38 + 0.12 * sin(t * 5 + i.local.x * 8)), smoothstep(0.4, 0.6, i.color.a));
                half edge = 1 - smoothstep(0.16, 0.20, left);
                c = lerp(c, lerp(base, shine, 0.35), step(0.05, burn) * 0.55 * burn);
                c = lerp(c, lerp(shine, half3(1, 1, 1), 0.55), edge * step(0.02, burn));
                c *= 1 + 0.14 * surge;
                c = lerp(c, half3(1, 1, 1), (1 - smoothstep(0.05, 0.07, there)) * step(_Show.x, 0.999));
                return Out(c, 0.80 + 0.10 * _Whose);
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
            struct v2f { V2F_SHADOW_CASTER; float4 local : TEXCOORD1; half burn : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 rest; half burn;
                v.vertex = mul(unity_WorldToObject, float4(Place(v, rest, burn), 1));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.local = float4(v.uv0.y, rest);
                o.burn = burn;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                clip(min(There(i.local), Left(i.local, i.burn)));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
