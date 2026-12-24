// The fires in the Egyptian room's braziers. On a cube, which it folds into a sheet that stands upright and turns to
// face whoever is looking. They burn on the mains, like the other lamps.
Shader "Arena/Heist Flame"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+6" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Blend One One
        Cull Back
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Heist.cginc"

            sampler2D _NightNoise;

            struct v2f { float4 pos : SV_POSITION; float3 at : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                float3 foot = mul(unity_ObjectToWorld, float4(0, -0.5, 0, 1)).xyz, tip = mul(unity_ObjectToWorld, float4(0, 0.5, 0, 1)).xyz;
                float wide = length(mul(unity_ObjectToWorld, float4(1, 0, 0, 0)).xyz);
                float2 to = normalize(_WorldSpaceCameraPos.xz - foot.xz + 1e-4);
                float3 p = lerp(foot, tip, vertex.y + 0.5) + float3(-to.y, 0, to.x) * vertex.x * wide;
                o.pos = UnityWorldToClipPos(p);
                o.at = float3(vertex.x * 2, vertex.y + 0.5, dot(foot, float3(0.37, 0, 0.73))); // the last one sets each fire apart
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float x = i.at.x, y = i.at.y, t = _Time.y;
                float slow = tex2D(_NightNoise, float2(i.at.z + x * 0.06, y * 0.12 - t * 0.21)).r - 0.5;
                float quick = tex2D(_NightNoise, float2(i.at.z * 1.7 + x * 0.22, y * 0.26 - t * 0.62)).r;
                x += slow * 1.5 * y;
                float wide = 0.8 * smoothstep(-0.06, 0.16, y) * pow(saturate(1 - y), 0.7);
                float body = saturate((wide - abs(x)) * 2.4);
                body = saturate(body * 1.5 - quick * (0.25 + 1.5 * y)) * smoothstep(0, 0.05, y);
                half3 c = lerp(half3(1, 0.1, 0.008), half3(1, 0.56, 0.16), saturate(body * 1.3)) * body * 1.5;
                return Over(c * _HeistPower.y, 0, 0.12);
            }
            ENDCG
        }
    }
    Fallback Off
}
