// The mirrors: a picture taken by a camera of their own (CauseMirrors.cs), with a dark rim.
Shader "Cause/Mirror"
{
    Properties { _MainTex ("What is behind", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert(appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                float2 q = abs(i.uv - 0.5) * 2.0;
                return float4(c * (max(q.x, q.y) > 0.95 ? 0.30 : 1.0), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
