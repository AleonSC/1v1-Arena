// The last thing that happens to Short Circuit's picture: a little darker towards its corners, and black between the workbench and the track.
Shader "Hidden/Arena/Rc Page"
{
    Properties { _MainTex ("", 2D) = "white" {} _Page ("How much of it is there, how dark the corners are", Vector) = (1, 0.2, 0, 0) }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Page;
            float4 frag(v2f_img i) : SV_Target
            {
                float2 q = i.uv - 0.5;
                float3 c = tex2D(_MainTex, i.uv).rgb * (1.0 - _Page.y * smoothstep(0.12, 0.62, dot(q, q) * 1.35)) * _Page.x;
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
