// Everything solid in Saber Duel. There is next to no light but the two blades, so they are done properly: each is a
// line of light, not a point, and the duelists stand in its way. Their bodies are known to the shader as a handful of
// tapered capsules (Scripts/Scenarios/SaberDuel/SaberLight.cs), which is enough for soft shadows that swing with the blades.
// Paint comes from the vertex colours, detail from Skins.cs.
Shader "Arena/Saber Lit"
{
    Properties
    {
        [NoScaleOffset] _MapA ("Colour and roughness", 2D) = "gray" {}
        [NoScaleOffset] _MapB ("Bumps, dirt and holes", 2D) = "gray" {}
        _Skin ("Tiling, bumps, metal, thinness", Vector) = (1, 1, 0, 0)
        _Look ("Kind (1: lamp), roughness, patchiness", Vector) = (0, 0, 0, 0)
        _Cull ("Cull", Float) = 2
        _Burn ("Just struck: colour, strength", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #ifndef UNITY_COLORSPACE_GAMMA
            #define ARENA_LINEAR_TARGET
            #endif
            #include "ArenaArt.cginc"
            #include "SaberLit.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 along : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.along = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                return float4(ArtOut(SaberSurface(i.world, _WorldSpaceCameraPos, i.normal, i.along, i.uv, i.color, facing > 0.0 ? 1.0 : -1.0)), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
