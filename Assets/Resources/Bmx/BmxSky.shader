// The sky over the park, an hour before sunset, on a dome round the camera: warm at the bottom, with long thin clouds.
Shader "Bmx/Sky"
{
    Properties
    {
        _Sun ("Direction to the sun", Vector) = (-0.62, 0.42, 0.66, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Sun;
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.dir = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(vertex.xyz * 50 + _WorldSpaceCameraPos, 1));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 1e-6;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                return o;
            }

            float hash (float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float speckle (float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir), sun = normalize(_Sun.xyz);
                float up = max(d.y, 0.0), to = saturate(dot(d, sun));
                float3 col = lerp(float3(1.00, 0.80, 0.58), float3(0.62, 0.74, 0.86), smoothstep(0.0, 0.24, up));
                col = lerp(col, float3(0.20, 0.44, 0.76), smoothstep(0.12, 0.75, up));
                float2 at = d.xz / (d.y + 0.16);
                float cloud = speckle(at * float2(0.7, 2.1) + _Time.x * 0.12) * 0.55 + speckle(at * float2(1.9, 5.0) - _Time.x * 0.1) * 0.3 + speckle(at * float2(5.0, 11.0)) * 0.15;
                cloud = smoothstep(0.50, 0.82, cloud) * smoothstep(0.03, 0.18, up);
                col = lerp(col, lerp(float3(1.0, 0.93, 0.86), float3(1.0, 0.78, 0.55), pow(to, 3.0)), cloud * 0.8);
                col += float3(1.0, 0.72, 0.38) * (pow(to, 8.0) * 0.18 + pow(to, 90.0) * 0.45) + float3(1.0, 0.92, 0.75) * smoothstep(0.9990, 0.9995, to) * 2.0;
                #ifndef UNITY_COLORSPACE_GAMMA
                col = GammaToLinearSpace(col);
                #endif
                return half4(col, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
