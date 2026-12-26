// Everything flat and see-through: shadows, rings, light on the carpet, smoke, fire. All of it comes in a few meshes that ToyMarks.cs
// makes anew for each frame. uv: -1 to 1 across it, or in metres for what runs along; z: which shape, and 32 more if it shines; w: a
// number that the shape wants.
Shader "Arena/ToyMark"
{
    Properties
    {
        _From ("Source blend", Float) = 1
        _To ("Target blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Blend [_From] [_To]
        ZWrite Off
        Cull Off
        Offset -1, -60

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _From;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            float4 frag (v2f i) : SV_Target
            {
                float2 q = i.uv.xy;
                float r = length(q), w = i.uv.w, a = 0, fine = max(fwidth(r), 0.001);
                int kind = (int)(i.uv.z + 0.5);
                bool shines = kind >= 32;
                if (shines) kind -= 32;
                float4 c = i.color;
                if (kind == 0) { a = saturate(1 - r); a = a * a * (3 - 2 * a); }                                                        // a soft spot
                else if (kind == 1) a = smoothstep(1, 1 - fine * 1.5, r) * smoothstep(1 - w - fine * 1.5, 1 - w, r);                     // a ring, w: how thick
                else if (kind == 2)                                                                                                    // a ring that fills up, w: how far
                {
                    float turn = atan2(q.x, q.y) * 0.15915494;
                    turn = turn < 0 ? turn + 1 : turn;
                    a = smoothstep(1, 1 - fine * 1.5, r) * smoothstep(0.90 - fine * 1.5, 0.90, r) * (turn < w ? 1 : 0.16);
                }
                else if (kind == 3) { float2 d = saturate((1 - abs(q)) / max(w, 0.01)); d = d * d * (3 - 2 * d); a = d.x * d.y; }        // the shadow of a box, w: how soft
                else if (kind == 4) a = smoothstep(1, 0.8, abs(q.y)) * smoothstep(0.42, 0.36, abs(frac(q.x * 16 - w) - 0.5));           // dashes that run along
                else if (kind == 5)                                                                                                    // a danger zone, w: how far the stripes have moved
                {
                    float s = frac(q.x * 7 + abs(q.y) * 0.55 - w), line_ = max(fwidth(q.x) * 7, 0.02);
                    a = (0.35 + 0.65 * smoothstep(0, line_, s) * smoothstep(0.5 + line_, 0.5, s)) * smoothstep(1, 0.96, abs(q.y));
                    a = max(a, smoothstep(0.86, 0.90, abs(q.y)) * smoothstep(1, 0.96, abs(q.y)));
                }
                else if (kind == 6)                                                                                                    // smoke, w: which puff
                {
                    float2 p = q * 1.7 + w * 7.31;
                    float n = Noise(p) * 0.55 + Noise(p * 2.3 + 3.1) * 0.3 + Noise(p * 5.1) * 0.15;
                    a = saturate((1 - r) * 1.6 - (1 - n) * 0.75);
                    c.rgb *= 0.72 + 0.5 * saturate(n * 0.8 + q.y * 0.35 + 0.1);
                }
                else if (kind == 7) a = pow(saturate(1 - abs(q.x)), 1.5) * saturate(1 - q.y) * saturate(1 - q.y) * saturate(q.y * 12 + 1);          // a beam of light
                else if (kind == 8)                                                                                                    // where something will go off
                {
                    a = smoothstep(1, 1 - fine * 1.5, r) * smoothstep(0.93 - fine * 1.5, 0.93, r);
                    float2 d = abs(q);
                    a = max(a, step(min(d.x, d.y), 0.022) * step(0.62, max(d.x, d.y)) * step(max(d.x, d.y), 1));
                    a = max(a, 0.12 * step(r, 0.95));
                }
                else if (kind == 9) a = saturate(1 - abs(q.x)) * saturate(q.y + 1) * 0.5;                                               // a streak, brightest at its head
                else if (kind == 10) a = smoothstep(1, 0.92, r) * (0.88 + 0.12 * Noise(q * 5 + w)) * (1 + 0.35 * smoothstep(0.75, 0.95, r) - 0.2 * saturate(1 - r * 3)); // a flashlight's pool
                else if (kind == 11) { float n = Noise(q * 3 + w * 5) * 0.6 + Noise(q * 9 + w) * 0.4; a = smoothstep(0, 0.35, 1 - r - n * 0.45); }  // a scorch mark
                else if (kind == 12) a = smoothstep(1, 0.8, abs(q.y));                                                                  // a plain line
                a *= c.a;
                #ifndef UNITY_COLORSPACE_GAMMA
                if (_From < 1.5) c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return float4(c.rgb * a, shines ? 0 : a);
            }
            ENDCG
        }
    }
}
