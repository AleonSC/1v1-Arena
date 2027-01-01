// The walls of light behind the bikes, and the white ring when somebody breaks the sound barrier. TEXCOORD0: how high up, how far back,
// whose (2: the ring), how much of it there is.
Shader "Arena/HalfPipe/Light"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, Zero OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HalfPipe.cginc"

            struct appdata { float4 vertex : POSITION; float4 at : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 at : TEXCOORD0; };

            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.at = v.at; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float y = i.at.x;
                if (i.at.z > 1.5) return float4(1.0, 1.0, 1.0, i.at.w * smoothstep(0.0, 1.0, 1.0 - abs(y * 2.0 - 1.0)));
                int who = i.at.z > 0.5 ? 1 : 0;
                // It flows out of the back wheel (HalfView.cs lets it rise from there), and is still white with heat
                float born = smoothstep(1.2, 2.8, i.at.y), hot = 1.0 - smoothstep(2.0, 15.0, i.at.y);
                float3 c = lerp(_HalfC[who].rgb, float3(1.0, 1.0, 1.0), max(smoothstep(0.9, 0.95, y) * 0.75 + 0.1 * y, hot * 0.55));
                return float4(c, born * (0.72 + 0.25 * smoothstep(0.88, 0.94, y)) * (1.0 - smoothstep(Solid, 1.0, i.at.y / _HalfB[who].z)) * i.at.w);
            }
            ENDCG
        }
    }
}
