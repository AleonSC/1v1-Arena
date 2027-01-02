// The inside of something solid: next to black, so that it hides the lines behind it.
Shader "Arena/LaserFill"
{
    Properties { _How ("In front of everything (z)", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _How;
            struct v2f { float4 pos : SV_POSITION; float3 col : TEXCOORD0; };

            v2f vert (float4 at : POSITION, float4 ink : TEXCOORD0)
            {
                v2f o;
                o.pos = mul(UNITY_MATRIX_VP, float4(at.xyz, 1));
                if (_How.z > 0.5)
                {
                    #if defined(UNITY_REVERSED_Z)
                    o.pos.z = o.pos.w * 0.97 + 0.03 * o.pos.z;
                    #else
                    o.pos.z = -o.pos.w + 0.03 * (o.pos.z + o.pos.w);
                    #endif
                }
                o.col = ink.rgb;
                return o;
            }

            float4 frag (v2f i) : SV_Target { return float4(i.col, 1); }
            ENDCG
        }
    }
}
