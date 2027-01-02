// Everything else that is made of light, all of it in one go each. uv.w says what it is:
//   0 points on a sheet of data, 1 points of a giant: uv.xy which corner, uv.z any number
//   2 a floating reading: uv.xy in the picture, uv.z any number     3 a cube: uv.xy on its side, uv.z any number, uv1 where and how large
//   4 a trail: uv.x across it, uv.y how much is left                5 a spark: uv.xy on it
Shader "Arena/Dress Glow"
{
    Properties
    {
        _MainTex ("Readings", 2D) = "black" {}
        _Flip ("-1: in the floor", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            sampler2D _MainTex;
            float _Flip;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 color : COLOR; float3 world : TEXCOORD0; float4 uv : TEXCOORD1; };

            float3 Turned(float3 p, float2 by)
            {
                float2 a, b; sincos(by.x, a.x, a.y); sincos(by.y, b.x, b.y);
                p.yz = float2(p.y * a.y - p.z * a.x, p.y * a.x + p.z * a.y);
                p.xz = float2(p.x * b.y + p.z * b.x, p.z * b.y - p.x * b.x);
                return p;
            }

            v2f vert(appdata v)
            {
                v2f o;
                float t = _DressNow.x, kind = v.uv.w, any = v.uv.z, dot2 = 0.0;
                float3 p = v.vertex.xyz;
                o.color = v.color.rgb; o.uv = v.uv;
                if (kind < 0.5)
                {
                    float d = length(p.xz), h = sin(p.x * 0.16 + t * 0.5) * cos(p.z * 0.13 - t * 0.35) + 0.6 * sin(p.x * 0.05 - p.z * 0.09 + t * 0.22);
                    p.y = -3.4 + h * (0.6 + d * 0.035) + step(0.97, any) * frac(t * 0.07 + any * 37.0) * 16.0;
                    o.color *= (0.30 + 0.7 * smoothstep(-0.4, 1.5, h)) * (1.0 - smoothstep(40.0, 150.0, d)) * 0.8;
                    dot2 = (0.7 + any * 0.8) * 26.0;
                }
                else if (kind < 1.5)
                {
                    o.color *= (0.32 + 1.5 * pow(frac(p.y * 0.03 - t * 0.06 + any * 0.06), 7.0)) * 0.75;
                    p.x += step(0.985, frac(any * 31.0 + t * 0.3)) * 2.0 * sin(t * 20.0 + any * 60.0);
                    dot2 = (1.5 + any * 1.2) * 90.0;
                }
                else if (kind < 2.5) p.y += sin(t * 0.4 + any * 9.0) * 0.25;
                else if (kind < 3.5) { p = Turned(p * v.more.w, float2(t * 0.1 * any + any * 60.0, t * 0.13 + any * 60.0)) + v.more.xyz; p.y += sin(t * 0.3 + any * 60.0) * 0.4; }
                else o.color = v.more.rgb;
                o.world = p;
                o.pos = mul(UNITY_MATRIX_VP, float4(p * float3(1.0, _Flip, 1.0), 1.0));
                if (dot2 > 0.0)
                {
                    // so many pixels wide, however large the screen
                    float wide = min(dot2 / max(o.pos.w, 0.1), kind < 0.5 ? 7.0 : 12.0) * _DressNow.y;
                    o.pos.xy += (v.uv.xy - 0.5) * wide * 2.0 / _ScreenParams.xy * o.pos.w;
                }
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                OnlyInFloor(i.world, _Flip);
                float kind = i.uv.w;
                float2 side = min(i.uv.xy, 1.0 - i.uv.xy);
                float3 c = i.color, reading = Paint(tex2D(_MainTex, i.uv.xy).rrr);
                if (kind > 1.5 && kind < 2.5) c *= reading * 0.5;
                else if (kind > 2.5 && kind < 3.5) c = Hue(i.world.x / 44.0 + 0.5) * ((1.0 - smoothstep(0.02, 0.07, min(side.x, side.y))) * 0.75 + 0.05);
                else if (kind > 3.5 && kind < 4.5)
                {
                    float s = 1.0 - abs(i.uv.x), core = smoothstep(0.35, 1.0, s);
                    c = (c * (0.25 + s) * 1.5 + core * core * (c * 0.8 + 0.55)) * i.uv.y;
                }
                return float4(c * Dim(i.world, _Flip), 1.0);
            }
            ENDCG
        }
    }
}
