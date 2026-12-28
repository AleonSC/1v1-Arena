// The magnifying glass in front of the giant's eye: what a camera behind it sees, bent at the edge, with the window on it.
Shader "SmallTown/Glass"
{
    Properties { _MainTex ("What's seen through it", 2D) = "gray" {} }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;

            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at = v.texcoord.xy * 2.0 - 1.0;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float far = dot(i.at, i.at), edge = pow(saturate(far), 5.0);
                float2 p = i.at * (1.0 - 0.10 * (1.0 - far) - 0.22 * edge); // round, so it gathers what's at its edge
                float split = 0.012 * far;
                float3 c = float3(tex2D(_MainTex, p * (1.0 + split) * 0.5 + 0.5).r, tex2D(_MainTex, p * 0.5 + 0.5).g, tex2D(_MainTex, p * (1.0 - split) * 0.5 + 0.5).b);
                c = c * (1.04 - 0.55 * edge) + float3(0.02, 0.035, 0.04) * far;
                // The window, twice: on the front and, upside down, on the back.
                float2 a = (i.at - float2(-0.42, 0.52)) * float2(1.0, 1.5), b = (i.at - float2(0.50, -0.58)) * float2(1.2, 1.9);
                float bar = smoothstep(0.012, 0.03, abs(a.x + 0.25 * a.y)) * smoothstep(0.012, 0.03, abs(a.y));
                c += float3(0.85, 0.93, 1.0) * (0.30 * smoothstep(0.21, 0.15, length(a)) * bar + 0.10 * smoothstep(0.17, 0.08, length(b)));
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
