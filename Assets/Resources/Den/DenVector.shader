// The picture on the arcade cabinet. First the game's triangles (Den/Sim/VectorPicture.cs), added up in the colours they were picked
// in, whichever way the project is set; then the finished picture, with a little glow round whatever is bright, for the glass.
Shader "Arena/DenVector"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("What the first pass has drawn", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float3 soft : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 soft : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.soft = v.soft;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half near = saturate(1 - length(i.soft.xy)), a = i.color.a * near * near;
                return half4(i.color.rgb * a, a * (1 - i.soft.z)); // z: 1 only adds light
            }
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Den.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            half4 frag (v2f_img i) : SV_Target
            {
                half3 c = tex2D(_MainTex, i.uv).rgb, halo = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 way = float2(cos(k * 0.785398), sin(k * 0.785398)) * _MainTex_TexelSize.xy;
                    halo += max(0, tex2D(_MainTex, i.uv + way * 3).rgb - 0.35) + max(0, tex2D(_MainTex, i.uv + way * 7).rgb - 0.35) * 0.6;
                }
                return Out(Pick(saturate(c + halo * 0.06)), 1);
            }
            ENDCG
        }
    }
}
