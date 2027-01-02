// The host's face: big pixels on an old television. Everything on it is worked out here.
Shader "Arena/Quiz Face"
{
    Properties
    {
        _Eyes ("How far open, looking right, looking up, frowning", Vector) = (1, 0, 0, 0)
        _Mouth ("How far open, how wide, smiling", Vector) = (0, 7, 1, 0)
        _Kind ("Eyes: 0 as usual, 1 laughing, 2 crossed out, 3 a question mark all over", Float) = 0
        _Ink ("Colour", Color) = (1, 0.93, 0.62, 1)
        _Snow ("Bad reception", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiz.cginc"

            float4 _Eyes, _Mouth;
            float _Kind, _Snow;
            half4 _Ink;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                return o;
            }

            float Dice(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            float Eye(float2 q, float side)
            {
                if (_Kind > 1.5) return step(abs(abs(q.x) - abs(q.y)), 1.3) * step(abs(q.x), 4.6);
                if (_Kind > 0.5) return step(abs(length(q - float2(0, -2.5)) - 5), 1.1) * step(-1.5, q.y);
                float open = max(_Eyes.x, 0.14), on = step(length(q / float2(3.4, 5.2 * open)), 1);
                on *= step(q.y, 4.6 * open - _Eyes.w * (2.6 - q.x * side * 0.75)); // a frown cuts them off, lower towards the nose
                on *= 1 - step(length(q - float2(1.2, 2.2 * open)), 1.1) * step(0.5, open);
                return on;
            }

            float Face(float2 q)
            {
                if (_Kind > 2.5)
                {
                    float2 a = q - float2(0, 5);
                    float hook = step(abs(length(a) - 6.2), 1.7) * step(-a.x * 0.9 - 2, a.y + 1.5) * step(0, max(a.y + 2, a.x));
                    return max(hook, max(step(abs(q.x), 1.6) * step(abs(q.y + 4), 2.8), step(abs(q.x), 1.6) * step(abs(q.y + 10.5), 1.7)));
                }
                float2 look = round(_Eyes.yz);
                float on = max(Eye(q - float2(-9, 5) - look, -1), Eye(q - float2(9, 5) - look, 1));
                float x = (q.x - look.x * 0.5) / _Mouth.y, bow = _Mouth.z * (x * x * 4 - 1.6);
                float thick = 0.95 + _Mouth.x * 5.5 * sqrt(saturate(1 - x * x));
                on = max(on, step(abs(x), 1) * step(abs(q.y + 8 - bow - look.y * 0.5 + _Mouth.x * 1.5), thick));
                return on;
            }

            half4 frag(v2f i) : SV_Target
            {
                const float2 many = float2(48, 36);
                float t = _Time.y, line_ = floor(i.uv.y * many.y);
                float2 uv = i.uv;
                uv.x += _Snow * 0.12 * (Dice(float2(line_, floor(t * 14))) - 0.5);
                float2 cell = floor(uv * many), in_ = frac(uv * many) - 0.5;
                float on = Face(cell + 0.5 - many / 2);
                on = lerp(on, step(0.5, Dice(cell + floor(t * 20) * 1.7)), saturate(_Snow * 0.8));
                float dot_ = smoothstep(0.62, 0.36, max(abs(in_.x), abs(in_.y))); // every pixel is one by itself
                half3 back = lerp(half3(0.010, 0.045, 0.075), half3(0.02, 0.10, 0.13), 1 - length(i.uv - 0.5) * 1.5) * (0.7 + 0.3 * dot_);
                half3 c = back + Lin(_Ink.rgb) * on * (0.35 + 0.65 * dot_) * 1.9;
                c *= 0.93 + 0.07 * sin(i.uv.y * many.y * 6.2832 * 2 - t * 9);          // lines
                c *= 1 + 0.10 * smoothstep(0.06, 0, abs(frac(i.uv.y + t * 0.13) - 0.5)); // and one that rolls by
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                c += Studio(reflect(-view, n)) * (0.03 + 0.25 * pow(1 - saturate(dot(n, view)), 3));
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
