// The rolling cloud tops far below the skyscrapers. The mesh is a flat disc, finer towards the middle;
// the heaps are raised here.
Shader "Arena/Art Cloud Sea"
{
    Properties { _Deep ("Height of the heaps", Float) = 22 }

    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Back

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
            #include "ArenaSky.cginc"
            #include "ArenaSurface.cginc"

            float _Deep;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.world.y += ArtSwell(o.world.xz, 4) * _Deep;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target { return float4(ArtOut(ArtCloudSea(i.world, _WorldSpaceCameraPos, _Deep)), 1.0); }
            ENDCG
        }
    }
    Fallback Off
}
