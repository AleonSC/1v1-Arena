// Everything that is only light, fire or dust. Its quads are Skate.Quads. Colours come ready multiplied by their alpha: without alpha
// they are light, with it they cover what's behind.
Shader "Arena/BuzzFx"
{
    Properties
    {
        _Kind ("0 as it stands, 1 spots that face the viewer, 2 dust in the air", Float) = 0
        _Test ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            ZTest [_Test]
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Buzz.cginc"

            float _Kind;

            // uv: from corner to corner, -1 to 1. uv1: how big a spot is, and its shape: 0 soft, 1 a glow with a bright middle, 2 a chip,
            // 3 a flat strip, 4 a ring, 5 and more a flame, the rest being when it began.
            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float3 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, eye = _WorldSpaceCameraPos;
                half4 c = half4(Pick(v.color.rgb), v.color.a);
                float size = v.uv1.x, shape = v.uv1.y;
                if (_Kind > 1.5)
                {
                    // One box of dust, which goes wherever the viewer goes. Every speck keeps its place in the house until it falls out.
                    float3 box = float3(9, 6, 9);
                    p = v.vertex.xyz * box;
                    p += float3(sin(_Time.y * 0.31 + v.vertex.x * 40), sin(_Time.y * 0.23 + v.vertex.y * 50) - _Time.y * 0.06, cos(_Time.y * 0.27 + v.vertex.z * 40)) * 0.3;
                    p = eye + frac((p - eye) / box + 0.5) * box - box * 0.5;
                    float d = distance(p, eye);
                    c.rgb *= AirAt(_BuzzEye.w, float3(0, 1, 0)) + 0.05;
                    float3 way = p - _BuzzBall[0].xyz, other = p - _BuzzBall[1].xyz; // and it shows up in the headlights
                    c.rgb *= 1 + 9 * _BuzzNose[0].w * smoothstep(0.86, 0.99, dot(normalize(way), _BuzzNose[0].xyz)) / (1 + dot(way, way) * 0.12) + 9 * _BuzzNose[1].w * smoothstep(0.86, 0.99, dot(normalize(other), _BuzzNose[1].xyz)) / (1 + dot(other, other) * 0.12);
                    c *= smoothstep(0.25, 0.9, d) * smoothstep(4.4, 2.4, d);
                    shape = 0;
                }
                if (_Kind > 0.5)
                {
                    float3 to = p - eye;
                    float far = length(to), least = far * 0.0011; // never thinner than a pixel or so: that would only flicker
                    if (shape < 3.5) c *= saturate(size * size / (least * least) + 0.15);
                    size = max(size, least);
                    float3 side = normalize(cross(float3(0, 1, 0), to)), up = normalize(cross(to, side));
                    p += (side * v.uv.x + up * v.uv.y) * size;
                    c *= 1 - (1 - exp(-pow(far * 0.021 * _BuzzMood.z, 1.4))) * 0.75;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.color = c;
                o.uv = float3(v.uv, shape);
                return o;
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv.xy), shape = i.uv.z;
                half k; half3 tint = 1;
                if (shape > 4.5)
                {
                    // A flame: narrow at the top, licking upwards.
                    float t = _BuzzMood.y + shape * 7.3, y = i.uv.y * 0.5 + 0.5, big = step(6.5, shape);
                    float2 q = i.uv.xy;
                    q.x += (Noise(float2(q.y * 1.6 - t * (1.3 + big), shape * 3)) - 0.5) * (0.35 + 0.9 * big) * y;
                    float wide = (0.17 + 0.42 * big) * sqrt(saturate(y * 5)) * pow(saturate(1 - y), 0.75) * 1.7;
                    float n = Noise(float2(q.x * (3 + 2 * big) + shape, y * 3 - t * 2.4));
                    k = saturate((wide - abs(q.x)) / (wide * 0.6 + 0.02) - big * n * 1.1 * y);
                    tint = lerp(half3(1, 0.30, 0.06), half3(1.25, 0.95, 0.55), saturate(k * 1.3 - y * 0.35));
                    tint = lerp(tint, half3(0.25, 0.4, 1), saturate(1 - y * 9) * (1 - big));
                    k = k * k * (3 - 2 * k);
                }
                else if (shape > 3.5) k = saturate(1 - abs(r - 0.86) * 9) + 0.12 * saturate(1 - r);
                else if (shape > 2.5) k = saturate(1.6 - 1.6 * abs(i.uv.x));
                else if (shape > 1.5) k = saturate((1 - abs(i.uv.x) - abs(i.uv.y)) * 5);
                else if (shape > 0.5) k = saturate(1 - r) * saturate(1 - r) * (0.35 + 0.65 * exp(-r * r * 14)) + exp(-r * r * 160) * 1.2;
                else k = smoothstep(1, 0.15, r);
                clip(k - 0.002);
                half4 c = half4(i.color.rgb * tint, i.color.a) * k;
                #ifdef UNITY_COLORSPACE_GAMMA
                c.rgb = LinearToGammaSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
