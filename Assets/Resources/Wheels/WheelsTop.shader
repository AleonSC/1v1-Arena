// What there is to ride on in Small Wheels: its picture, whatever has been sprayed on it since, and a ring right below each hand in the air.
Shader "Arena/Wheels Top"
{
    Properties
    {
        _Main ("What is painted on it", 2D) = "white" {}
        _Sheet ("What has been sprayed: WheelsPaint", 2D) = "black" {}
        _Span ("Half of how wide and how deep the sheet is", Vector) = (61, 45, 0, 0)
        _Below0 ("Below the first hand: x, z, how large the ring is, 1 if it is there", Vector) = (0, 0, 0, 0)
        _Below1 ("Below the second", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Wheels.cginc"
            #include "AutoLight.cginc"
            sampler2D _Main, _Sheet;
            float4 _Span, _Below0, _Below1;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 uv : TEXCOORD2; // on the picture, and the haze
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float3(v.uv.xy, Haze(o.world));
                TRANSFER_SHADOW(o)
                return o;
            }

            float3 Ring(float3 c, float2 at, float4 below)
            {
                float d = length(at - below.xy);
                return below.w < 0.5 || d > below.z + 0.07 ? c : d < below.z ? c * 0.45 : float3(1.0, 1.0, 1.0);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_Main, i.uv.xy).rgb;
                float4 paint = tex2D(_Sheet, i.world.xz / _Span.xy * 0.5 + 0.5);
                c = c * (1.0 - paint.a) + paint.rgb;
                float sun = SHADOW_ATTENUATION(i);
                c = Hazy(Lit(c, i.normal, normalize(_WorldSpaceLightPos0.xyz), sun), i.uv.z);
                return float4(Shown(Ring(Ring(c, i.world.xz, _Below0), i.world.xz, _Below1)), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
