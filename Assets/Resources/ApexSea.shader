// The water round Apex Rush's harbour at night: black, choppy, and full of the lamps and the neon on the quays.
Shader "Arena/Apex Sea"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ APEX_INTRO
            #define APEX_HARBOUR
            #include "ApexArt.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = ApexLift(mul(unity_ObjectToWorld, vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.world;
                float far = length(v);
                v /= far;
                float2 p = i.world.xz, t = float2(0.010, 0.007) * _ApexTime;
                float2 a = tex2D(_ApexNoise, p * 0.011 + t).gb - 0.5, b = tex2D(_ApexNoise, p * 0.037 - t * 1.7).gr - 0.5, c = tex2D(_ApexNoise, p.yx * 0.13 + t * 3.0).gr - 0.5;
                float calm = 1.0 / (1.0 + far * 0.004);
                float2 slope = a * 0.20 + b * 0.16 + c * 0.14 * calm;
                float3 n = normalize(float3(slope.x, 1.0, slope.y));
                float fresnel = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);

                float3 look = reflect(-v, n);
                look.y = abs(look.y);
                float3 seen = ApexAround(look, 0.12) + float3(0.42, 0.50, 0.72) * _ApexBolt * 0.4 * saturate(look.z), glow = 0.0;
                // Every lamp makes a trail of glitter towards the eye. How long and how wide goes by how far off it is.
                int count = (int)_ApexLampCount;
                float3 flat1 = normalize(float3(v.x, 0.0, v.z) + 0.00001);
                for (int k = 0; k < 20; k++)
                {
                    if (k >= count) break;
                    float3 d = _ApexLampAt[k].xyz - i.world;
                    float away = dot(d, d), reach = _ApexLampAt[k].w, off = sqrt(away);
                    float3 l = d / off, h = normalize(l + v);
                    // The slope the water needs here to show it, along the line of sight and across it.
                    float2 need = h.xz / max(h.y, 0.05) - slope;
                    float along = dot(need, flat1.xz), across = need.x * flat1.z - need.y * flat1.x;
                    float glint = exp(-along * along * 26.0 - across * across * 380.0);
                    seen += _ApexLampColor[k].rgb * glint * 5.0 / (1.0 + away / (reach * reach * 2.0));
                    float fade = saturate(1.0 - away / (reach * reach * 2.2));
                    glow += _ApexLampColor[k].rgb * fade * fade;
                }
                float3 light = lerp(float3(0.004, 0.012, 0.015) + glow * float3(0.010, 0.026, 0.028), seen, saturate(fresnel * 1.5 + 0.06));
                float foam = smoothstep(0.70, 0.86, tex2D(_ApexNoise, p * 0.05 + t * 2.0).g * 0.6 + tex2D(_ApexNoise, p * 0.21 - t).g * 0.5) * calm;
                light += foam * (float3(0.030, 0.040, 0.045) + glow * 0.10);
                return ApexEmerge(float4(ApexOut(ApexHaze(light, i.world)), 1.0), i.world, false);
            }
            ENDCG
        }
    }
    Fallback Off
}
