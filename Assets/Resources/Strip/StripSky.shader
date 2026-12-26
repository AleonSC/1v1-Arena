// The end of the day, on a dome that goes along with every camera: half a sun at the end of the road, and the first stars.
Shader "Arena/StripSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 700, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                half3 c = Sky(d) + SunGlow(d);
                // Long thin clouds, lit from below.
                float turn = atan2(d.x, d.z), h = d.y;
                float a = Noise(float2(turn * 3.1 + 4, h * 34)) * 0.6 + Noise(float2(turn * 8.3, h * 90 + 9)) * 0.4;
                half cloud = smoothstep(0.52, 0.80, a) * smoothstep(0.015, 0.06, h) * smoothstep(0.42, 0.12, h);
                half toward = pow(saturate(dot(normalize(d.xz), SUN.xz) * 0.5 + 0.5), 3);
                c = lerp(c, lerp(half3(0.09, 0.05, 0.13), half3(1.25, 0.34, 0.24), toward), cloud * 0.62);
                // The sun, as wide as it only gets down there, with the haze lying across it.
                float up = d.y - SUN.y, r = length(float3(d.x, d.y, d.z) - SUN);
                half disc = smoothstep(0.0445, 0.0425, r);
                half bands = 1 - 0.55 * smoothstep(0.35, 0.7, abs(frac(up * 95) * 2 - 1)) * smoothstep(0.034, 0.004, up);
                c = lerp(c, lerp(half3(5.4, 1.15, 0.28), half3(6.0, 3.1, 0.85), saturate(up / 0.042)) * bands, disc);
                // Stars.
                float2 g = float2(turn * 60, d.y * 70); float2 cell = floor(g); float s = Hash(cell + 3);
                float2 f = frac(g) - 0.5 - (float2(Hash(cell + 11), Hash(cell + 27)) - 0.5) * 0.7;
                f.x *= length(d.xz);
                c += (1 - toward * 0.8) * smoothstep(0.16, 0.45, h) * step(0.86, s) * exp(-dot(f, f) * 160) * (s - 0.8) * 5 * half3(0.8, 0.85, 1);
                c = lerp(c, half3(0.03, 0.022, 0.03), smoothstep(-0.01, -0.06, d.y));
                return Out(Calm(c), 1);
            }
            ENDCG
        }
    }
}
