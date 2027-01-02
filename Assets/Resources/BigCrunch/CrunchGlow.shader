// Everything in Big Crunch that only glows, one after the other over the planets. _Kind says what it is:
// 0 the gas of a galaxy, 1 what turns close round its hole, 2 the ring of light round the hole, 3 the ring of a power, 4 a wave that runs out,
// 5 a dot that shows where they aim, 6 the tail of a thrown planet, 7 a god's sash.
// Its alpha says how much of what is behind it is covered: light covers nothing.
Shader "Arena/Crunch/Glow"
{
    Properties
    {
        _Kind ("What it is", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Crunch.cginc"

            float _Kind;
            float4 _Team;
            float4 _Hole;  // which way it turns, how large the hole is in it, how close to the end
            float4 _Power; // which ring, how much of it is there

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float2 uv : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.normal = v.normal;
                o.color = v.color;
                o.uv = v.uv.xy;
                return o;
            }

            #define TURN 6.2831853
            float Gas(float a, float r) { return Clouds(float2(a * 2.0 + r * 5.0 * _Hole.x, r * 7.0 - _Clock * 0.1)); }
            float Swirl(float a, float r) { return Clouds(float2(a * 3.0 * _Hole.x + 8.0 / r - _Clock * 2.4 * _Hole.x, r * 9.0)); }
            // Where the angle jumps from half a turn to minus half a turn, the two sides are laid over each other
            float Seam(float a) { return smoothstep(2.5, 3.14159, abs(a)) * 0.5; }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv * 2.0 - 1.0;
                float3 team = _Team.rgb;
                float spin = _Hole.x;
                if (_Kind > 6.5)
                {
                    float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                    float fade = Clouds3(i.world * 0.9);
                    clip(fade - _Power.y);
                    return float4(team * (0.10 + 0.9 * pow(1.0 - abs(dot(n, v)), 1.5)) * (0.5 + 0.9 * Clouds3(i.world * 0.8 + _Clock * 0.3)), 0.0);
                }
                if (_Kind > 5.5) { float a = i.color.a * (1.0 - p.y * p.y); return float4(i.color.rgb * a, a * 0.5); }
                float r = length(p);
                clip(1.0 - r);
                if (_Kind > 4.5) { float a = smoothstep(1.0, 0.8, r) * _Power.y; return float4(team * a, a); }
                if (_Kind > 3.5) { float k = _Power.y, a = smoothstep(0.1 * k + 0.01, 0.0, abs(r - 0.88)) * k; return float4(team * a, a * 0.8); }
                float turn = atan2(p.y, p.x), seam = Seam(turn), other = turn - TURN * sign(turn);
                if (_Kind > 2.5)
                {
                    float w = abs(r - 0.93), which = _Power.x, alpha;
                    float3 col;
                    if (which < 0.5) { alpha = smoothstep(0.055, 0.045, w) * (0.55 + 0.45 * step(0.5, frac(turn * 18.0 / TURN + _Clock * 0.6))); col = lerp(team, 1.0, 0.6) * 1.3; }
                    else if (which < 1.5) { alpha = smoothstep(0.05, 0.04, abs(r - 0.9)) * step(0.35, frac(turn * 5.0 / TURN - _Clock * 1.4 * spin + r * 2.0)); col = team * 1.2; }
                    else if (which < 2.5) // teeth that close on it
                    {
                        float s = abs(frac(turn * 18.0 / TURN) - 0.5) * 2.0, t = frac(_Clock * 0.9), y = (1.0 - r) / 0.2 - t * 0.5, q = y - s * 0.55;
                        alpha = step(0.0, q) * step(q, 0.32) * step(r, 0.99) * step(s, 0.62) * (0.85 - t * 0.5); col = float3(1.0, 0.16, 0.24);
                    }
                    else // a ring of lead. Dark on dark, so its edges glow
                    {
                        float at = frac(turn * 26.0 / TURN), b = step(0.3, at);
                        alpha = (smoothstep(0.09, 0.08, w) * b + smoothstep(0.012, 0.006, abs(r - 0.81))) * 0.95; col = float3(0.30, 0.26, 0.42) + 0.25 * step(0.6, at);
                    }
                    alpha *= _Power.y;
                    return float4(col * alpha, alpha);
                }
                if (_Kind > 1.5)
                {
                    float q = r * 2.0;
                    float ring = exp(-pow((q - 1.07) * 17.0, 2.0)), side = 0.62 - 0.5 * p.x / max(r, 0.01), halo = smoothstep(1.02, 1.1, q) * exp(-(q - 1.05) * 3.4);
                    float n = lerp(Noise(float2(turn * 5.0 + _Clock * 2.2, q * 9.0)), Noise(float2(other * 5.0 + _Clock * 2.2, q * 9.0)), seam);
                    float3 col = (lerp(team, float3(1.0, 0.93, 0.82), 0.7) * ring * 2.6 + lerp(team, float3(1.0, 0.75, 0.5), 0.5) * halo * (0.55 + 0.8 * n)) * side;
                    col += _Hole.z * float3(1.0, 0.15, 0.05) * exp(-abs(q - 1.35) * 9.0) * (0.6 + 0.4 * sin(_Clock * 9.0));
                    return float4(col * smoothstep(1.0, 0.8, r), 0.0);
                }
                if (_Kind > 0.5)
                {
                    float n = Swirl(turn, r);
                    if (seam > 0.0) n = lerp(n, Swirl(other, r), seam);
                    return float4(lerp(team, float3(1.0, 0.88, 0.7), 0.6) * smoothstep(0.36, 0.42, r) * pow(1.0 - r, 1.5) * (n * 3.6) * (1.0 - 0.45 * sin(turn + 0.4)), 0.0);
                }
                float s = 0.5 + 0.5 * cos(2.0 * turn * spin + r * 6.2 - _Clock * 0.7), d = Gas(turn, r);
                if (seam > 0.0) d = lerp(d, Gas(other, r), seam);
                float3 gas = lerp(team, float3(1.0, 0.9, 0.8), exp(-r * 5.0)) * (0.10 + 0.42 * s * d) * smoothstep(1.0, 0.25, r) + float3(1.0, 0.8, 0.6) * exp(-r * 7.0) * 0.45;
                return float4(gas * smoothstep(_Hole.y * 0.96, _Hole.y * 1.1, r), 0.0);
            }
            ENDCG
        }
    }
}
