// Water, in tiles of an eighth of a metre: a stream or a river that runs east, over stones, a lake that hardly moves, or a fall.
// It gives back the sky, the moon and the lamps on its banks.
Shader "Moonshadow/Water"
{
    Properties
    {
        _Flow ("How fast it runs (0: a lake), its middle along z, from there to its banks, 1: it falls", Vector) = (1, 0, 2.15, 0)
        _Falls ("Where a fall comes down, along x", Float) = -1000
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Moon.cginc"
            #include "AutoLight.cginc"

            float4 _Flow;
            float _Falls;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; SHADOW_COORDS(1) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                TRANSFER_SHADOW(o)
                return o;
            }

            float Waves(float2 p)
            {
                float t = _MoonWay.w * _Flow.x;
                if (_Flow.x <= 0.0)
                {
                    t = _MoonWay.w;
                    return MoonNoise(p * 1.1 + float2(t * 0.25, t * 0.1)) * 0.6 + MoonNoise(p * 2.7 - float2(t * 0.3, -t * 0.2)) * 0.28 + MoonNoise(p * 6.5 + t * 0.35) * 0.12;
                }
                return MoonNoise(p * float2(1.3, 3.1) - float2(t * 1.1, 0.0)) * 0.6 + MoonNoise(p * float2(3.7, 6.1) - float2(t * 2.1, t * 0.2)) * 0.28 + MoonNoise(p * float2(9.0, 13.0) - float2(t * 3.6, 0.0)) * 0.12;
            }

            /// Down a wall of rock: white threads with the dark in between.
            float4 Fall(float3 at, float moon)
            {
                float2 p = (floor(float2(at.y, at.z) * 8.0) + 0.5) / 8.0;
                float t = _MoonWay.w;
                float white = MoonNoise(float2(p.x * 0.45 + t * 2.6, p.y * 3.4)) * 0.6 + MoonNoise(float2(p.x * 1.3 + t * 4.4, p.y * 7.5)) * 0.4;
                float3 paint = lerp(float3(0.03, 0.04, 0.055), float3(0.85, 0.90, 0.98), smoothstep(0.30, 0.64, white));
                return MoonEnd(paint * 1.5 * MoonFalling(at + float3(0.1, 0.0, 0.0), normalize(float3(1.0, 1.0, 0.0)), -1, 0.4 + 0.6 * moon, 1.0, -1), at, 1.0);
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Flow.w > 0.5) return Fall(i.world, SHADOW_ATTENUATION(i));
                float2 p = (floor(i.world.xz * 8.0) + 0.5) / 8.0;
                i.world.xz = p;
                float far = length(_WorldSpaceCameraPos - i.world), e = 0.03 + far * 0.004;
                float h = Waves(p);
                float3 n = normalize(float3(h - Waves(p + float2(e, 0.0)), e * (_Flow.x > 0.0 ? 7.0 : 10.0), h - Waves(p + float2(0.0, e))));
                float3 v = normalize(_WorldSpaceCameraPos - i.world), back = reflect(-v, n);
                back.y = abs(back.y);
                float moon = SHADOW_ATTENUATION(i), edge = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float off = _Flow.z - abs(p.y - _Flow.y); // from the bank
                float bank = saturate((0.55 - off) * 2.0);
                float3 deep = lerp(float3(0.006, 0.014, 0.020), float3(0.022, 0.026, 0.026), bank) * (0.4 + 0.9 * moon);
                float3 light = deep + MoonSky(back) * edge * 1.3;
                light += MoonShineColor * moon * MoonGloss(n, v, _MoonWay.xyz, 0.16) * 0.12;
                for (int k = 0; k < MOON_LAMPS; k++)
                {
                    float4 lamp = _MoonLampAt[k];
                    float3 d = lamp.xyz - i.world;
                    float d2 = dot(d, d);
                    if (lamp.w <= 0.0 || _MoonLampIn[k].x >= 0.0 || d2 > 200.0) continue;
                    d2 = sqrt(d2);
                    light += MoonLampColor * lamp.w * MoonGloss(n, v, d / d2, 0.2) * (_Flow.x > 0.0 ? 0.35 : 0.2) / (d2 + 1.0);
                }
                // Foam against the stones of the banks
                float foam = smoothstep(0.62, 0.8, MoonNoise(p * float2(2.2, 5.0) - float2(_MoonWay.w * 0.9 * _Flow.x, 0.0))) * smoothstep(0.4, 0.0, off);
                // and where it comes down
                float under = 1.0 - saturate((p.x - _Falls) / 4.0);
                foam = max(foam, 2.0 * under * smoothstep(0.75 - 0.6 * under, 0.9 - 0.4 * under, MoonNoise(p * 3.1 - float2(_MoonWay.w * 2.6, _MoonWay.w * 0.3))));
                light += (MoonShineColor * moon * 0.22 + 0.012 + float3(0.03, 0.035, 0.05) * under) * foam;
                return MoonEnd(light, i.world, 1.0);
            }
            ENDCG
        }

        // For the camera's depth picture, from which Unity works out where shadows fall. It casts none itself.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
