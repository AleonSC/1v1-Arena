// The blood on the floor in Saber Duel's hard mode: a sheet just above the stone, clear where there is none. How much
// lies where is in _Stains, seen from above, which SaberStain.shader adds to. See Scripts/Scenarios/SaberDuel/SaberGore.cs.
Shader "Arena/Saber Pool"
{
    Properties
    {
        [NoScaleOffset] _Stains ("How deep it is", 2D) = "black" {}
        _Map ("Half the width of the picture, in metres", Float) = 5.2
    }

    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1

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

            sampler2D _Stains;
            float _Map;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float Deep(float2 p) { return tex2Dlod(_Stains, float4(p / (2.0 * _Map) + 0.5, 0.0, 0.0)).r; }

            float4 frag(v2f i) : SV_Target
            {
                const float e = 0.0105;
                float2 p = i.world.xz;
                float h = Deep(p), there = smoothstep(0.16, 0.34, h);
                clip(there - 0.004);
                float2 slope = float2(Deep(p + float2(e, 0.0)) - Deep(p - float2(e, 0.0)), Deep(p + float2(0.0, e)) - Deep(p - float2(0.0, e)));

                ArtMatter m;
                m.albedo = lerp(float3(0.12, 0.003, 0.0035), float3(0.03, 0.0006, 0.0012), smoothstep(0.25, 0.95, h));
                m.normal = normalize(float3(-slope.x * 0.55, 1.0, -slope.y * 0.55));
                m.rough = 0.13; m.metal = 0.0; m.ao = 1.0; m.thin = 0.0;
                m.glow = float3(0.0, 0.0, 0.0);
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                return float4(ArtOut(SaberShine(m, i.world, v, m.normal, 1.0)), there * 0.97);
            }
            ENDCG
        }
    }
    Fallback Off
}
