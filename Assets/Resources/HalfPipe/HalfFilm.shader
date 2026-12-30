// Makes the picture out of the film: its light is spread five times, each time twice as wide, and laid over it.
Shader "Hidden/Arena/HalfPipe/Film"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _B0, _B1, _B2, _B3, _B4;
        float4 _HalfC[2], _Step, _Out; // _Out: a pixel, 1 where Unity wants real light, how white it all is

        // Whose light it is, is in its sign
        float3 Glow(float2 u) { float a = tex2Dlod(_MainTex, float4(u, 0.0, 0.0)).a; return max(a, 0.0) * _HalfC[0].rgb + max(-a, 0.0) * _HalfC[1].rgb; }
        ENDCG

        Pass // 0: across, from the film
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 u = i.uv, d = _Step.xy;
                return float4(Glow(u) * 0.227 + (Glow(u + d * 1.385) + Glow(u - d * 1.385)) * 0.316 + (Glow(u + d * 3.231) + Glow(u - d * 3.231)) * 0.0703, 1.0);
            }
            ENDCG
        }
        Pass // 1: from there on
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float3 At(float2 u) { return tex2Dlod(_MainTex, float4(u, 0.0, 0.0)).rgb; }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 u = i.uv, d = _Step.xy;
                return float4(At(u) * 0.227 + (At(u + d * 1.385) + At(u - d * 1.385)) * 0.316 + (At(u + d * 3.231) + At(u - d * 3.231)) * 0.0703, 1.0);
            }
            ENDCG
        }
        Pass // 2: the picture
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float3 Film(float2 u) { return min(tex2Dlod(_MainTex, float4(u, 0.0, 0.0)).rgb, 3.0); }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 u = i.uv, o = _Out.xy * 0.25;
                float3 c = (Film(u - o) + Film(u + float2(o.x, -o.y)) + Film(u + float2(-o.x, o.y)) + Film(u + o)) * 0.25;
                float3 g = (tex2Dlod(_B0, float4(u, 0.0, 0.0)).rgb * 0.5 + tex2Dlod(_B1, float4(u, 0.0, 0.0)).rgb * 0.45) * 0.18
                    + (tex2Dlod(_B2, float4(u, 0.0, 0.0)).rgb + tex2Dlod(_B3, float4(u, 0.0, 0.0)).rgb + tex2Dlod(_B4, float4(u, 0.0, 0.0)).rgb) * 0.075;
                c = lerp(pow(saturate(c + g * 0.6), 1.06), float3(1.0, 1.0, 1.0), _Out.w);
                if (_Out.z > 0.5) c = c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4);
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
