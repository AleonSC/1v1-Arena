// Everything made of light in Saber Duel: blades, streaks, sparks, waves. Scripts/Scenarios/SaberDuel/SaberGlow.cs builds
// the mesh. Adds to what's behind it, and goes past 1 where it should bloom.
Shader "Arena/Saber Glow"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+30" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        Cull Off
        ZWrite Off
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            // uv: xy where in the shape, -1..1. z: how bright. w: kind (0 soft, 1 hard core, 2 ring, 3 flat, x from faint to full)
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color.rgb;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float d = length(i.uv.xy), away = saturate(1.0 - d), light;
                if (i.uv.w < 0.5) light = away * away * (0.55 + 0.45 * away);
                else if (i.uv.w < 1.5) { float soft = max(fwidth(d), 0.02); light = smoothstep(1.0, 1.0 - soft * 1.6, d) * (0.78 + 0.22 * away); }
                else if (i.uv.w < 2.5) { float r = (d - 0.88) * 9.0; light = exp(-r * r) * saturate((1.0 - d) * 14.0); }
                else light = i.uv.x * i.uv.x;
                float3 c = i.color * light * i.uv.z;
                #ifndef UNITY_COLORSPACE_GAMMA
                c *= c * (c * 0.305306011 + 0.682171111) + 0.012522878;
                #endif
                return float4(c, 0.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
