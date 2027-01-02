// The islands and all that stands on them. Vertex colours are the paint, alpha how open to the sky it is.
// uv.x says what it is: 0 rock, 0.5 something built, 1 leaves. uv.y is how much sun gets there past the other islands.
Shader "Arena/Ace Land"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ace.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            // A normal on ground that climbs like that.
            float3 Bumped(float3 n, float3 climb) { return normalize(n - climb + n * dot(climb, n)); }

            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, n = normalize(i.normal);
                float far = length(p - _WorldSpaceCameraPos), near = saturate(1.25 - far / 700);
                half rock = saturate(1 - i.uv.x * 4), leaf = saturate(i.uv.x * 4 - 3), sky = i.color.a, sun = i.uv.y;
                half3 paint = Pick(i.color.rgb);
                float3 m = n;
                half through = 0;

                if (rock > 0.5)
                {
                    // Streaks where the rain runs down, layers across them, and grain
                    float4 Streak = Face(p, n, float2(0.23, 0.018)), Grain = Face(p, n, float2(0.42, 0.24)), Fine = Face(p, n, float2(1.5, 1.1));
                    float3 Layer = Slope(float2(p.y * 0.34 + Noise(p.xz * 0.03) * 6, 2.7));
                    float streak = Streak.w, layer = Layer.x, grain = Grain.w, fine = Fine.w;
                    float side = saturate(1.2 - abs(n.y) * 1.5);
                    paint *= lerp(1, 0.52 + 0.75 * streak, side) * (0.82 + 0.34 * layer) * (0.80 + 0.4 * grain);
                    paint = lerp(paint, paint * half3(0.62, 0.66, 0.72), smoothstep(0.58, 0.8, streak * 0.6 + grain * 0.4) * side * 0.8);
                    m = Bumped(n, (Grain.xyz * 1.5 + Fine.xyz * 0.42 * near + float3(0, Layer.y * 0.3, 0) * side + Streak.xyz * 1.2 * side) * near);
                    // Grass wherever it is flat enough, more of it higher up
                    float grass = smoothstep(0.40, 0.62, n.y + (grain - 0.5) * 0.75 + (fine - 0.5) * 0.3) * smoothstep(5, 13, p.y + grain * 6);
                    half3 green = lerp(half3(0.075, 0.17, 0.028), half3(0.19, 0.27, 0.05), Noise(p.xz * 0.07 + 9)) * (0.6 + 0.8 * fine);
                    paint = lerp(paint, green, grass);
                    // Dark and slippery where the waves reach
                    paint *= lerp(half3(0.26, 0.32, 0.28), half3(1, 1, 1), smoothstep(1.5, 5.5, p.y + grain * 2.5));
                }
                else if (leaf > 0.5)
                {
                    float4 clump = Face(p, n, float2(0.62, 0.62)), fine = Face(p, n, float2(1.9, 1.9));
                    paint *= 0.45 + 0.75 * clump.w + 0.35 * fine.w;
                    m = Bumped(n, (clump.xyz * 1.4 + fine.xyz * 0.4 * near) * near);
                    through = 0.35;
                }

                float shine = dot(m, _AceSun.xyz);
                sun *= CloudShade(p);
                half lit = lerp(saturate(shine), saturate(shine * 0.6 + 0.4), through) * sun;
                half3 c = paint * (SUNLIGHT * lit * (0.55 + 0.45 * sky) + Around(m) * sky * 1.05);
                c += paint * half3(0.9, 1.0, 0.3) * through * sun * pow(saturate(dot(normalize(p - _WorldSpaceCameraPos), _AceSun.xyz)), 3) * 0.6;
                // What the water throws back up
                c += paint * half3(0.06, 0.20, 0.20) * saturate(0.5 - m.y * 0.6) * exp(-max(p.y, 0) * 0.03) * sky;
                return Out(Haze(c, p), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
