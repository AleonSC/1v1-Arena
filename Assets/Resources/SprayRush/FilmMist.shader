// Paint in the air in Spray Rush's intro (FilmShapes.cs). TEXCOORD0: across it and along it, then what it is (0 a soft puff, 1 a drop, 2 the cone out of a can, 3 a shadow), then how bright.
Shader "Spray/FilmMist"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Spray.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; float4 uv : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos = mul(UNITY_MATRIX_VP, float4(v.vertex.xyz, 1.0)); o.color = v.color; o.uv = v.uv; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.uv.xy * 2.0 - 1.0; float r = length(p), kind = i.uv.z, a;
                if (kind < 0.5) { a = saturate(1.0 - r); a = a * a * (0.65 + 0.7 * tex2D(_SprayNoise, i.uv.xy * 0.13 + i.color.a * 3.0).r); }
                else if (kind < 1.5) a = smoothstep(1.0, 0.7, r);
                else if (kind < 2.5)
                {
                    float along = i.uv.y, wide = lerp(0.05, 1.0, along), in_ = saturate(1.0 - abs(p.x) / wide);
                    float grain = tex2D(_SprayNoise, float2(p.x / wide * 0.10 + 0.5, along * 0.35 - _Time.y * 5.0)).g;
                    a = in_ * sqrt(in_) * lerp(1.0, 0.30, along) * (0.35 + 1.1 * grain) * smoothstep(1.0, 0.86, along);
                }
                else { a = saturate(1.0 - r); return float4(0.0, 0.0, 0.0, a * i.color.a); }
                a *= i.color.a;
                return float4(Picked(i.color.rgb) * a * i.uv.w, saturate(a * 0.8));
            }
            ENDCG
        }
    }
    Fallback Off
}
