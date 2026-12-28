// The giant's laser: a thin white-hot line with a glow round it, and dust that drifts through. Across it goes uv.y, 0 to 1.
Shader "SmallTown/Beam"
{
    Properties { _Color ("Colour, and how strong", Vector) = (1, 0.35, 0.1, 1) }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+20" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "Town.cginc"
            float4 _Color;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float off = abs(i.uv.y * 2.0 - 1.0), core = smoothstep(0.20, 0.05, off), glow = pow(saturate(1.0 - off), 2.5);
                float dust = 0.65 + 0.7 * Noise(i.world * 1.3 + float3(0.0, _TownEye.z * 2.0, 0.0));
                return float4((_Color.rgb * glow * 0.55 * dust + float3(1.0, 0.86, 0.70) * core) * saturate(_Color.a), 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
