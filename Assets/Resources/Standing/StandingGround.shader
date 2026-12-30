// The street itself: cobbles, mud, scorched spots and puddles. _Floor says where: red mud, green burnt, blue wet.
Shader "Arena/Standing Ground"
{
    Properties
    {
        _MainTex ("Cobbles", 2D) = "white" {}
        _Bumps ("Their bumps", 2D) = "bump" {}
        _Mud ("Mud", 2D) = "white" {}
        _MudBumps ("Its bumps", 2D) = "bump" {}
        _Floor ("What is where", 2D) = "black" {}
        _Grime ("Dirt", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Standing.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex, _Bumps, _Mud, _MudBumps, _Floor;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; SHADOW_COORDS(2) };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = float3(0.0, 1.0, 0.0);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.world, w = i.world;
                float far = length(v), shade = SHADOW_ATTENUATION(i);
                v /= far;
                float3 n = float3(0.0, 1.0, 0.0), c = float3(0.026, 0.02, 0.014);
                if (abs(w.x) > 24.0 || abs(w.z) > 30.0) return Film(Foggy(Lit(c, n, v, w, shade, 1.0, 0.0), far), 1.0);
                float2 at = w.xz * 0.5;
                float3 what = tex2D(_Floor, float2(w.x / 48.0 + 0.5, w.z / 60.0 + 0.5)).rgb;
                float a = tex2D(_Grime, w.xz * 0.23).g, b = tex2D(_Grime, w.xz * 0.05).r;
                float mud = smoothstep(0.35, 0.65, what.r + (a - 0.5) * 0.7), wet = smoothstep(0.3, 0.62, what.b + (a - 0.5) * 0.3) * mud;
                c = lerp(Paint(tex2D(_MainTex, at).rgb) * lerp(0.6, 1.25, b), Paint(tex2D(_Mud, w.xz / 3.1).rgb) * lerp(0.55, 1.0, b), mud);
                c *= 1.0 - 0.82 * smoothstep(0.15, 0.95, what.g + (a - 0.5) * 0.35);
                c *= lerp(1.0, 0.42, wet);
                float3 bumps = lerp(lerp(tex2D(_Bumps, at).rgb, tex2D(_MudBumps, w.xz / 3.1).rgb, mud), float3(0.5, 0.5, 1.0), wet) * 2.0 - 1.0;
                n = normalize(float3(bumps.x, bumps.z, bumps.y));
                float3 light = Lit(c, n, v, w, shade, lerp(lerp(0.93, 0.8, mud), 0.12, wet), 0.0);
                return Film(Foggy(light, far), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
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
