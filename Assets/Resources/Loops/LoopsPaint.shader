// Turns the ship into brush strokes, before anybody is drawn into it: each spot takes the colour of whichever corner round it is
// most of one colour. Edges stay sharp but lose their straightness.
Shader "Hidden/LoopsPaint"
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
            float4 _Paint; // how far a stroke reaches in pixels, how much the edges wander, -, -

            #define LOOK(x, y) { float3 c = tex2Dlod(_MainTex, float4(uv + float2(x, y) * way * s, 0, 0)).rgb; sum += c; sq += c * c; }
            float4 frag (v2f_img i) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy, cell = i.uv / px / 900.0 * (900.0 * px.y);
                cell.x *= 1.0;
                float2 at = i.uv * float2(px.y / px.x, 1.0) * 2.6;
                float3 b = tex2Dlod(_LoopsBrush, float4(at, 0, 0)).rgb, e = tex2Dlod(_LoopsBrush, float4(at.yx * 2.1 + 0.37, 0, 0)).rgb;
                float2 uv = i.uv + (float2(b.b, e.b) - 0.5) * px * _Paint.y;
                float3 best = 0; float least = 1e9;
                for (int k = 0; k < 4; k++)
                {
                    float2 way = float2(k & 1 ? 1 : -1, k & 2 ? 1 : -1), s = px * _Paint.x;
                    float3 sum = 0, sq = 0;
                    LOOK(0, 0) LOOK(1, 0) LOOK(2, 0) LOOK(3, 0)
                    LOOK(0, 1) LOOK(1, 1) LOOK(2, 1) LOOK(3, 1)
                    LOOK(0, 2) LOOK(1, 2) LOOK(2, 2)
                    LOOK(0, 3) LOOK(1, 3)
                    sum /= 13.0; sq = abs(sq / 13.0 - sum * sum);
                    float d = sq.r + sq.g + sq.b;
                    if (d < least) { least = d; best = sum; }
                }
                return float4(best * (0.965 + 0.07 * e.r), 1);
            }
            ENDCG
        }
    }
}
