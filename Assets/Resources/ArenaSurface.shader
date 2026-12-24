// Every solid thing in the art-directed scenarios (see Scripts/Core/Art). Paint comes from the vertex colours,
// detail from Skins.cs, light from Backdrop.cs. The sun's shadows are Unity's own.
Shader "Arena/Art Surface"
{
    Properties
    {
        [NoScaleOffset] _MapA ("Colour and roughness", 2D) = "gray" {}
        [NoScaleOffset] _MapB ("Bumps, dirt and holes", 2D) = "gray" {}
        _Skin ("Tiling, bumps, metal, thinness", Vector) = (1, 1, 0, 0)
        _Look ("Kind, roughness, patchiness", Vector) = (0, 0, 0, 0)
        _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "AutoLight.cginc"
    #ifndef UNITY_COLORSPACE_GAMMA
    #define ARENA_LINEAR_TARGET
    #endif
    #include "ArenaArt.cginc"
    #include "ArenaSky.cginc"
    #include "ArenaSurface.cginc"

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        float4 tangent : TANGENT;
        float2 uv : TEXCOORD0;
        float4 anim : TEXCOORD1;
        float4 color : COLOR;
    };

    /// Wind and cheering, applied in the world and put back into the object so Unity's own macros see it too.
    float3 Blow(inout appdata v)
    {
        float3 p = mul(unity_ObjectToWorld, v.vertex).xyz, n = UnityObjectToWorldNormal(v.normal);
        if (_Look.x < 0.5 || _Look.x > 1.5) // lamps keep other things in there
        {
            float slope;
            p = ArtMove(p, n, v.anim, slope);
            v.vertex = mul(unity_WorldToObject, float4(p, 1.0));
            v.normal = normalize(v.normal - v.tangent.xyz * slope);
        }
        return p;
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 along : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 anim : TEXCOORD4;
                float4 color : COLOR;
                SHADOW_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = Blow(v);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.along = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = v.uv;
                o.anim = v.anim;
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                if (_Look.x > 3.5) clip(tex2D(_MapB, i.uv * _Skin.x).a - 0.5);
                float shadow = SHADOW_ATTENUATION(i);
                float3 light = ArtSurface(i.world, _WorldSpaceCameraPos, i.normal, i.along, i.uv, i.anim, i.color, facing > 0.0 ? 1.0 : -1.0, shadow);
                return float4(ArtOut(light), 1.0);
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

            struct v2f
            {
                V2F_SHADOW_CASTER;
                float2 uv : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                Blow(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Look.x > 3.5) clip(tex2D(_MapB, i.uv * _Skin.x).a - 0.5);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
