// Somebody shown by a pulse in The Curse: they glow through walls. CurseModels.Puppet.Echo puts it on.
Shader "Arena/Curse Echo"
{
    Properties
    {
        _Echo ("Light, how much", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Blend One One
            ZWrite Off ZTest Always

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "ArenaArt.cginc"
            #include "CurseLit.cginc"

            float4 _Echo;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag(v2f i) : SV_Target { return float4(CurseGhost(i.world, _WorldSpaceCameraPos, i.normal, _Echo), 1.0); }
            ENDCG
        }
    }
    Fallback Off
}
