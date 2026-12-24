// The visible beam of a torch: a cone of lit, dusty air. Put it on a cube scaled (width, width, length); the beam
// starts at the middle of the back face (-Z) and opens to fill the front one. Needs the camera's depth texture.
Shader "Arena/Light Beam"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Front
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            half4 _Color;
            sampler2D _NightNoise;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.pos = UnityWorldToClipPos(o.world);
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            #define STEPS 10

            half4 frag (v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, ray = normalize(i.world - eye);
                float2 at = i.screen.xy / i.screen.w;
                float solid = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, at)) / max(dot(ray, -UNITY_MATRIX_V[2].xyz), 0.05);

                // In the cube's own space the cone is |xy| < z / 2, for z from 0 to 1.
                float3 o = mul(unity_WorldToObject, float4(eye, 1.0)).xyz + float3(0.0, 0.0, 0.5);
                float3 d = mul((float3x3)unity_WorldToObject, ray);
                d.z = abs(d.z) < 0.00001 ? 0.00001 : d.z;
                float a = dot(d.xy, d.xy) - 0.25 * d.z * d.z, b = dot(o.xy, d.xy) - 0.25 * o.z * d.z, c = dot(o.xy, o.xy) - 0.25 * o.z * o.z;
                a = abs(a) < 0.0000001 ? 0.0000001 : a;
                float disc = b * b - a * c;
                clip(disc);
                float root = sqrt(max(disc, 0.0)), t0 = (-b - root) / a, t1 = (-b + root) / a;
                float first = min(t0, t1), last = max(t0, t1);
                float ends0 = (0.004 - o.z) / d.z, ends1 = (1.0 - o.z) / d.z;
                float tNear = max(min(ends0, ends1), 0.0), tFar = min(max(ends0, ends1), solid);
                if (a > 0.0) { tNear = max(tNear, first); tFar = min(tFar, last); }
                else if (d.z > 0.0) tNear = max(tNear, last);
                else tFar = min(tFar, first);
                clip(tFar - tNear);

                float reach = length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 0.0, 1.0)));
                float jitter = frac(52.9829189 * frac(dot(at * _ScreenParams.xy, float2(0.06711056, 0.00583715))));
                float stride = (tFar - tNear) / STEPS, sum = 0.0;
                for (int k = 0; k < STEPS; k++)
                {
                    float t = tNear + (k + jitter) * stride;
                    float3 p = o + d * t, w = eye + ray * t;
                    float across = length(p.xy) / max(p.z * 0.5, 0.0001), away = p.z * reach;
                    float dust = tex2Dlod(_NightNoise, float4(w.xz * 0.21 + w.y * 0.13 + _Time.y * float2(0.02, 0.013), 0.0, 0.0)).r;
                    sum += saturate(1.0 - across * across) * saturate(1.0 - p.z) / (1.0 + away * away * 0.09) * saturate(dust * 2.4 - 0.45);
                }
                return half4(_Color.rgb * _Color.a * sum * stride, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
