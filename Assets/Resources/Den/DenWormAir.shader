// What the wormhole's light does in the air. Pass 0: how far it is from one of its four spots to whatever is in the way. 1: the beams, at half the size. 2 and 3: those blurred, and on top of the picture.
Shader "Arena/DenWormAir"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4x4 _WormSee;
            float4 _WormFrom;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert (float4 vertex : POSITION) { v2f o; float4 p = mul(unity_ObjectToWorld, vertex); o.world = p.xyz; o.pos = mul(_WormSee, p); return o; }
            float4 frag (v2f i) : SV_Target { return distance(i.world, _WormFrom.xyz); }
            ENDCG
        }

        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Worm.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4x4 _WormBack; // from the picture to the scene
            float4 _WormAhead;  // which way the camera looks
            float4 _WormAxis;

            bool Lit(float3 p, int i)
            {
                float4 a = mul(_WormSees[i], float4(p, 1));
                if (a.w < 0.02) return true;
                float2 q = a.xy / a.w * 0.5 + 0.5;
                if (any(q < 0.004) || any(q > 0.996)) return true;
                q = (q + float2(i % 2, i / 2)) * 0.5;
                return min(UNITY_SAMPLE_TEX2D_LOD(_WormStill, q, 0).r, UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_WormMoves, _WormStill, q, 0).r) > distance(p, _WormSpots[i].xyz);
            }

            float4 frag (v2f_img i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos;
                float4 end = mul(_WormBack, float4(i.uv * 2 - 1, 0.5, 1));
                float3 ray = normalize(end.xyz / end.w - eye);
                float far = min(LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(i.uv, 0, 0))) / max(dot(ray, _WormAhead.xyz), 0.05), 7.5);
                float dith = frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715))));
                float3 c = 0;
                const int steps = 44;
                [loop] for (int k = 0; k < steps; k++)
                {
                    float3 p = eye + ray * (far * (k + dith) / steps), way = p - _WormAt.xyz;
                    if (way.z > -0.02 || p.x < -3.1) continue; // behind the door, or in the kitchen
                    float s = Swirl(way), d = length(way);
                    if (Lit(p, k % 4)) c += lerp(_WormIn.rgb, _WormOut.rgb, s) * ((0.2 + 1.5 * s * s) * saturate(-way.z / d * 1.1 + 0.05) / (d * d * 1.2 + 0.30));
                }
                return float4(c * (_WormAxis.w * far / steps * 0.30), 1);
            }
            ENDCG
        }

        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _MainTex_TexelSize;
        float3 Smear(float2 uv)
        {
            float3 c = 0;
            for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) c += tex2Dlod(_MainTex, float4(uv + _MainTex_TexelSize.xy * float2(x, y), 0, 0)).rgb;
            return c / 25;
        }
        ENDCG

        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag (v2f_img i) : SV_Target { return float4(Smear(i.uv), 1); }
            ENDCG
        }

        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend One One, Zero One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            half4 frag (v2f_img i) : SV_Target
            {
                float3 c = Smear(i.uv);
                #ifdef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                return half4(c, 0);
            }
            ENDCG
        }
    }
}
