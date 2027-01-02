// From the light on the film to a picture: 15 bit colour and the dither that came with it, and then that as large as the screen.
Shader "Hidden/Arena/Manor/Film"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Other;
        float4 _State;  // how bright it all is, how much of it is static, how much is red, seconds
        float4 _Kind;   // 1: what the house sees, how many pixels there are
        float4 _Place0, _Place1, _Out; // where the one or two pictures are on the screen: from, size. 1 where Unity wants real light

        float Chance(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
        float Bayer(float2 p)
        {
            float2 a = fmod(p, 2.0), b = floor(fmod(p, 4.0) * 0.5);
            return 4.0 * (2.0 * a.x + 3.0 * a.y - 4.0 * a.x * a.y) + (2.0 * b.x + 3.0 * b.y - 4.0 * b.x * b.y);
        }
        // Every pixel has the same size to the eye, also where the screen can't be divided by 240
        float4 Fine(float2 u, float2 each)
        {
            float2 p = u * _Kind.yz, m = floor(p) + 0.5, d = p - m, edge = max(0.5 - each * 0.5, 0.0);
            d = clamp((d - clamp(d, -edge, edge)) / max(each, 1e-4), -0.5, 0.5);
            return float4((m + d) / _Kind.yz, 0.0, 0.0);
        }
        ENDCG

        Pass // 0: on the film
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 px = floor(i.uv * _Kind.yz), u = (px + 0.5) / _Kind.yz;
                float stat = _State.y, t = _State.w;
                if (stat > 0.0) u.x = frac(u.x + (Chance(float2(floor(px.y / 3.0), floor(t * 24.0))) - 0.5) * 0.35 * stat);
                float3 c = tex2Dlod(_MainTex, float4(u, 0.0, 0.0)).rgb * 1.75;
                c = pow(saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14)), 1.0 / 2.2);
                float l = dot(c, float3(0.3, 0.59, 0.11));
                if (_Kind.x > 0.5) c = lerp(c, l, 0.38) * float3(0.9, 1.06, 0.94) * (fmod(px.y, 2.0) < 1.0 ? 1.0 : 0.93);
                else c = lerp(c, c * c * (3.0 - 2.0 * c), 0.35);
                float2 q = i.uv - 0.5;
                c *= 1.0 - dot(q, q) * (_Kind.x > 0.5 ? 0.9 : 0.6);
                c = lerp(c, float3(l * 0.9 + 0.1, l * 0.1, l * 0.06), _State.z);
                if (stat > 0.0) c = lerp(c, Chance(px + floor(t * 30.0)) * float3(0.5, 0.62, 0.5), stat * 0.75);
                return float4(floor(c * _State.x * 31.0 + (Bayer(px) + 0.5) / 16.0) / 31.0, 1.0);
            }
            ENDCG
        }
        Pass // 1: on the screen
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            float4 frag(v2f_img i) : SV_Target
            {
                float2 a = (i.uv - _Place0.xy) / _Place0.zw, b = (i.uv - _Place1.xy) / max(_Place1.zw, 1e-4), each = _Kind.yz * _Out.xy / _Place0.zw;
                float3 c = 0.0;
                if (all(a > 0.0) && all(a < 1.0)) c = tex2Dlod(_MainTex, Fine(a, each)).rgb;
                else if (_Place1.z > 0.0 && all(b > 0.0) && all(b < 1.0)) c = tex2Dlod(_Other, Fine(b, each)).rgb;
                if (_Out.z > 0.5) c = lerp(c / 12.92, pow((c + 0.055) / 1.055, 2.4), step(0.04045, c));
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
