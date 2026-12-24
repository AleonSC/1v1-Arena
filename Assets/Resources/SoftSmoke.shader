// A puff of smoke, dust or breath: a ragged billboard that melts into whatever it touches.
// Put it on a cube, like Soft Glow. Needs the camera's depth texture.
Shader "Arena/Soft Smoke"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            half4 _Color;
            sampler2D _NightNoise;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct v2f { float4 pos : SV_POSITION; float4 at : TEXCOORD0; float4 screen : TEXCOORD1; UNITY_FOG_COORDS(2) };

            v2f vert (float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                float3 centre = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                float size = length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0)));
                float2 corner = vertex.xy * step(0.5, normal.z);
                float3 eye = mul(UNITY_MATRIX_V, float4(centre, 1.0)).xyz;
                eye.xy += corner * size;
                o.pos = mul(UNITY_MATRIX_P, float4(eye, 1.0));
                o.at = float4(corner * 2.0, normalize(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0))).xz * 3.0); // each puff its own ragged edge
                o.screen = ComputeScreenPos(o.pos);
                o.screen.z = -eye.z;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half n = tex2D(_NightNoise, i.at.xy * 0.16 + i.at.zw + _Time.y * 0.012).r;
                half a = saturate(1.0 - length(i.at.xy)) * saturate(n * 2.6 - 0.55);
                float behind = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.screen.xy / i.screen.w));
                a *= saturate((behind - i.screen.z) * 2.5) * saturate((i.screen.z - 0.25) * 1.5);
                half4 c = half4(_Color.rgb * (0.75 + n * 0.5), a * _Color.a);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
