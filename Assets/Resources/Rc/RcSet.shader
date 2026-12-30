// A place in Short Circuit: its picture, thrown onto its shapes from where it was taken, so that things drive through it and have shadows on it.
Shader "Arena/Rc Set"
{
    Properties { _Plate ("Its picture", 2D) = "black" {} }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            #include "RcLight.cginc"

            sampler2D _Plate;
            float4 _RcEye, _RcRight, _RcUp, _RcAhead; // from where the picture was taken; w of the first two: half its width and height, one metre away
            float4 _RcUnder[4], _RcUnderSize[4];      // things that stand on the ground: x, z, which way (cos, sin); half as long, half as wide, how dark

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = i.world - _RcEye.xyz;
                float2 uv = float2(dot(d, _RcRight.xyz) / _RcEye.w, dot(d, _RcUp.xyz) / _RcRight.w) / max(dot(d, _RcAhead.xyz), 0.01) * 0.5 + 0.5;
                float3 c = Read(tex2D(_Plate, uv).rgb);
                // Only where the sun gets to can anything take it away
                float lit = min(1.0, SHADOW_ATTENUATION(i)), sunny = Sunny(i.world) * saturate(dot(normalize(i.normal), _RcSun.xyz) * 4.0);
                c *= lerp(_RcShade.rgb, float3(1, 1, 1), lerp(1.0, lit, sunny));
                for (int k = 0; k < 4; k++)
                {
                    if (_RcUnderSize[k].z <= 0.0) continue;
                    float2 off = i.world.xz - _RcUnder[k].xy, way = _RcUnder[k].zw;
                    float2 q = float2(dot(off, way), dot(off, float2(-way.y, way.x))) / _RcUnderSize[k].xy;
                    c *= 1.0 - _RcUnderSize[k].z * exp(-dot(q * q, q * q) * 0.9);
                }
                return float4(Shown(c), 1.0);
            }
            ENDCG
        }

        Pass // for whatever asks how far away things are
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
