// The sky behind an outdoor scene: a clear gradient, the sun, and drifting clouds lit by it. Drawn on the inside of a ball.
Shader "Arena/Art Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Cull Front ZWrite Off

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

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, vertex).xyz;
                o.dir = p - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                #if defined(UNITY_REVERSED_Z) // behind everything, however far the camera sees
                o.pos.z = o.pos.w * 1.0e-6;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target { return float4(ArtOut(ArtSkyFull(normalize(i.dir))), 1.0); }
            ENDCG
        }
    }
    Fallback Off
}
