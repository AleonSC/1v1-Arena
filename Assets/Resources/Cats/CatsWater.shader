// The pond: the sky in it, the fish under it, and rings where something fell in.
Shader "Cats/Water"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cats.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float edge : TEXCOORD1; };

            v2f vert(float4 vertex : POSITION, float2 uv : TEXCOORD0)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.edge = uv.x;
                return o;
            }

            float High(float2 p)
            {
                float t = _CatsSun.w;
                float h = (Noise(float3(p * 5.0 + t * float2(0.35, 0.1), t * 0.5)) + 0.5 * Noise(float3(p * 13.0 - t * float2(0.5, 0.3), t * 0.8))) * 0.0045;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    float age = _CatsRing[i].z, far = length(p - _CatsRing[i].xy), front = far - age * 0.85;
                    h += _CatsRing[i].w * 0.020 * exp(-front * front * 60.0) * sin(front * 48.0) * saturate(1.0 - age * 0.45) * step(0.0, age);
                }
                return h;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float e = 0.012, h = High(p);
                float3 n = normalize(float3((h - High(p + float2(e, 0.0))) / e, 1.0, (h - High(p + float2(0.0, e))) / e));
                float3 v = normalize(_WorldSpaceCameraPos - i.world), r = reflect(-v, n), l = _CatsSun.xyz;
                r.y = abs(r.y);
                float f = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float cloud = smoothstep(0.50, 0.75, Fbm(float3(r.xz / (r.y + 0.25) * 1.2 + _CatsSun.w * 0.01, 3.0)));
                float3 sky = lerp(CatsHeaven(r), float3(1.15, 0.95, 0.80), cloud * 0.4);
                sky = lerp(float3(0.10, 0.12, 0.05), sky, smoothstep(0.02, 0.26, r.y)); // the fence and what grows by it
                float glint = pow(saturate(dot(r, l)), 420.0) * 26.0 + pow(saturate(dot(r, l)), 40.0) * 0.5;
                float3 deep = float3(0.022, 0.052, 0.034) * (0.7 + _CatsSunLook.rgb * 0.25);
                float body = lerp(0.62, 0.30, smoothstep(0.55, 1.0, i.edge)), a = saturate(body + f);
                float3 c = (deep * body * (1.0 - f) + sky * f) / max(a, 1e-3) + _CatsSunLook.rgb * glint * 0.4;
                c += smoothstep(0.955, 0.99, i.edge + (Noise(float3(p * 22.0, _CatsSun.w * 0.4)) - 0.5) * 0.05) * 0.10;
                float4 air = CatsAir(i.world);
                return CatsOut(c * air.a + air.rgb, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
