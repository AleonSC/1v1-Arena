// What the stage lies on: dark metal, and two strips of light round it (uv.x: how bright).
Shader "Arena/Dress Base"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };
            v2f vert(appdata_base v) { v2f o; o.world = v.vertex.xyz; o.normal = v.normal; o.uv = v.texcoord.xy; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); return o; }
            float4 frag(v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                return float4(i.uv.x > 0.0 ? Hue(i.world.x / 13.0 + 0.5) * i.uv.x : float3(0.0021, 0.0027, 0.0048) * Soft(n) + 0.03 * Around(reflect(-v, n), 0.35), 1.0);
            }
            ENDCG
        }
    }
}
