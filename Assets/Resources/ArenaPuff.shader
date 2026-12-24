// Smoke, muzzle flashes, glows and flames: squares that turn to face the camera. Every corner of a square sits
// at its middle; uv says which corner it is and how far out it goes.
Shader "Arena/Art Puff"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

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

            float4 _Color;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 anim : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 q : TEXCOORD1; float4 anim : TEXCOORD2; float4 color : COLOR; float4 tint : COLOR1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 right = UNITY_MATRIX_V[0].xyz, up = v.anim.w > 2.5 ? float3(0.0, 1.0, 0.0) : UNITY_MATRIX_V[1].xyz; // flames stay upright
                float size = length(unity_ObjectToWorld._m00_m10_m20);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz + (right * v.uv.x * v.uv.z + up * v.uv.y * v.uv.w) * size;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.q = v.uv.xy;
                o.anim = v.anim;
                o.color = v.color;
                o.tint = _Color;
                #ifndef UNITY_COLORSPACE_GAMMA
                o.tint.rgb = LinearToGammaSpace(o.tint.rgb); // Unity already made it linear; ArtPuff wants it as picked
                #endif
                return o;
            }

            float4 frag(v2f i) : SV_Target { return ArtPuff(i.world, _WorldSpaceCameraPos, i.q, i.anim, i.color, i.tint); }
            ENDCG
        }
    }
    Fallback Off
}
