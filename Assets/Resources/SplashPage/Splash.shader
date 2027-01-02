// Ink on paper: flat colours, and dots on some of them. The mesh has everything in the order it was drawn, each part a hair nearer
// than the one before (SplashPage/Sheet.cs). Drawn twice: first all the parts, then whatever must stay inside its own part, which is only
// let through where that part is what shows (_Test: 3 is Equal).
Shader "Splash/Ink"
{
    Properties { _Test ("Depth test", Float) = 4 }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off ZWrite On ZTest [_Test]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float3 dots : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 dots : TEXCOORD0; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.dots = v.dots;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed3 c = i.color.rgb;
                float2 q = abs(frac(i.dots.xy) - 0.5);
                float far = min(length(q), length(0.5 - q)); // one in the middle of every square, and one on its corners
                float soft = 0.7 * max(length(ddx(i.dots.xy)), length(ddy(i.dots.xy)));
                // On its way out: only dots of it are left
                clip(i.color.a > 0.998 ? 1 : 0.52 * sqrt(i.color.a) - far);
                float dot = i.dots.z > 0.001 ? saturate((i.dots.z - far) / max(soft, 0.0001) + 0.5) : 0;
                // Too small to be seen one by one: then an even grey, without a pattern of its own
                float even = saturate(soft * 3.2 - 1);
                dot = lerp(dot, min(1, 6.2832 * i.dots.z * i.dots.z), even);
                fixed3 other = c.r + c.g + c.b > 1.5 ? fixed3(0.055, 0.051, 0.063) : fixed3(0.969, 0.969, 0.957);
                c = lerp(c, other, dot);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
