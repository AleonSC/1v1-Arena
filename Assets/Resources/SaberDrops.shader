// Blood in the air in Saber Duel's hard mode: drops, mist and steam. Scripts/Scenarios/SaberDuel/SaberGore.cs builds the mesh.
Shader "Arena/Saber Drops"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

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
            #include "SaberBlood.cginc"

            // uv: xy across it, -1..1, z: random, w: how old (0..1). color: r kind (0 drop, 0.5 mist, 1 steam)
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 light : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1.0));
                o.uv = v.uv;
                o.light = float4(BloodLight(world), v.color.r);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 u = i.uv.xy;
                float3 light = i.light.rgb;
                float kind = i.light.w, seed = i.uv.z, age = i.uv.w;
                if (kind < 0.25)
                {
                    u.x /= lerp(0.3, 1.0, smoothstep(-1.0, 0.7, u.y)); // thin behind
                    float r = length(u), soft = max(fwidth(r), 0.02), z = sqrt(saturate(1.0 - r * r));
                    float shine = pow(max(dot(float3(u, z), normalize(float3(-0.3, 0.55, 0.75))), 0.0), 22.0);
                    float3 c = float3(0.2, 0.0035, 0.004) * light * ((0.3 + 0.7 * z) * 0.62) + float3(0.013, 0.0002, 0.0003) + light * (shine * 0.07);
                    return float4(ArtOut(c), smoothstep(1.0, 1.0 - soft * 1.5, r));
                }
                float a = saturate(1.0 - length(u));
                a *= a;
                if (kind < 0.75)
                {
                    a *= 0.35 + 0.9 * BloodNoise(float3(u * 3.0 + seed * 9.0, age * 2.0));
                    return float4(ArtOut(float3(0.22, 0.006, 0.006) * (light * 0.45 + 0.12)), saturate(a * 0.5 * (1.0 - age) * (1.0 - age)));
                }
                a *= BloodNoise(float3(u * 2.4 + seed * 9.0, age * 1.5 + seed));
                return float4(ArtOut(float3(0.16, 0.15, 0.15) * (light * 0.3 + 0.08)), saturate(a * 0.5 * smoothstep(0.0, 0.15, age) * (1.0 - age)));
            }
            ENDCG
        }
    }
    Fallback Off
}
