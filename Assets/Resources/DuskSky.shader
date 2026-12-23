// Dusk gradient with a low sun and faint stars.
Shader "Arena/Dusk Sky"
{
    Properties
    {
        _SunDirection ("Direction to sun", Vector) = (-0.68, 0.17, 0.71, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _SunDirection;

            struct appdata { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash (float3 p)
            {
                p = frac(p * 0.3183 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float h = max(d.y, 0.0);

                float3 col = lerp(float3(0.95, 0.36, 0.16), float3(0.36, 0.12, 0.27), smoothstep(0.0, 0.16, h));
                col = lerp(col, float3(0.035, 0.04, 0.13), smoothstep(0.08, 0.55, h));

                float a = max(dot(d, normalize(_SunDirection.xyz)), 0.0);
                col += float3(1.0, 0.45, 0.18) * (pow(a, 6.0) * 0.35 + pow(a, 60.0) * 0.7);
                col += float3(1.0, 0.75, 0.45) * smoothstep(0.9985, 0.9992, a) * 4.0;

                float star = step(0.9975, hash(floor(d * 220.0)));
                col += star * smoothstep(0.25, 0.7, h) * 0.5;
                #ifdef UNITY_COLORSPACE_GAMMA
                col = LinearToGammaSpace(col);
                #endif
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
