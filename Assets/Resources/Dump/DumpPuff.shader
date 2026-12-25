// Squares that face the camera: dust, smoke, flames, sparks, flies, and the dots of the aim line. Every corner of a square sits at its
// middle; uv says which corner it is and how far out it goes. made.x: 0 smoke, 1 light, 2 flame, 3 a plain dot, 4 a bit of paper.
Shader "Dump/Puff"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dump.cginc"

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 made : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 q : TEXCOORD1; float4 made : TEXCOORD2; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 right = UNITY_MATRIX_V[0].xyz, up = v.made.x > 1.5 && v.made.x < 2.5 ? float3(0, 1, 0) : UNITY_MATRIX_V[1].xyz;
                float c = cos(v.made.w), s = sin(v.made.w);
                float2 q = float2(v.uv.x * v.uv.z * c - v.uv.y * v.uv.w * s, v.uv.x * v.uv.z * s + v.uv.y * v.uv.w * c);
                o.world = v.vertex.xyz + right * q.x + up * q.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.q = v.uv.xy; o.made = v.made; o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = Pick(i.color.rgb);
                float a = i.color.a, r = length(i.q), look = i.made.x, seed = i.made.y, soft = max(fwidth(r), 0.02);
                if (look < 0.5)
                {
                    float torn = Fbm(float3(i.q * 1.7 + seed * 19.0, seed * 7.0 + _DumpSun.w * 0.25));
                    a *= smoothstep(1.0, 0.25, r + (torn - 0.5) * 0.9);
                    if (a < 0.004) discard;
                    // Lit from the side the sun is on.
                    float side = dot(normalize(UNITY_MATRIX_V[0].xyz * i.q.x + UNITY_MATRIX_V[1].xyz * i.q.y + float3(0, 1e-3, 0)), _DumpSun.xyz) * 0.5 + 0.5;
                    float2 to = _DumpFire.xz - i.world.xz;
                    c *= float3(0.42, 0.47, 0.54) + float3(1.5, 1.08, 0.66) * (side * 0.6 + 0.2) + FIRELIGHT * (_DumpFire.w * 0.6 / (1.0 + dot(to, to) * 0.4));
                    c = DumpHaze(c, i.world);
                    return float4(DumpOut(c, 1.0).rgb * a, a);
                }
                if (look < 1.5) { a *= pow(saturate(1.0 - r), 2.0); return float4(DumpOut(c * (a * i.made.z), 1.0).rgb, 0.0); }
                if (look < 2.5)
                {
                    float2 q = float2(i.q.x, i.q.y * 0.5 + 0.5);
                    float lick = Fbm(float3(q.x * 1.8 + seed * 13.0, q.y * 1.6 - _DumpSun.w * 2.6, seed * 5.0 + _DumpSun.w * 0.6));
                    float body = (1.0 - q.y) * 1.25 + (lick - 0.55) * 1.7 - abs(q.x) * (1.0 + q.y * 1.2);
                    float hot = saturate(body) * smoothstep(0.0, 0.10, q.y) * a;
                    c = lerp(float3(1.0, 0.16, 0.02), float3(1.0, 0.72, 0.22), saturate(hot * 1.5)) * (hot * hot * 7.0 * i.made.z);
                    return float4(DumpOut(c, 1.0).rgb, saturate(hot * 1.2) * 0.5);
                }
                if (look < 3.5) { a *= saturate((1.0 - r) / soft); c *= i.made.z; }
                else { a *= saturate((1.0 - max(abs(i.q.x), abs(i.q.y))) / soft); c *= float3(1.1, 1.0, 0.9); }
                return float4(DumpOut(c, 1.0).rgb * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
