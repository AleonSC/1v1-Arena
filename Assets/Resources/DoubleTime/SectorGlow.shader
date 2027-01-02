// Whatever is only light in Double Time: sparks, arcs, rain, the board one shoots at, the fish over the street. uv.xy: -1 to 1 across it,
// uv.z which kind, uv.w a number for that: 0 plain, 1 a soft spot, 2 a hoop (how wide), 3 a cone of light, 4 the board, 5 the fish.
Shader "Arena/Sector Glow"
{
    Properties { _Koi ("The fish", 2D) = "black" {} _Flip ("Upside down", Float) = 0 _Floor ("Height of the road", Float) = 0 _Much ("How bright", Float) = 1 _Gone ("How far the board has come apart", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            sampler2D _Koi;
            float _Flip, _Floor, _Much, _Gone;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                if (_Flip > 0.5) o.world.y = 2.0 * _Floor - o.world.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy;
                float kind = floor(i.uv.z + 0.5), a = i.color.a, beat = _SectorNow.z, r = length(p);
                float3 c = i.color.rgb;
                float alpha = 0.0;
                if (kind == 0.0) c *= a * 1.25;
                else if (kind == 1.0) { float s = saturate(1.0 - r); c *= a * (s * s * 0.9 + s * s * s * s * s * s * 1.2); }
                else if (kind == 2.0) { float d = abs(r - 0.9 + i.uv.w), w = i.uv.w; c = (c * (1.0 - smoothstep(w * 0.7, w, d)) + White * 0.6 * (1.0 - smoothstep(0.0, w * 0.4, d))) * a; }
                else if (kind == 3.0) c *= a * (1.0 - abs(p.x)) * (0.5 + 0.5 * p.y) * (0.75 + 0.35 * beat);
                else if (kind == 4.0)
                {
                    // Ten rings, 1 is their edge. Something between a picture and a thing
                    float u = r * 1.2, ring = u * 10.0, k = floor(ring), near = abs(frac(ring + 0.5) - 0.5), e = fwidth(ring);
                    float3 own = k < 2.0 ? Amber : k < 5.0 ? Pink : k < 8.0 ? Violet : Cyan;
                    float n = floor(ring + 0.5);
                    float3 edge = n < 1.5 ? Amber : n < 2.5 ? Amber : n < 5.5 ? Pink : n < 8.5 ? Violet : Cyan;
                    float bold = n == 1.0 || n == 5.0 || n == 10.0 ? 0.11 : 0.05, line0 = (1.0 - smoothstep(bold, bold + e * 1.2, near)) * step(0.5, ring) * step(ring, 10.4);
                    float in0 = 1.0 - smoothstep(10.0, 10.0 + e, ring);
                    c = float3(0.035, 0.028, 0.095) * in0 + own * in0 * (fmod(k, 2.0) < 0.5 ? 0.15 : 0.04) + edge * line0 * (1.05 + 0.4 * beat);
                    c += edge * 0.22 * exp(-near * 7.0) * step(ring, 11.0) * step(0.5, ring);
                    c += White * 1.1 * (1.0 - smoothstep(0.8, 0.8 + e, ring));
                    float turn = atan2(p.y, p.x) / 6.28318 * 36.0 + _SectorNow.y * 0.25, tick = step(abs(frac(turn) - 0.5), 0.09) * step(10.6, ring) * step(ring, fmod(abs(floor(turn)), 3.0) < 0.5 ? 11.6 : 11.0);
                    c += Cyan * tick;
                    c *= 0.93 + 0.07 * sin(p.y * 210.0 + _SectorNow.x * 9.0) + 0.12 * smoothstep(0.03, 0.0, abs(frac(p.y * 0.5 + 0.5 + _SectorNow.x * 0.23) - 0.5));
                    // it falls apart into strips
                    float strip = Hash1(floor(p.y * 26.0) + floor(_SectorNow.x * 24.0) * 0.37);
                    a *= 1.0 - smoothstep(strip * 0.8, strip * 0.8 + 0.2, _Gone);
                    alpha = in0 * 0.86 * a; c *= a;
                }
                else if (kind == 5.0)
                {
                    float2 q = p * 0.5 + 0.5; // the tail swings most
                    q.y += sin(_SectorNow.x * 1.6 + q.x * 6.7) * lerp(0.11, 0.012, q.x);
                    float3 k = tex2D(_Koi, q).rgb;
                    c = (Cyan * k.r * 1.15 + Cyan * k.g * 0.17 + Pink * k.b * k.g * 0.6) * (0.86 + 0.14 * sin(i.world.y * 9.0 + _SectorNow.x * 5.0)) * a * step(abs(q.y - 0.5), 0.5);
                    alpha = k.g * 0.12 * a;
                }
                return Shown(c * _Much, alpha * _Much);
            }
            ENDCG
        }
    }
}
