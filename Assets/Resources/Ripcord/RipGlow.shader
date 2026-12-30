// Everything made of light, drawn with hard edges: a colour, and white where it's hottest. RipGlow.cs builds the mesh from single
// points; they are turned to face the camera here.
//   vertex = the point.  color.rgb = colour, color.a = how it is put up: 0 faces the camera, 0.5 is drawn out along axis, 1 lies across axis
//   uv = where in the shape (-1..1), how much of it is there, kind.  uv1 = axis (for 1: straight out of it), size
//   uv2 = seed, age (0..1), 1 for what you can see through (the picture's alpha stays what it was there), the length over the width
Shader "Arena/Ripcord Glow"
{
    CGINCLUDE
    #include "Rip.cginc"

    struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 axis : TEXCOORD1; float4 more : TEXCOORD2; };
    struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; float3 color : COLOR; };

    v2f Put(appdata v, float veil)
    {
        v2f o;
        float3 p = v.vertex.xyz, side, up;
        if (v.color.a < 0.25)
        {
            // Turned a little, each its own way.
            float s = sin(v.more.x * 6.283), c = cos(v.more.x * 6.283);
            side = UNITY_MATRIX_V[0].xyz * c + UNITY_MATRIX_V[1].xyz * s;
            up = UNITY_MATRIX_V[1].xyz * c - UNITY_MATRIX_V[0].xyz * s;
        }
        else if (v.color.a < 0.75)
        {
            side = cross(normalize(v.axis.xyz + float3(0, 1e-5, 0)), _WorldSpaceCameraPos - p);
            side /= max(length(side), 1e-4);
            up = 0; // the two ends are points of their own
        }
        else
        {
            float3 out_ = normalize(v.axis.xyz + float3(1e-5, 0, 0));
            side = normalize(cross(out_, abs(out_.y) < 0.9 ? float3(0, 1, 0) : float3(1, 0, 0)));
            up = cross(side, out_);
        }
        p += (side * v.uv.x + up * v.uv.y) * v.axis.w;
        o.pos = abs(v.more.z - veil) < 0.5 ? mul(UNITY_MATRIX_VP, float4(p, 1)) : float4(2, 2, 2, 1);
        o.uv = v.uv; o.more = v.more; o.color = v.color.rgb;
        return o;
    }

    float Cells(float2 p) // how near the edge of a six-sided cell: 0 in its middle, 1 on it
    {
        float2 s = float2(1, 1.7320508), a = (frac(p / s) - 0.5) * s, b = (frac(p / s + 0.5) - 0.5) * s;
        float2 g = abs(dot(a, a) < dot(b, b) ? a : b);
        return max(dot(g, s * 0.5), g.x) * 2;
    }

    // Its colour, and how much it covers.
    float4 Drawn(v2f i)
    {
        float2 p = i.uv.xy;
        float d = length(p), kind = i.uv.w, seed = i.more.x, age = i.more.y, t = _RipTime.x, full = saturate(i.uv.z), w = fwidth(d) + 1e-4, a = 0, hot = 0, soft = 1;
        if (kind < 0.5) { a = 1 - Over(d, 0.92, w); hot = 1 - Over(d, 0.55, w); }                                     // 0 a speck
        else if (kind < 1.5)                                                                                            // 1 a spark, a streak: widest near its head
        {
            float y = p.y * 0.5 + 0.5, wide = y * (1 - smoothstep(0.82, 1.0, y)) * 1.15, x = abs(p.x), s = fwidth(p.x) + 1e-4;
            a = 1 - Over(x, wide, s); hot = 1 - Over(x, wide * 0.5, s);
        }
        else if (kind < 2.5) { float wide = 0.095 * (1 - age) + 0.012; a = Over(d, 0.97 - wide * 2, w) * (1 - Over(d, 0.97, w)); hot = Over(d, 0.97 - wide * 1.45, w) * (1 - Over(d, 0.97 - wide * 0.55, w)); } // 2 a ring
        else if (kind < 3.5) { float x = abs(p.x), s = fwidth(p.x) + 1e-4; a = 1 - Over(x, 0.95, s); hot = 1 - Over(x, 0.46 * p.y, s); }  // 3 a trail: p.y is how much of it is left
        else if (kind < 4.5)                                                                                            // 4 a gust: strokes of a brush, bent like a fan
        {
            float2 q = p * float2(1, 1.25) + float2(0, 0.55);
            float r = length(q), way = p.x * 1.02;
            [unroll] for (int k = 0; k < 4; k++)
            {
                float at = 0.92 - k * 0.17 - 0.05 * Hash(float2(seed * 91, k)), mid = (Hash(float2(seed * 57 + 3, k)) - 0.5) * 0.9 * step(0.5, k), long_ = lerp(0.92, 0.42, saturate(k * 0.4));
                float thick = (k == 0 ? 0.062 : 0.034) * saturate(1 - abs(way - mid) / long_);
                float off = abs(r - at), s = fwidth(r) + 1e-4;
                a = max(a, (1 - Over(off, thick, s)) * step(0.004, thick) * step(-0.62, p.y));
                hot = max(hot, (1 - Over(off, thick * 0.45, s)) * step(0.004, thick) * step(-0.62, p.y));
            }
            soft = 0.9;
        }
        else if (kind < 5.5)                                                                                            // 5 where something is hit: a jagged star
        {
            float turn = atan2(p.y, p.x) / 6.2831853 + 0.5, n = 13, s = frac(turn * n + seed), cell = floor(turn * n + seed), tip = 0.62 + 0.38 * Hash(float2(fmod(cell, n), floor(seed * 97)));
            float edge = lerp(0.34, tip, pow(abs(s - 0.5) < 0.5 ? 1 - abs(s - 0.5) * 2 : 0, 1.7));
            a = 1 - Over(d, edge, w * 2); hot = 1 - Over(d, edge * 0.66, w * 2);
        }
        else if (kind < 6.5)                                                                                            // 6 a shell of cells
        {
            float bulge = sqrt(saturate(1 - d * d));
            float2 q = p / (0.45 + 0.55 * bulge) * 3.1;
            float cell = Cells(q + float2(0, t * 0.12)), wave = smoothstep(0.55, 0.62, 0.5 + 0.5 * sin(p.y * 7 - t * 7)), there = 1 - Over(d, 0.985, w);
            float rim = Over(d, 0.93, w), line_ = Over(cell, 0.90, fwidth(cell) + 1e-3);
            a = there * max(rim, max(line_ * (0.55 + 0.35 * wave), 0.16 + 0.12 * wave)); hot = max(Over(d, 0.955, w), line_ * wave * 0.8);
        }
        else                                                                                                            // 7 a glint: four points
        {
            float star = max(1 - abs(p.x) - abs(p.y) * 14 * (abs(p.x) + 0.06), 1 - abs(p.y) - abs(p.x) * 14 * (abs(p.y) + 0.06)), s = fwidth(star) + 1e-4;
            a = Over(star, 0.02, s); hot = Over(star, 0.30, s);
        }
        half3 c = lerp(i.color, lerp(i.color, half3(1, 1, 1), 0.92), hot);
        return float4(c, saturate(a) * full * soft);
    }
    ENDCG

    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass // what you can see through
        {
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            v2f vert(appdata v) { return Put(v, 1); }
            half4 frag(v2f i) : SV_Target { float4 c = Drawn(i); clip(c.a - 0.004); return Out(c.rgb, c.a); }
            ENDCG
        }
        Pass
        {
            Blend One OneMinusSrcAlpha, Zero One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            v2f vert(appdata v) { return Put(v, 0); }
            half4 frag(v2f i) : SV_Target { float4 c = Drawn(i); clip(c.a - 0.004); return half4(Out(c.rgb, 1).rgb * c.a, c.a); }
            ENDCG
        }
        Pass // and that it is light: a spot is or it isn't, or the soft edges would pass for something else that wants a line round it
        {
            Blend Zero One, One Zero
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            v2f vert(appdata v) { return Put(v, 0); }
            half4 frag(v2f i) : SV_Target { clip(Drawn(i).a - 0.5); return 1; }
            ENDCG
        }
    }
    Fallback Off
}
