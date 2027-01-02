// The EMP's remote on the dashboard. _Emp: how much battery is left (0 to 1), miles an hour, 1 while it is too slow, 1 when it's flat.
Shader "Arena/Shoulder Screen"
{
    Properties { _Emp ("See above", Vector) = (0.62, 64, 0, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            float4 _Emp;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv.xy; return o; }

            float Bar(float2 p, float2 a, float2 b, float w) { float2 d = b - a; float h = saturate(dot(p - a, d) / dot(d, d)); return 1.0 - smoothstep(w * 0.75, w, length(p - a - d * h)); }
            /// One digit of seven bars, 1 high and 0.55 wide.
            float Digit(float2 p, float n)
            {
                if (p.x < -0.1 || p.x > 0.65) return 0.0;
                int bits = n < 0.5 ? 119 : n < 1.5 ? 36 : n < 2.5 ? 93 : n < 3.5 ? 109 : n < 4.5 ? 46 : n < 5.5 ? 107 : n < 6.5 ? 123 : n < 7.5 ? 37 : n < 8.5 ? 127 : 111;
                float w = 0.075, c = 0.0;
                #define ON(b) (fmod(floor(bits / b), 2.0) > 0.5 ? 1.0 : 0.05)
                c = max(c, ON(1) * Bar(p, float2(0.09, 1.0), float2(0.46, 1.0), w)); c = max(c, ON(2) * Bar(p, float2(0.0, 0.92), float2(0.0, 0.58), w)); c = max(c, ON(4) * Bar(p, float2(0.55, 0.92), float2(0.55, 0.58), w));
                c = max(c, ON(8) * Bar(p, float2(0.09, 0.5), float2(0.46, 0.5), w)); c = max(c, ON(16) * Bar(p, float2(0.0, 0.42), float2(0.0, 0.08), w)); c = max(c, ON(32) * Bar(p, float2(0.55, 0.42), float2(0.55, 0.08), w)); c = max(c, ON(64) * Bar(p, float2(0.09, 0.0), float2(0.46, 0.0), w));
                return c;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 p = float2(i.uv.x * 1.79, i.uv.y);
                float left = ceil(_Emp.x * 100.0 - 0.01), mph = floor(_Emp.y + 0.5), slow = _Emp.z * step(0.5, frac(_ShNow.x * 4.0)), dead = _Emp.w;
                float3 blue = dead > 0.5 ? float3(1.0, 0.07, 0.03) : float3(0.10, 0.72, 1.0), c = float3(0.0006, 0.006, 0.010);
                float2 e = abs(p - float2(0.895, 0.5)) - float2(0.85, 0.455); float edge = max(e.x, e.y); c += blue * (1.0 - smoothstep(0.004, 0.012, abs(edge))) * 0.7;
                float2 q = (p - float2(0.15, 0.36)) / 0.46;
                float d = max(Digit(q, floor(left / 10.0 % 10.0)), Digit(q - float2(0.82, 0.0), left % 10.0)) + (left > 99.5 ? Digit(q + float2(0.36, 0.0), 1.0) : 0.0);
                c += lerp(1.0, blue, dead) * d * 1.3;
                float2 u = (p - float2(1.16, 0.40)) / 0.34; float3 red = float3(1.0, 0.10, 0.04);
                c += (_Emp.z > 0.0 ? red * (0.4 + slow * 2.0) : blue * 0.8) * max(Digit(u, floor(mph / 10.0 % 10.0)), Digit(u - float2(0.82, 0.0), mph % 10.0));
                float k = (p.x - 0.12) / 1.55 * 16.0, cell = step(0.12, frac(k)) * step(0.0, k) * step(k, 16.0) * step(abs(p.y - 0.17), 0.055);
                c += blue * cell * (floor(k) < _Emp.x * 16.0 ? 1.0 : 0.08) * (1.0 - dead);
                return Out(c * (RAIN ? 1.4 : 2.2) * (0.9 + 0.1 * sin(i.uv.y * 420.0)), 1.0);
            }
            ENDCG
        }
    }
}
