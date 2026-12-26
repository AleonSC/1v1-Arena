// The last thing that happens to the picture: it was drawn on paper, it's a film of that, and sometimes the film runs backwards.
Shader "Hidden/LoopsPaper"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Loops.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Film; // how fast it runs backwards (0 to 1), how dark, how white, how much it shakes

            float4 frag (v2f_img i) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy, wide = float2(px.y / px.x, 1.0);
                float frame = _LoopsClock.y, back = _Film.x;
                float2 at = i.uv * wide * 1.7 + float2(Hash(frame), Hash(frame + 9.0));
                float3 b = tex2Dlod(_LoopsBrush, float4(at, 0, 0)).rgb;
                float unit = 1.0 / (900.0 * px.y);
                float2 uv = i.uv + (b.rb - 0.5) * px * 0.9 * unit;
                // Backwards: the picture jumps, and is torn sideways here and there
                float row = floor(i.uv.y * 26.0 + frame * 3.0), tear = step(0.80, Hash(row + frame * 1.7)) * (Hash(row * 3.0 + frame) - 0.5);
                uv += float2(tear * 0.035, (Hash(frame * 2.3) - 0.5) * 0.018) * back + (float2(Hash(frame * 1.3), Hash(frame * 2.9)) - 0.5) * 0.012 * _Film.w;
                float split = 0.0035 * back;
                float3 c = tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb;
                c = lerp(c, float3(tex2Dlod(_MainTex, float4(uv + float2(split, 0), 0, 0)).r, c.g, tex2Dlod(_MainTex, float4(uv - float2(split, 0), 0, 0)).b), step(0.001, back));
                float g = Grey(c);
                c = lerp(c, lerp(g.xxx, float3(1.0, 0.90, 0.72) * (g * 1.08 + 0.02), 0.75), back * 0.62);
                // Paper, and the paint on it
                float3 p = tex2Dlod(_LoopsBrush, float4(i.uv * wide * 1.35, 0, 0)).rgb;
                c *= 1.0 + (p.g - 0.5) * 0.17;
                c += (b.g - 0.5) * 0.028;
                // Scratches
                float line_ = abs(frac(i.uv.x * 3.0 + Hash(frame) * 7.0) - 0.5), hair = smoothstep(px.x * 3.6, px.x * 1.2, abs(line_ - 0.25)) * step(0.45, Hash(frame + floor(i.uv.x * 3.0)));
                c = lerp(c, CREAM, hair * back * 0.55);
                float2 v = abs(i.uv - 0.5) * 2.0;
                float edge = pow(saturate(max(v.x, v.y) * 0.62 + length(v) * 0.36), 7.0) + (p.r - 0.5) * 0.10 * length(v);
                c = lerp(c, INK * 0.9, saturate(edge * 0.55));
                c = lerp(c, INK * 0.35, _Film.y);
                c = lerp(c, CREAM, _Film.z);
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
