// Everything solid in Run It Back: the yard, the kids and what they hold. Pictures come from Pix.cs, a mesh's own colour goes on top of them.
Shader "Arena/Tape Solid"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Face ("How far along the picture the face is, how much of them is there, how bright by itself, 0", Vector) = (0, 1, 0, 0)
    }
    CGINCLUDE
    #include "Tapes.cginc"
    sampler2D _MainTex;
    float4 _Face;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; }; // uv.z 1: a face
    float2 Where(float4 uv) { return uv.xy + float2(_Face.x * uv.z, 0.0); }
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = Where(v.uv);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 paint = tex2D(_MainTex, i.uv);
                clip(paint.a - 0.5);
                clip(_Face.y - Spread(i.pos.xy));
                float3 n = normalize(i.normal);
                if (dot(n, _WorldSpaceCameraPos - i.world) < 0.0) n = -n;
                float shadow = SHADOW_ATTENUATION(i);
                float3 c = TapeLit(paint.rgb * i.color.rgb, n, i.world, smoothstep(0.35, 0.65, shadow), i.pos.xy);
                return float4(lerp(c, paint.rgb * i.color.rgb, max(_Face.z, 1.0 - i.color.a)), 1.0);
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
            struct v2f { V2F_SHADOW_CASTER; float2 uv : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.uv = Where(v.uv); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { clip(tex2D(_MainTex, i.uv).a - 0.5); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
