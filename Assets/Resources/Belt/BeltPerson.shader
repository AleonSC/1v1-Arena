// Whoever stands at a belt. Sim/Worker.cs says where each bone is and how it is turned; the corners follow up to four of them.
Shader "Belt/Person"
{
    Properties
    {
        _Main ("Colour", 2D) = "white" {}
        _Bumps ("Normals", 2D) = "bump" {}
        _Tint ("Colour of the gloves", Color) = (1, 1, 1, 1)
        _Skin ("How much of it is skin", Float) = 0
        _Mirror ("1: it is what the floor reflects", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Belt.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main, _Bumps;
    half4 _Tint;
    float _Skin, _Mirror;
    float4 _Bones[156]; // three rows for each of the 52

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 bones : TEXCOORD1; float4 much : TEXCOORD2; float glove : TEXCOORD3; };

    void Bend(inout float4 at, inout float3 way, float4 bones, float4 much)
    {
        float4 a = 0, b = 0, c = 0;
        int4 k = (int4)(bones + 0.5) * 3;
        a += _Bones[k.x] * much.x + _Bones[k.y] * much.y + _Bones[k.z] * much.z + _Bones[k.w] * much.w;
        b += _Bones[k.x + 1] * much.x + _Bones[k.y + 1] * much.y + _Bones[k.z + 1] * much.z + _Bones[k.w + 1] * much.w;
        c += _Bones[k.x + 2] * much.x + _Bones[k.y + 2] * much.y + _Bones[k.z + 2] * much.z + _Bones[k.w + 2] * much.w;
        float4 p = float4(at.xyz, 1); float3 n = way;
        at = float4(dot(a, p), dot(b, p), dot(c, p), 1);
        way = normalize(float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n)));
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; SHADOW_COORDS(3) };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                Bend(v.vertex, v.normal, v.bones, v.much);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float3(v.uv, v.glove);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                half3 plain = normalize(i.normal), n = plain;
                // The little bumps, without needing to know which way the picture runs beforehand
                float3 dp1 = ddx(i.world), dp2 = ddy(i.world); float2 du1 = ddx(i.uv.xy), du2 = ddy(i.uv.xy);
                float3 a = cross(dp2, plain), b = cross(plain, dp1), t = a * du1.x + b * du2.x, u = a * du1.y + b * du2.y;
                float big = max(dot(t, t), dot(u, u));
                half glove = smoothstep(0.42, 0.52, i.uv.z);
                half3 bump = tex2D(_Bumps, i.uv.xy).rgb * 2 - 1;
                bump.xy *= lerp(1.0, 0.35, glove);
                if (big > 1e-20) n = normalize((t * bump.x + u * bump.y) / sqrt(big) * (dot(cross(dp1, dp2), plain) < 0 ? -1 : 1) + plain * max(bump.z, 0.2));

                float3 p = i.world, eye = _WorldSpaceCameraPos;
                if (_Mirror > 0.5) { clip(-p.y); p.y = -p.y; n.y = -n.y; plain.y = -plain.y; eye.y = -eye.y; }
                half3 v = normalize(eye - p);
                half3 c = Lin(tex2D(_Main, i.uv.xy).rgb);
                Stuff s;
                s.metal = 0; s.open = 1;
                s.smooth = lerp(0.30, 0.46, _Skin);
                s.paint = c * 1.08;
                // Rubber gloves in the player's colour, with a rolled edge
                half edge = smoothstep(0.10, 0.03, abs(i.uv.z - 0.50));
                s.paint = lerp(s.paint, Lin(_Tint.rgb) * 0.80 + 0.012, glove); s.smooth = lerp(s.smooth, 0.60, glove);
                // Skin lets light through a little, so it has no hard edge between light and dark
                half skin = _Skin * (1 - glove);
                half3 fall = Moving(p, normalize(lerp(n, plain, skin * 0.35)), 1, lerp(shade, 1, skin * 0.2));
                fall += skin * half3(0.10, 0.028, 0.016);
                // Less gets in below the arms and between the legs
                fall *= lerp(0.72, 1, saturate(p.y * 0.8)) * (1 - 0.25 * edge);
                return Out(Lit(s, p, n, v, fall), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            struct v2s { V2F_SHADOW_CASTER; };
            v2s vertShadow (appdata v) { v2s o; Bend(v.vertex, v.normal, v.bones, v.much); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
