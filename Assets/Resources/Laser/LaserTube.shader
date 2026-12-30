// The tube the picture is on: it glows on for a moment, the bright lines light up the glass, and it bulges. See LaserTube.cs.
Shader "Arena/LaserTube"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    sampler2D _Old;
    sampler2D _Glow1;
    sampler2D _Glow2;
    sampler2D _Glow3;
    float4 _Step; // for the blur: one pixel to the side
    float4 _Tone; // how much of the last picture is left, out of the game, just hit, how far it bulges
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass // 0: what is still glowing
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target { return float4(max(tex2D(_MainTex, i.uv).rgb, tex2D(_Old, i.uv).rgb * _Tone.x - 0.002), 1); }
            ENDCG
        }
        Pass // 1: blur, one way
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float2 a = _Step.xy * 1.385, b = _Step.xy * 3.23;
                float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
                c += (tex2D(_MainTex, i.uv + a).rgb + tex2D(_MainTex, i.uv - a).rgb) * 0.316;
                c += (tex2D(_MainTex, i.uv + b).rgb + tex2D(_MainTex, i.uv - b).rgb) * 0.07;
                return float4(c, 1);
            }
            ENDCG
        }
        Pass // 2: all of it, on the glass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                p *= 1 + _Tone.w * float2(0.016, 0.028) * p.yx * p.yx;
                float2 q = p * 0.5 + 0.5, edge = smoothstep(0, 0.004, q) * smoothstep(0, 0.004, 1 - q);
                float3 c = tex2D(_MainTex, q).rgb * 1.25 + tex2D(_Glow1, q).rgb * 0.75 + tex2D(_Glow2, q).rgb * 0.75 + tex2D(_Glow3, q).rgb * 0.8 + float3(0.005, 0.007, 0.014);
                c = lerp(c, dot(c, 0.35) * float3(1, 0.3, 0.35), _Tone.y * 0.75);
                c += float3(1, 0.08, 0.12) * _Tone.z * pow(length(p) * 0.72, 3);
                c = (1 - exp(-c * 1.9)) * edge.x * edge.y;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = pow(c, 2.2);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
