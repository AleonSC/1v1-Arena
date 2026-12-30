// Smoke, sparks, drops, dust and splinters: squares that turn to face whoever looks. uv: which corner, -1 to 1; normal: which way it
// flies, stretched along it; uv1: x how big, y what it is (0 smoke, 1 spark, 2 blood, 3 glass, 4 letters on a board, 5 a glow).
Shader "Arena/HushSpark"
{
    Properties { _Letters ("The board's letters", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hushed.cginc"
            sampler2D _Letters;
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; half4 color : COLOR; half3 light : TEXCOORD1; float far : TEXCOORD2; };
            v2f vert (float4 vertex : POSITION, float3 normal : NORMAL, float2 uv : TEXCOORD0, float2 uv1 : TEXCOORD1, half4 color : COLOR)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(vertex.xyz, 1)).xyz;
                o.light = 1;
                if (uv1.y < 3.5 || uv1.y > 4.5)
                {
                    float3 view = normalize(_WorldSpaceCameraPos - p), up = UNITY_MATRIX_V[1].xyz;
                    float fast = length(normal);
                    if (fast > 0.01) up = normalize(normal - view * dot(normal, view) + 1e-4);
                    float3 side = normalize(cross(up, view));
                    if (uv1.y < 0.5 || uv1.y > 1.5 && uv1.y < 3.5) o.light = AirLight(p, half3(0, 1, 0), float4(0, 1, 0, 1));
                    p += (side * uv.x + up * uv.y * (1 + fast)) * uv1.x;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = float4(uv, uv1);
                o.far = distance(_WorldSpaceCameraPos, p);
                o.color = half4(Pick(color.rgb), color.a);
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float kind = i.uv.w, r = dot(i.uv.xy, i.uv.xy);
                if (kind > 3.5 && kind < 4.5) { half a = tex2D(_Letters, i.uv.xy).r * i.color.a; return half4(Out(i.color.rgb * 2.2, 1).rgb * a, a); }
                half k = saturate(1 - r);
                if (kind < 0.5) { half a = k * k * i.color.a; return half4(Out(Night(i.color.rgb * i.light, Bright(i.light), i.far, Gloom(), 0), 1).rgb * a, a); }
                if (kind < 1.5) return half4(Out(i.color.rgb * 4, 1).rgb * k * i.color.a, 0);
                if (kind > 4.5) return half4(Out(i.color.rgb, 1).rgb * k * k * i.color.a, 0);
                half a = smoothstep(0, 0.35, k) * i.color.a;
                half3 c = i.color.rgb * i.light * (kind > 2.5 ? 1.6 : 1) + (kind > 2.5 ? i.light * 0.6 * step(0.5, frac(i.uv.x * 1.7 + i.uv.y)) : 0);
                return half4(Out(Night(c, Bright(i.light), i.far, Gloom(), 0), 1).rgb * a, a);
            }
            ENDCG
        }
    }
}
