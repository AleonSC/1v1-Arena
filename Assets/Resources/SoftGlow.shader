// A round light in the air: flames, eyes, embers, sparks. Always faces the camera and adds to what's behind it.
// Put it on a cube (its bounds are right from every side); only the near face is used. Alpha is the brightness.
Shader "Arena/Soft Glow"
{
    Properties { _Color ("Colour", Color) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            half4 _Color;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; UNITY_FOG_COORDS(1) };

            v2f vert (float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                float3 centre = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                float2 size = float2(length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0))), length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 1.0, 0.0))));
                float2 corner = vertex.xy * step(0.5, normal.z); // the other five faces fold up to nothing
                float3 eye = mul(UNITY_MATRIX_V, float4(centre, 1.0)).xyz;
                eye += normalize(-eye) * min(size.x * 0.25, length(eye) * 0.5); // clear of whatever it sits on
                eye.xy += corner * size;
                o.pos = mul(UNITY_MATRIX_P, float4(eye, 1.0));
                o.at = corner * 2.0;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half away = saturate(1.0 - length(i.at));
                half soft = away * away;
                half3 c = _Color.rgb * _Color.a * (soft * 0.55 + soft * soft * soft * 1.6);
                UNITY_APPLY_FOG_COLOR(i.fogCoord, c, half4(0.0, 0.0, 0.0, 0.0));
                return half4(c, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
