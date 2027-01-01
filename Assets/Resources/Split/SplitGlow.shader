// Everything one can see through in Split the Party. It is added to what is behind it, and covers as much of that as its alpha says. _Kind:
//   0 a ring on the floor     _Mark: how large, how many dashes, how full, how much of it there is. It is 0.2 larger than that, for the edge
//   1 dots on the floor       the points' colour
//   2 how far one gets        _Field: above a half is within reach
//   3 a flame                 _Mark: how large, which one
//   4 mist in a hole
//   5 sparks                  the points' colour; TEXCOORD0: which corner, how large, how much of what is behind it covers
//   6 jelly
Shader "Arena/Split Glow"
{
    Properties
    {
        _Kind ("What it is", Float) = 0
        _Hue ("Colour", Vector) = (1, 1, 1, 1)
        _Mark ("Its numbers", Vector) = (1, 0, 0, 1)
        _Field ("How far one gets", 2D) = "black" {}
        _Pull ("Nearer than what it lies on", Float) = 0
        _Cull ("Which side isn't drawn", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            Offset [_Pull], [_Pull]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Kind;
            float4 _Hue, _Mark, _SplitTime;
            sampler2D _Field;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv0 : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; float4 uv : TEXCOORD1; float3 own : TEXCOORD2; float3 normal : TEXCOORD3; float3 world : TEXCOORD4; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float t = _SplitTime.x;
                o.own = p; o.color = v.color; o.uv = v.uv0;
                if (_Kind > 5.5)
                {
                    p += v.normal * 0.045 * sin(t * 2.2 + p.x * 4.0 + p.y * 3.0 + p.z * 5.0);
                    p.xz *= 1.0 + 0.04 * sin(t * 1.7) * (1.0 - p.y);
                }
                float3 w = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz, side = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                if (_Kind > 2.5 && _Kind < 3.5)
                {
                    w = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                    w += side * (v.uv0.x - 0.5) * _Mark.x + lerp(float3(0, 1, 0), up, 0.35) * (v.uv0.y * 1.7 - 0.1) * _Mark.x;
                }
                if (_Kind > 4.5 && _Kind < 5.5) w += (side * v.uv0.x + up * v.uv0.y) * v.uv0.z;
                o.world = w;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float4 frag(v2f i) : SV_Target
            {
                float t = _SplitTime.x, a = 0.0;
                float3 c = _Hue.rgb;
                float2 u = i.uv.xy;
                float v = tex2D(_Field, clamp(u, float2(0.5 / 44.0, 0.5 / 28.0), 1.0 - float2(0.5 / 44.0, 0.5 / 28.0))).r - 0.5, e = fwidth(v) + 0.0001;
                if (_Kind < 0.5)
                {
                    float2 p = (u * 2.0 - 1.0) * (_Mark.x + 0.2);
                    float d = length(p), r = _Mark.x;
                    a = smoothstep(0.08, 0.05, abs(d - r));
                    if (_Mark.y > 0.0) a *= smoothstep(0.2, 0.3, abs(frac(atan2(p.y, p.x) / 6.2832 * _Mark.y + t * 0.12) - 0.5) * 2.0);
                    a = (a + _Mark.z * smoothstep(r + 0.02, r - 0.02, d) * (0.55 + 0.45 * smoothstep(0.0, r, d))) * _Mark.w;
                }
                else if (_Kind < 1.5) { c = i.color.rgb; a = smoothstep(1.0, 0.75, length(u)) * 0.95; }
                else if (_Kind < 2.5) a = smoothstep(-e, e, v) * 0.17 + smoothstep(2.1 * e, 0.9 * e, abs(v - e)) * 0.85 * step(-0.02, v);
                else if (_Kind < 3.5)
                {
                    float s = _Mark.y;
                    float2 p = float2(u.x * 2.0 - 1.0, u.y);
                    float w = Noise(float2(p.x * 2.0 + s, p.y * 2.6 - t * 2.4)) * 0.6 + Noise(float2(p.x * 5.0 - s, p.y * 6.0 - t * 4.2)) * 0.4;
                    p.x += (w - 0.5) * 0.9 * p.y;
                    float b = (1.0 - p.y) * 0.62 * smoothstep(-0.02, 0.22, p.y), d = smoothstep(b, b * 0.25, abs(p.x) + (w - 0.5) * 0.35 * p.y) * smoothstep(1.0, 0.55, p.y + w * 0.25);
                    return float4(lerp(c, float3(1.0, 0.86, 0.5), smoothstep(0.5, 1.0, d)) * d * d * 1.5, 0.0);
                }
                else if (_Kind < 4.5)
                {
                    float2 p = i.world.xz * 0.4;
                    a = smoothstep(0.35, 0.95, Noise(p + float2(t * 0.12, 0.0)) * 0.6 + Noise(p * 2.3 - float2(0.0, t * 0.2)) * 0.4) * 0.5;
                }
                else if (_Kind < 5.5)
                {
                    a = smoothstep(1.0, 0.15, length(u)) * i.color.a;
                    return float4(i.color.rgb * a, a * i.uv.w);
                }
                else
                {
                    float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world), q = smoothstep(0.72, 0.89, abs(i.own));
                    float edge = max(max(min(q.x, q.y), min(q.y, q.z)), min(q.x, q.z)), lit = saturate(dot(n, normalize(float3(-9.0, 25.0, -9.0))));
                    c = float3(0.30, 0.66, 0.36) * (0.45 + 0.75 * lit) + pow(saturate(dot(n, normalize(eye + normalize(float3(-9.0, 25.0, -9.0))))), 40.0) * 0.8;
                    c = lerp(c, float3(0.8, 1.0, 0.8), edge * 0.6);
                    a = min(1.0, 0.42 + edge * 0.4);
                }
                return float4(c * a, a);
            }
            ENDCG
        }
    }
}
