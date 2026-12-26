// The last step: big pixels, few colours with a pattern in between them, and a tape that has been played too often. See GodsFilm.cs.
Shader "Hidden/Arena/GodsFilm"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Gods.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Film; // x: how many shades of each colour, y: how much the tape is worn, z: the time, w: how dark it has become, 0 to 1
            float4 _Grid; // xy: how many big pixels there are

            half3 Pixel(float2 at) { return Old(tex2Dlod(_MainTex, float4((floor(at) + 0.5) / _Grid.xy, 0, 0)).rgb); }
            float Any(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233)) + _Film.z * 3.7) * 43758.5453); }

            half4 frag (v2f_img i) : SV_Target
            {
                float2 at = i.uv * _Grid.xy, here = floor(at);
                // Now and then a few lines slip
                float line_ = here.y, slip = step(0.9965, Any(float2(floor(line_ / 5), 1.7))) * _Film.y;
                at.x += slip * (Any(float2(line_, 3)) * 3 - 1.5);
                half3 c = Pixel(at);
                // Colours run a pixel to the side, brightness only half as much
                half3 l = Pixel(at - float2(1, 0)), r = Pixel(at + float2(1, 0));
                half3 soft = (l + c * 2 + r) * 0.25;
                half y = dot(c, half3(0.3, 0.59, 0.11)) * 0.80 + dot(soft, half3(0.3, 0.59, 0.11)) * 0.20, ys = dot(soft, half3(0.3, 0.59, 0.11));
                c = lerp(c, soft - ys + y, 0.55 * _Film.y + 0.25);
                // Old and yellow: the blacks are olive, the whites are cream
                y = dot(c, half3(0.3, 0.59, 0.11));
                c = lerp(half3(y, y, y), c, 0.90);
                c = c * half3(1.02, 1.0, 0.90) + half3(0.034, 0.036, 0.016) * saturate(1 - y * 1.4);
                float2 p = i.uv - 0.5;
                c *= 1 - 0.75 * dot(p, p);
                c *= 1 - _Film.w;
                c += (Any(here) - 0.5) * 0.030 * _Film.y;
                // Fifteen bits, and the console's own pattern
                float2 q = fmod(here, 4);
                float4 row = q.y < 1 ? float4(0, 8, 2, 10) : q.y < 2 ? float4(12, 4, 14, 6) : q.y < 3 ? float4(3, 11, 1, 9) : float4(15, 7, 13, 5);
                float d = (q.x < 1 ? row.x : q.x < 2 ? row.y : q.x < 3 ? row.z : row.w) / 16 - 0.47;
                c = floor(saturate(c) * _Film.x + 0.5 + d) / _Film.x;
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
