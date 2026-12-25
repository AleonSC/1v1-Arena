// Squares that face the camera: dust, sparks, streaks, the light over the gold block. Every corner of a square sits at its middle; uv
// says which corner it is and how far out it goes. made.x: 0 dust, 1 light, 2 a beam that stands upright, 3 a plain dot, 4 a ring.
Shader "Blockfall/Puff"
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
            #include "Fall.cginc"

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 made : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 q : TEXCOORD1; float4 made : TEXCOORD2; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                if (v.made.x > 1.5 && v.made.x < 2.5) { right = normalize(float3(right.x, 0.0, right.z)); up = float3(0, 1, 0); }
                float c = cos(v.made.w), s = sin(v.made.w);
                float2 q = float2(v.uv.x * v.uv.z * c - v.uv.y * v.uv.w * s, v.uv.x * v.uv.z * s + v.uv.y * v.uv.w * c);
                o.world = v.vertex.xyz + right * q.x + up * q.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.q = v.uv.xy; o.made = v.made; o.color = v.color;
                // A beam that somebody stands in would hide everything from them.
                if (v.made.x > 1.5 && v.made.x < 2.5) o.color.a *= lerp(0.12, 1.0, smoothstep(1.5, 5.0, length(_WorldSpaceCameraPos.xz - v.vertex.xz)));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = Pick(i.color.rgb);
                float a = i.color.a * smoothstep(0.35, 1.3, length(_WorldSpaceCameraPos - i.world)), r = length(i.q), look = i.made.x, seed = i.made.y, soft = max(fwidth(r), 0.02);
                if (look < 0.5)
                {
                    float torn = Fbm(float3(i.q * 1.7 + seed * 19.0, seed * 7.0 + _FallTime.x * 0.25));
                    a *= smoothstep(1.0, 0.25, r + (torn - 0.5) * 0.9);
                    if (a < 0.004) discard;
                    float side = i.q.y * UNITY_MATRIX_V[1].y * 0.5 + 0.5;
                    c *= float3(0.40, 0.44, 0.50) + float3(1.1, 1.0, 0.9) * (side * 0.7 + 0.15) + Pick(_FallLamp.rgb) * (_FallLamp.a * 0.18);
                    c = FallHaze(c, i.world);
                    return float4(FallOut(c, 1.0).rgb * a, a);
                }
                if (look < 1.5) { a *= pow(saturate(1.0 - r), 2.0); return float4(FallOut(c * (a * i.made.z), 1.0).rgb, 0.0); }
                if (look < 2.5)
                {
                    float up = i.q.y * 0.5 + 0.5;
                    a *= pow(saturate(1.0 - abs(i.q.x)), 2.2) * (1.0 - up) * smoothstep(0.0, 0.02, up) * (0.8 + 0.2 * Noise(float3(i.q.x * 3.0, up * 9.0 - _FallTime.x * 1.4, seed)));
                    return float4(FallOut(c * (a * i.made.z), 1.0).rgb, 0.0);
                }
                if (look < 3.5) { a *= saturate((1.0 - r) / soft); c *= i.made.z; }
                else { float w = 0.10; a *= saturate(1.0 - abs(r - 0.86) / w); c *= i.made.z; return float4(FallOut(c * a, 1.0).rgb, a * 0.2); }
                return float4(FallOut(c, 1.0).rgb * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
