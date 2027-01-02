// The backdrop behind the street: a sheet of clay, rolled out by hand, with a sun stuck on it. The clouds hang in front of that (Art/KickTheCan/street.py).
Shader "Arena/TinSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.way = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + v.vertex.xyz * 200, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way), sun = normalize(float3(-0.10, 0.20, 1));
                float disc = acos(clamp(dot(d, sun), -1, 1)), on = smoothstep(0.128, 0.122, disc);
                // Smeared on from left to right, and thicker where the sun is
                float3 p = float3(d.x * 5, d.y * 17, d.z * 5); float a = Noise3(p), b = Noise3(p * 2.7 + 5), high = a * 0.05 + b * 0.022 + sin(Noise3(d * 26) * 80) * 0.0011 + on * 0.05 * sqrt(saturate(1 - disc * disc / 0.0164));
                float3 n = Dented(-d, d, high, 0.42);
                float3 c = lerp(Heaven(d) * (0.90 + 0.2 * a), float3(1.75, 1.18, 0.44), on);
                c *= clamp(1 + 1.1 * dot(n + d, float3(-0.5, 0.8, 0)), 0.6, 1.5);
                c += float3(1.0, 0.55, 0.22) * pow(saturate(1 - disc * 1.2), 4) * 0.25 * (1 - on);
                return half4(Film(c), 0.62);
            }
            ENDCG
        }
    }
}
