// A glowing line, as the beam of a vector monitor draws it: brightest where it stops for a moment, at both ends. Every line is four corners
// at its two ends, pulled apart here so that it is as wide on the screen near by as it is far away. See LaserPen.cs.
Shader "Arena/LaserLine"
{
    Properties
    {
        _How ("Flat, fades far off, in front of everything, dots", Vector) = (0, 0, 0, 0.7)
        _Page ("How large the page is, for flat ones", Vector) = (1920, 1080, 0, 0)
        [HideInInspector] _Test ("Depth", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One One
            Cull Off
            ZWrite Off
            ZTest [_Test]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _How, _Page;
            static const float Near = 0.06;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 col : TEXCOORD0;
                float2 at : TEXCOORD1; // pixels along the line, and beside it
                float3 line_ : TEXCOORD2; // how long and how wide it is in pixels, and how strong its dots are
            };

            // here: this end. there: the other end, and which corner this is. ink: the colour, and how wide it is
            v2f vert (float4 here : POSITION, float4 there : TEXCOORD0, float4 ink : TEXCOORD1)
            {
                v2f o;
                float last = there.w > 1.5 ? 1 : 0, side = there.w - 2 * last > 0.5 ? 1 : -1;
                float3 a = lerp(here.xyz, there.xyz, last), b = lerp(there.xyz, here.xyz, last);
                float4 p, q;
                float2 size = _ScreenParams.xy;
                float px = max(0.62, size.y / 1080), dim = 1;
                if (_How.x > 0.5)
                {
                    size = _Page.xy; px = 1;
                    p = float4(a.xy / size * 2 - 1, 0.5, 1); q = float4(b.xy / size * 2 - 1, 0.5, 1);
                    float up = -_ProjectionParams.x; // the page is written from the top down
                    p.y *= up; q.y *= up;
                }
                else
                {
                    float u = mul(UNITY_MATRIX_VP, float4(a, 1)).w, v = mul(UNITY_MATRIX_VP, float4(b, 1)).w;
                    if (u < Near && v < Near) { o.pos = float4(2, 2, 2, 1); o.col = 0; o.at = 0; o.line_ = float3(1, 1, 0); return o; }
                    if (u < Near) { a = lerp(b, a, (v - Near) / (v - u)); u = Near; }
                    else if (v < Near) { b = lerp(a, b, (u - Near) / (u - v)); v = Near; }
                    dim = lerp(1, exp(-(last > 0.5 ? v : u) / 46), _How.y);
                    // A hair nearer than the solid thing whose edge it is
                    a = lerp(_WorldSpaceCameraPos, a, 0.9965 - 0.004 / u); b = lerp(_WorldSpaceCameraPos, b, 0.9965 - 0.004 / v);
                    p = mul(UNITY_MATRIX_VP, float4(a, 1)); q = mul(UNITY_MATRIX_VP, float4(b, 1));
                }
                float2 s = p.xy / p.w * size * 0.5, t = q.xy / q.w * size * 0.5, d = t - s;
                float len = length(d), wide = ink.w * px, reach = wide * 2.6 + 1;
                d = len > 1e-4 ? d / len : float2(1, 0);
                o.pos = last > 0.5 ? q : p;
                o.pos.xy += (d * (last * 2 - 1) + float2(-d.y, d.x) * side) * reach / size * 2 * o.pos.w;
                if (_How.z > 0.5)
                {
                    #if defined(UNITY_REVERSED_Z)
                    o.pos.z = o.pos.w * 0.97 + 0.03 * o.pos.z;
                    #else
                    o.pos.z = -o.pos.w + 0.03 * (o.pos.z + o.pos.w);
                    #endif
                }
                o.col = ink.rgb * dim;
                o.at = float2(last > 0.5 ? len + reach : -reach, side * reach);
                o.line_ = float3(len, wide, _How.w);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float len = i.line_.x, wide = max(i.line_.y, 0.75), x = i.at.x - clamp(i.at.x, 0, len), end = min(abs(i.at.x), abs(i.at.x - len)), y = i.at.y * i.at.y;
                float glow = exp(-(x * x + y) / (wide * wide) * 1.15) + exp(-(end * end + y) / (wide * wide * 1.7)) * i.line_.z;
                return float4(i.col * glow * min(1, i.line_.y / 0.75), 0);
            }
            ENDCG
        }
    }
}
