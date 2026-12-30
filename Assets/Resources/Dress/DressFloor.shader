// The stage: glass over what is mirrored in it, with lines of light that answer whoever stands there and every blow.
Shader "Arena/Dress Floor"
{
    Properties { _MainTex ("Lines", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Blend One SrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Dress.cginc"
            sampler2D _MainTex;
            float4 _Rings[6], _RingGlow[6]; // where, how long ago, how strong
            float4 _Who[2], _WhoGlow[2];
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            v2f vert(appdata_base v) { v2f o; o.world = v.vertex.xyz; o.uv = v.texcoord.xy; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); return o; }

            float4 frag(v2f i) : SV_Target
            {
                float2 at = i.world.xz;
                float t = _DressNow.x, up = normalize(_WorldSpaceCameraPos - i.world).y, mirror = (0.10 + 0.75 * pow(1.0 - up, 4.0)) * (0.85 + 0.15 * Any(floor(at) + 3.0));
                float lines = tex2D(_MainTex, i.uv).r;
                lines = Paint(lines.xxx).r * 0.6 + lines * 0.4;
                float3 hue = Hue(at.x / 13.0 + 0.5), near = 0.0, c = float3(0.004, 0.006, 0.012);
                float pulse = 0.5 + 0.5 * sin(length(at) * 2.2 - t * 2.0);
                for (int k = 0; k < 2; k++) { float d = length(at - _Who[k].xz); near += _WhoGlow[k].rgb * exp(-d * d * 1.4); }
                c += hue * lines * (0.10 + 0.20 * pulse * pulse) + near * lines * 0.55;
                float2 g = abs(frac(at * 4.0) - 0.5);
                float cell = step(0.40, max(g.x, g.y));
                for (int j = 0; j < 6; j++)
                {
                    float age = _Rings[j].z;
                    if (age >= 1.4) continue;
                    float off = (length(at - _Rings[j].xy) - age * 6.0) * 4.2, left = 1.0 - age / 1.4;
                    c += _RingGlow[j].rgb * (exp(-off * off) * left * left * _Rings[j].w * smoothstep(0.0, 0.08, age) * (0.14 + lines * 1.8 + cell * 0.38));
                }
                return float4(c, mirror);
            }
            ENDCG
        }
    }
}
