// Sparks, rings, dust and glows: squares that PushFx.cs puts where they belong. uv2.x: 0 a soft spot, 1 a ring, 2 a spark, 3 smoke, 4 a star.
Shader "Push/Fx"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Cull Off ZWrite Off
            Blend One OneMinusSrcAlpha // smoke covers, the rest only adds
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Push.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float kind : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color; o.uv = v.uv; o.kind = v.kind.x;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv; float far = length(p);
                half a;
                if (i.kind < 0.5) { a = saturate(1 - far); a *= a; }
                else if (i.kind < 1.5) a = smoothstep(0.16, 0, abs(far - 0.82)) + 0.25 * smoothstep(0.82, 0.2, far) * step(far, 0.82);
                else if (i.kind < 2.5) a = saturate(1 - abs(p.x)) * pow(saturate(1 - abs(p.y)), 2);
                else if (i.kind < 3.5) { a = saturate(1 - far); a = a * a * (3 - 2 * a); }
                else a = saturate(1 - far) * saturate(0.10 / (abs(p.x * p.y) * 12 + 0.10));
                half3 c = Pick(i.color.rgb) * a * i.color.a;
                if (i.kind > 2.5 && i.kind < 3.5) return Out(c, a * i.color.a);
                return half4(Out(c * 2.2, 0).rgb, 0);
            }
            ENDCG
        }
    }
}
