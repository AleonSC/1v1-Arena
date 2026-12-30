// Everything in Small Wheels but the tops to ride on.
Shader "Arena/Wheels Thing"
{
    Properties
    {
        _Main ("What is painted on it", 2D) = "white" {}
        _Look ("1: no light on it, 1: seen from both sides, 1: haze, 1: the picture repeats", Vector) = (0, 0, 1, 0)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        [Enum(UnityEngine.Rendering.BlendMode)] _From ("From", Float) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Onto ("Onto", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull [_Cull]
            Blend [_From] [_Onto]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Wheels.cginc"
            #include "AutoLight.cginc"
            sampler2D _Main;
            float4 _Look;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : TEXCOORD2;
                float3 uv : TEXCOORD3; // and the haze
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color.rgb;
                o.uv = float3(v.uv.xy, Haze(o.world) * _Look.z);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 dx = ddx(i.uv.xy), dy = ddy(i.uv.xy);
                float4 c = tex2Dgrad(_Main, _Look.w > 0.5 ? frac(i.uv.xy) : i.uv.xy, dx, dy);
                c.rgb *= i.color;
                float3 n = i.normal;
                if (_Look.y > 0.5 && dot(n, _WorldSpaceCameraPos - i.world) < 0.0) n = -n;
                float sun = SHADOW_ATTENUATION(i);
                if (_Look.x < 0.5) c.rgb = Lit(c.rgb, n, normalize(_WorldSpaceLightPos0.xyz), sun);
                return float4(Shown(Hazy(c.rgb, i.uv.z)), c.a);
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
