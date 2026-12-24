// Mist lying over the ground: a box of drifting fog, thickest at the bottom, that the camera can walk through.
// The box is the mesh's own (use a cube). Alpha is how thick it is. Needs the camera's depth texture.
Shader "Arena/Ground Mist"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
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

            #define STEPS 9

            half4 frag (v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, ray = normalize(i.world - eye);
                float3 ahead = -UNITY_MATRIX_V[2].xyz;
                float2 at = i.screen.xy / i.screen.w;
                float solid = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, at)) / max(dot(ray, ahead), 0.05);

                // Where the line of sight enters and leaves the box.
                float3 from = mul(unity_WorldToObject, float4(eye, 1.0)).xyz, along = mul((float3x3)unity_WorldToObject, ray);
                along = abs(along) < 0.00001 ? float3(0.00001, 0.00001, 0.00001) : along;
                float3 a = (-0.5 - from) / along, b = (0.5 - from) / along, lo = min(a, b), hi = max(a, b);
                float tNear = max(max(lo.x, max(lo.y, lo.z)), 0.0), tFar = min(min(hi.x, min(hi.y, hi.z)), min(solid, 34.0));
                clip(tFar - tNear - 0.001);

                float jitter = frac(52.9829189 * frac(dot(at * _ScreenParams.xy, float2(0.06711056, 0.00583715))));
                float stride = (tFar - tNear) / STEPS, thick = 0.0;
                for (int k = 0; k < STEPS; k++)
                {
                    float t = tNear + (k + jitter) * stride;
                    float3 p = eye + ray * t;
                    float height = saturate(from.y + along.y * t + 0.5); // 0 at the bottom of the box, 1 at the top
                    float2 drift = _Time.y * float2(0.011, 0.006);
                    float n = tex2Dlod(_NightNoise, float4(p.xz * 0.034 + drift, 0.0, 0.0)).r * 0.65
                            + tex2Dlod(_NightNoise, float4(p.xz * 0.11 - drift * 1.7 + p.y * 0.05, 0.0, 0.0)).r * 0.35;
                    float low = 1.0 - height;
                    // Thin right around you, so nobody trips over what's at their feet.
                    thick += low * low * saturate(n * 3.2 - 1.05) * saturate((t - 1.5) * 0.14);
                }
                float3 moon = normalize(float3(-0.814, 0.5, -0.296)); // Graveyard.MoonAt
                float cover = 1.0 - exp(-thick * stride * _Color.a);
                half3 c = _Color.rgb * (0.75 + 0.8 * pow(saturate(dot(ray, moon)), 3.0));
                float fog = unity_FogParams.x * (tNear + tFar) * 0.35;
                c = lerp(unity_FogColor.rgb, c, saturate(exp2(-fog * fog)));
                return half4(c, cover);
            }
            ENDCG
        }
    }
    Fallback Off
}
