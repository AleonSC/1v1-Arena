// The two of them, and their clones. uv1: which two bones a corner hangs on, and how much on each.
Shader "Arena/Standing Soldier"
{
    Properties
    {
        _MainTex ("What they wear", 2D) = "white" {}
        _Bumps ("Its bumps", 2D) = "bump" {}
        _Grime ("Dirt", 2D) = "white" {}
        _Hurt ("How bloody they are, how red they flash", Vector) = (0, 0, 0, 0)
    }
    CGINCLUDE
    #include "Standing.cginc"
    float4 _Bones[45]; // three rows each
    float4 _Hurt;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };

    void Pose(inout float4 at, inout float3 n, float4 more)
    {
        int i = (int)(more.x + 0.5) * 3, k = (int)(more.y + 0.5) * 3;
        float4 a = _Bones[i] * more.z + _Bones[k] * more.w, b = _Bones[i + 1] * more.z + _Bones[k + 1] * more.w, c = _Bones[i + 2] * more.z + _Bones[k + 2] * more.w, p = float4(at.xyz, 1.0);
        at = float4(dot(a, p), dot(b, p), dot(c, p), 1.0);
        n = float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n));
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
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            sampler2D _MainTex, _Bumps;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float3 rest : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.rest = v.vertex.xyz;
                Pose(v.vertex, v.normal, v.more);
                o.world = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal;
                o.color = v.color;
                o.uv = v.uv.xy;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = _WorldSpaceCameraPos - i.world;
                float far = length(v), shade = SHADOW_ATTENUATION(i);
                v /= far;
                if (dot(n, v) < -0.2) n = -n;
                float3 paint = Paint(tex2D(_MainTex, i.uv).rgb) * Paint(i.color.rgb) * 1.75;
                // the worse off they are, the more of it is on their clothes
                float2 q = float2(i.rest.x + i.rest.z * 0.7, i.rest.y);
                float spots = tex2D(_Grime, q * 0.9 + 0.21).r * 0.7 + tex2D(_Grime, q * 2.3).g * 0.3;
                float blood = smoothstep(0.78 - _Hurt.x * 0.34, 0.83 - _Hurt.x * 0.34, spots) * step(0.01, _Hurt.x);
                paint = lerp(paint, float3(0.085, 0.008, 0.006), blood * 0.85);
                n = Bumped(n, i.world, i.uv, tex2D(_Bumps, i.uv).rgb);
                float3 c = Lit(paint, n, v, i.world, shade, lerp(0.9, 0.5, blood), 0.0);
                // light round their outline, so that they stand out from the ruins: warm where the sun comes from, cold on the other side
                float side = dot(n, _WorldSpaceLightPos0.xyz) * 0.5 + 0.5;
                c += lerp(float3(0.3, 0.42, 0.55), float3(1.3, 0.72, 0.32), side * side) * 0.26 * pow(1.0 - abs(dot(n, v)), 3.0) + float3(0.7, 0.05, 0.03) * _Hurt.y;
                return Hazy(c, far, -v, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; Pose(v.vertex, v.normal, v.more); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
