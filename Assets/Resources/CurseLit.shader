// Everything in the haunted house of The Curse. All its light is worked out in CurseLit.cginc; Unity's lights play no
// part. What a surface is made of comes with every point: see Stuff in Carpenter.cs.
Shader "Arena/Curse Lit"
{
    Properties
    {
        _Haunt ("Curse, faded, its own light, held", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    #ifndef UNITY_COLORSPACE_GAMMA
    #define ARENA_LINEAR_TARGET
    #endif
    #include "ArenaArt.cginc"
    #include "CurseLit.cginc"

    /// Comes apart like smoke, from the ground up.
    void Fade(float3 p)
    {
        if (_Haunt.y > 0.0)
        {
            float2 at = float2(p.x + p.z * 0.7, p.y * 0.6 - _CurseTime.x * 0.35) * 7.0;
            clip(ArtFbm3(at) * 0.8 + 0.2 + p.y * 0.15 - _Haunt.y * 1.35);
        }
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 color : COLOR;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                // The hands are half as big and half as far away, so that they don't poke through walls. Lit as if they weren't.
                o.world += (o.world - _WorldSpaceCameraPos) * _Haunt.w;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                Fade(i.world);
                return float4(ArtOut(CurseSurface(i.world, _WorldSpaceCameraPos, i.normal, i.uv, i.color, 1.0)), 1.0);
            }
            ENDCG
        }

        // For the camera's depth picture, which soft shade in corners is made from.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                Fade(i.world);
                return float4(0.0, 0.0, 0.0, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
