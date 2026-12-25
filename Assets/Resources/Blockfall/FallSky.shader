// What is behind everything: the haze over the shaft, with a slow drift in it.
Shader "Blockfall/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Fall.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 150.0, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                float2 flat = way.xz / (max(way.y, 0.0) + 0.15);
                float drift = Fbm(float3(flat * 1.6 + _FallTime.x * 0.03, _FallTime.x * 0.02));
                return FallOut(FallGlow(way) * (0.93 + 0.14 * drift), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
