// The evening sky: sun, clouds lit from below, and the hills across the water. A big ball around the camera.
Shader "Arena/Updraft Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // As far away as anything can be.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * (_ProjectionParams.z * 0.9), 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                half3 c = Sky(d);
                float s = dot(d, SUN), t = _FoldTime.x;
                c += half3(9.0, 5.2, 2.2) * smoothstep(0.99925, 0.99960, s);
                if (d.y > 0.01)
                {
                    // Two sheets of cloud, thin ones far up and heavier ones low over the water.
                    float2 p = d.xz / (d.y + 0.11), wind = _FoldTime.yz * t;
                    float thin = Clouds(p * float2(0.55, 1.5) + wind * 0.004 + 3.0), heavy = Clouds(p * float2(0.42, 0.95) + wind * 0.007 + 31.0);
                    float a = smoothstep(0.50, 0.86, thin) * 0.50 * smoothstep(0.02, 0.22, d.y);
                    float b = smoothstep(0.53, 0.72, heavy) * smoothstep(0.03, 0.10, d.y) * smoothstep(0.75, 0.25, d.y);
                    float edge = Clouds(p * float2(0.42, 0.95) + wind * 0.007 + 31.0 + SUN.xz * 0.16), lit = saturate((heavy - edge) * 5 + 0.45);
                    float near = pow(saturate(s * 0.5 + 0.5), 3);
                    c = lerp(c, lerp(half3(0.42, 0.30, 0.36), half3(1.35, 0.66, 0.34), near), a);
                    half3 under = lerp(half3(0.52, 0.27, 0.28), half3(1.75, 0.80, 0.34), near), body = lerp(half3(0.13, 0.13, 0.21), half3(0.36, 0.20, 0.21), near);
                    c = lerp(c, lerp(body, under, lit), b * 0.88);
                }
                // Hills, and a few lamps on them.
                float turn = atan2(d.x, d.z), high = 0.012 + 0.030 * Noise(float2(turn * 3.1 + 5, 2)) + 0.012 * Noise(float2(turn * 11, 7)) + 0.003 * Noise(float2(turn * 60, 1));
                high *= smoothstep(-0.1, 0.5, d.z + 0.6);
                half3 hill = lerp(half3(0.16, 0.12, 0.19), Sky(normalize(float3(d.x, 0.03, d.z))), 0.62);
                float2 cell = float2(turn * 420, d.y * 420), id = floor(cell);
                float lamp = step(0.93, Hash(id)) * smoothstep(0.45, 0.1, length(cell - id - 0.5)) * smoothstep(high * 0.75, high * 0.2, d.y);
                c = lerp(c, hill + half3(1.4, 0.8, 0.35) * lamp * 0.6, smoothstep(high + 0.0012, high - 0.0004, d.y));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
