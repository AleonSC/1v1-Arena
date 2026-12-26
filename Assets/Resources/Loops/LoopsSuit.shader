// Whoever is in the ship. The newest is a finished drawing: two tones, a rim of light and a thick line. The older they are the less
// is left of it: flat colour, then a blank sheet with some hatching, then coloured pencil, then next to nothing (LoopsPencil.shader).
Shader "Arena/LoopsSuit"
{
    Properties
    {
        _Digits ("Digits", 2D) = "black" {}
        _Tint ("Whose", Color) = (1, 0, 0, 1)
        _Age ("Age", Float) = 0
        _Number ("Number", Float) = 1
        _Gone ("Rubbed out", Float) = 0
        _Glow ("Lights up", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _Over ("Which spots it may cover", Float) = 8
        [Enum(UnityEngine.Rendering.StencilOp)] _Keep ("What it does with them", Float) = 0
    }
    CGINCLUDE
    #include "Loops.cginc"
    sampler2D _Digits;
    float4 _Tint;
    float _Age, _Number, _Gone, _Glow;
    float4x4 _Lies; // how it lies in its file
    // color: what it's made of (cloth, white, visor), and how much of the second bone; uv: where the number goes; uv1: which bones
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };

    // How much of them isn't there
    float Less() { return max(_Gone, InTheWay(_Age)); }

    void Place(appdata v, out float3 rest, out float3 at, out float3 n)
    {
        rest = mul(_Lies, float4(v.vertex.xyz, 1)).xyz;
        at = rest; n = mul((float3x3)_Lies, v.normal);
        Bend(at, n, v.uv1, v.color.a);
        // Rubbed out it smears
        at += (Hash3(floor(rest.y * 14.0) + floor(rest.x * 9.0) * 7.0) - 0.5) * float3(0.5, 0.25, 0.5) * _Gone * _Gone;
        // An old drawing doesn't keep still
        at += (Hash3(floor(rest.y * 5.0) + _LoopsClock.y * 3.0) - 0.5) * 0.012 * saturate(_Age - 1.5);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Transparent-350" "RenderType" = "Transparent" }
        // The two who are played are always in front of whoever they once were: they mark where they are, and the others keep off
        Stencil { Ref 32 ReadMask 32 WriteMask 32 Comp [_Over] Pass [_Keep] }
        // Where it is, for those one can't see through
        Pass
        {
            ColorMask 0
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float4 rest : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o; float3 rest, at, n; Place(v, rest, at, n);
                o.pos = _Age < 2.6 ? mul(UNITY_MATRIX_VP, float4(at, 1)) : float4(0, 0, -9, 1);
                o.rest = float4(rest, Less());
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_LoopsBrush, i.rest.xy * 1.7 + i.rest.z).r - i.rest.w * 1.02 + 0.01);
                return 0;
            }
            ENDCG
        }
        // The colours
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float4 rest : TEXCOORD0; float3 at : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; float2 pack : TEXCOORD3; };
            v2f vert (appdata v)
            {
                v2f o; float3 rest; Place(v, rest, o.at, o.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.at, 1));
                o.rest = float4(rest, Less()); o.color = v.color; o.pack = v.uv;
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), see = normalize(_WorldSpaceCameraPos - i.at);
                float front = dot(n, see), edge = fwidth(front) + 1e-4;
                float3 brush = tex2D(_LoopsBrush, i.rest.xy * 1.7 + i.rest.z).rgb;
                clip(brush.r - i.rest.w * 1.02 + 0.01);
                float cloth = i.color.r, white = i.color.g, visor = i.color.b, dark = 1.0 - max(max(saturate(cloth * 1.6), white), visor);
                float3 tint = _Tint.rgb * lerp(0.62, 1.0, saturate(cloth * 2.6 - 1.6));
                float3 own = tint * saturate(cloth * 1.6) + float3(0.93, 0.91, 0.85) * white + float3(0.10, 0.125, 0.25) * visor + float3(0.13, 0.13, 0.20) * dark;

                float3 round, key, rim; Zone(i.at.z, round, key, rim);
                float lean = dot(n, KEY) + (brush.r - 0.5) * 0.14, lit = smoothstep(0.02, 0.05, lean), deep = smoothstep(-0.62, -0.58, lean);
                float3 colour = Linear(own), bright = key + round, dim = round * 1.25 + key * 0.10;
                float back = smoothstep(0.50, 0.56, 1.0 - front) * smoothstep(0.10, 0.16, dot(n, normalize(float3(0.25 * sign(i.at.x), 0.30, 1.0))));
                float spark = smoothstep(0.955, 0.965, dot(n, normalize(KEY + see * 0.8))) * (white + visor + cloth * 0.35);

                // 0: finished
                float3 c0 = Paint(colour * lerp(dim * lerp(0.62, 1.0, deep), bright, lit) * 1.12);
                c0 = lerp(c0, Paint(colour * 0.35 + rim * (0.55 + 0.45 * Grey(colour))), back * 0.92);
                c0 = lerp(c0, 1.0, spark * 0.55);
                float sky = smoothstep(0.02, 0.03, frac(dot(n, float3(0.9, 1.3, 0.2)) * 0.8 + 0.18) - 0.62) * visor;
                c0 = lerp(c0, float3(0.46, 0.62, 0.86) * lerp(0.7, 1.0, lit), sky * 0.75);
                // 1: only coloured in
                float even = Grey(bright) * 0.86;
                float3 c1 = Paint(Linear(lerp(own, 0.86, 0.13)) * lerp(bright, even.xxx, 0.35) * 0.82) * (0.94 + 0.12 * brush.g);
                // 2: a blank sheet, hatched where it would be dark
                float h = dot(i.rest.xyz, float3(26.0, 32.0, 14.0)) + (brush.b - 0.5) * 1.6 + _LoopsClock.y * 0.37, line_ = abs(frac(h) - 0.5) * 2.0;
                float shade = smoothstep(0.30, -0.65, lean), hatch = smoothstep(1.02 - shade * 0.72, 1.12 - shade * 0.72, line_ + 0.10) * step(0.05, shade);
                float3 paper = CREAM * lerp(1.0, 0.86, saturate(dark + visor * 0.8)) * (0.93 + 0.14 * brush.g);
                float3 pen = lerp(_Tint.rgb, float3(0.16, 0.14, 0.26), 0.16), sheet = Paint(Linear(paper) * lerp(bright, even.xxx, 0.5) * 0.95);
                float3 c2 = lerp(sheet, pen, hatch * 0.85);
                // 3 and more: pencil on nothing, and one sees all of it at once
                float3 light = saturate(lerp(_Tint.rgb, 1.0, 0.36) * 1.12);
                float rubbed = 0.45 + 0.75 * brush.r, rimmed = (1.0 - smoothstep(1.0, 2.6, front / edge)) * rubbed;
                float crossed = smoothstep(0.55, 0.75, line_) * shade;

                float w1 = saturate(_Age), w2 = saturate(_Age - 1.0), w3 = saturate(_Age - 2.0), w4 = saturate(_Age - 3.0), w5 = saturate((_Age - 4.0) * 0.25);
                float3 c = lerp(lerp(lerp(c0, c1, w1), c2, w2), light, w3);
                float a3 = saturate(0.17 + 0.42 * crossed * rubbed + 0.80 * rimmed), a4 = saturate(0.045 + 0.10 * crossed * rubbed + 0.62 * rimmed) * lerp(1.0, 0.55, w5);
                float a = lerp(lerp(1.0, a3, w3), a4, w4);

                // Which time round this one is from
                if (i.pack.x > -1.0 && dot(i.normal, i.normal) > 0.2)
                {
                    float2 u = (i.pack - 0.5) * 1.75 + 0.5;
                    float inside = step(0.0, u.x) * step(u.x, 1.0) * step(0.0, u.y) * step(u.y, 1.0);
                    float d = tex2Dlod(_Digits, float4((clamp(_Number, 0.0, 9.0) + clamp(u.x, 0.02, 0.98)) / 10.0, u.y, 0, 0)).r, w = fwidth(u.y) * 5.5 + 0.01;
                    float ink = inside * smoothstep(0.5 - w * 0.5, 0.5 + w * 0.5, d);
                    float hollow = inside * smoothstep(0.42 - w * 0.5, 0.42 + w * 0.5, d) * (1.0 - ink);
                    c = lerp(c, lerp(lerp(INK, pen, w2), light, w3), max(ink * (1.0 - 0.6 * w3), hollow * w3 * 0.6));
                    a = max(a, (ink * 0.5 + hollow * 0.5) * w3 * lerp(1.0, 0.5, w4));
                }
                c = lerp(c, lerp(saturate(_Tint.rgb * 1.3 + 0.25), 1.0, 0.4), _Glow * (0.35 + 0.65 * smoothstep(0.4, 0.7, 1.0 - front)));
                // The rubber leaves a pale edge
                c = lerp(c, CREAM, smoothstep(0.12, 0.02, brush.r - _Gone * 1.02) * step(0.001, _Gone));
                return float4(c, a);
            }
            ENDCG
        }
        // The line round it
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Front
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            struct v2f { float4 pos : SV_POSITION; float4 rest : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o; float3 rest, at, n; Place(v, rest, at, n);
                float4 clip = mul(UNITY_MATRIX_VP, float4(at, 1));
                float unit = _ScreenParams.y / 900.0, thick = lerp(lerp(0.0165, 0.0085, saturate(_Age)), 0.0075, saturate(_Age - 1.0));
                float pixels = clamp(Wide(thick, clip.w), 1.0 * unit, lerp(4.6, 2.2, saturate(_Age)) * unit);
                // Pressed harder here than there
                pixels *= 0.82 + 0.36 * sin(rest.y * 17.0 + rest.x * 11.0 + _LoopsClock.y * 1.7) * 0.5 + 0.10;
                float2 way = mul((float3x3)UNITY_MATRIX_VP, n).xy * _ScreenParams.xy;
                way /= max(length(way), 1e-4);
                clip.xy += way * pixels / _ScreenParams.xy * 2.0 * clip.w;
                clip.z = lerp(clip.z, clip.w * UNITY_NEAR_CLIP_VALUE, -0.00002);
                o.pos = _Age < 2.6 && _Gone < 0.98 ? clip : float4(0, 0, -9, 1);
                o.rest = float4(rest, Less());
                return o;
            }
            float4 frag (v2f i) : SV_Target
            {
                clip(tex2D(_LoopsBrush, i.rest.xy * 1.7 + i.rest.z).r - i.rest.w * 1.02 + 0.01);
                float3 c = lerp(INK, lerp(_Tint.rgb, INK, 0.45), saturate(_Age - 1.0));
                return float4(lerp(c, _Tint.rgb * 1.2 + 0.2, _Glow * 0.6), saturate(3.6 - _Age));
            }
            ENDCG
        }
    }
}
