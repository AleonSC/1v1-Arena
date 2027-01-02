// When to press, right where it has to happen: a band round the target, and a ring with four wedges that closes onto it. They meet on the beat.
// The numbers are in pixels of a picture 720 high. Over everything else, so that nothing hides it.
Shader "Arena/Sector Ring"
{
    Properties
    {
        _Size ("Half the picture, the band, the ring, how thick", Vector) = (200, 50, 80, 1)
        _How ("How bright, now, the sights too, an arrow: 1 left 2 right 3 up 4 down", Vector) = (1, 0, 0, 0)
        _Hot ("Colour of the ring", Vector) = (1, 0.745, 0.1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+500" }
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            float4 _Size, _How, _Hot;
            struct v2f { float4 pos : SV_POSITION; float2 p : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0) { v2f o; o.pos = UnityObjectToClipPos(vertex); o.p = uv * _Size.x; return o; }

            float Box(float2 p, float2 middle, float2 size) { p = abs(p - middle) - size; return max(p.x, p.y); }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.p;
                float d = length(p), e = max(fwidth(p.x) + fwidth(p.y), 0.001) * 0.6, w = _Size.w, band = abs(d - _Size.y), ring = abs(d - _Size.z);
                float4 o = 0;
                #define LAY(paint, much) { float k = saturate(much); o = float4(lerp(o.rgb, paint, k), lerp(o.a, 1.0, k)); }
                #define IN(what) (1.0 - smoothstep(-e, e, what))
                if (_How.z > 0.5) // the sights
                {
                    float hair = min(Box(abs(p), float2(39, 0), float2(19, 0)), Box(abs(p), float2(0, 39), float2(0, 19))), hoop = abs(d - 36.0);
                    LAY(Ink, IN(min(hair, hoop) - 5.5)) LAY(White, IN(min(hair, hoop) - 2.5)) LAY(Pink, IN(d - 4.5))
                }
                if (_Size.y > 0.0)
                {
                    LAY(Ink, IN(band - 10.5 * w))
                    LAY(_How.y > 0.5 ? _Hot.rgb * 1.3 : White, IN(band - 6.0 * w))
                    if (_How.y > 0.5) LAY(_Hot.rgb, IN(d - _Size.y) * 0.45)
                    if (_Size.z > _Size.y + 0.01)
                    {
                        LAY(Ink, IN(ring - 8.5 * w)) LAY(_Hot.rgb, IN(ring - 5.0 * w))
                        if (w > 0.9)
                        {
                            float2 q = float2(abs(p.x) + abs(p.y), abs(abs(p.x) - abs(p.y))) * 0.70711; // all four corners at once
                            float x = q.x - (_Size.z - 6.0), wedge = max(max(-x, x - 23.0), q.y - x * 0.652);
                            LAY(Ink, IN(wedge - 4.0)) LAY(_Hot.rgb, IN(wedge))
                        }
                    }
                }
                if (_How.w > 0.5)
                {
                    float2 way = _How.w < 1.5 ? float2(-1, 0) : _How.w < 2.5 ? float2(1, 0) : _How.w < 3.5 ? float2(0, 1) : float2(0, -1);
                    float2 q = float2(dot(p, way) - 122.0 - 7.0 * _SectorNow.z, dot(p, float2(-way.y, way.x)));
                    float head = max(4.0 - q.x, abs(q.y) - (36.0 - q.x) * 0.9375), arrow = min(head, Box(q, float2(-13, 0), float2(17, 11)));
                    LAY(Ink, IN(arrow - 5.0)) LAY(_Hot.rgb, IN(arrow))
                }
                return Shown(o.rgb * _How.x, o.a * _How.x);
            }
            ENDCG
        }
    }
}
