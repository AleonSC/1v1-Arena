// What makes the picture of Floor Model one of wood: dark joints between the pieces, edges scorched in hot sand, and polish.
// The picture's alpha says which piece is where: below 0.34 floor and walls, which are scorched less. See ShowFilm.cs.
Shader "Arena/Show Film"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Inlay.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Film; // how large a dot is in pixels, how much there is of the picture, how red its edge is

            float4 Seen(float2 uv) { return tex2Dlod(_MainTex, float4(clamp(uv, 0.0005, 0.9995), 0.0, 0.0)); }
            float3 Look(float3 c)
            {
                c = min(c, 4.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                return c;
            }
            float Other(float2 uv, float a) { return step(0.006, abs(Seen(uv).a - a)); }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy * _Film.x;
                float4 here = Seen(i.uv);
                float3 c = Look(here.rgb), round = 0.0;
                float cut = 0.0, near = 99.0;
                for (int k = 0; k < 8; k++)
                {
                    float2 way = float2(cos(k * 0.7854 + 0.3), sin(k * 0.7854 + 0.3));
                    float4 s = Seen(i.uv + way * px * 0.85);
                    cut += step(0.006, abs(s.a - here.a));
                    round += Look(s.rgb);
                    if (Other(i.uv + way * px * 2.4, here.a) > 0.5) near = min(near, 2.4);
                    if (Other(i.uv + way.yx * px * 5.0, here.a) > 0.5) near = min(near, 5.0);
                    if (Other(i.uv + way * px * 9.5, here.a) > 0.5) near = min(near, 9.5);
                }
                float joint = saturate(cut / 3.6);
                c = lerp(c, round / 8.0, joint * 0.7);
                c *= 1.0 - 0.36 * exp(-near / 9.0) * (here.a < 0.34 ? 0.4 : 1.0);
                c = lerp(c, float3(0.086, 0.047, 0.027), joint * 0.74);

                // Polish
                float2 u = float2(i.uv.x, 1.0 - i.uv.y);
                float one = (u.x - 0.30 - 0.35 * u.y) / 0.13, two = (u.x - 0.72 - 0.35 * u.y) / 0.05, sheen = exp(-one * one) * 0.050 + exp(-two * two) * 0.028;
                c += sheen * float3(1.0, 0.95, 0.85) * (0.35 + saturate(dot(c, 1.2)));
                float2 v = (u - 0.5) * float2(1.7, 1.5);
                c *= 1.0 - 0.28 * dot(v, v);
                c = lerp(c, c * float3(1.5, 0.75, 0.45) + float3(0.20, 0.10, 0.02), _Film.z * saturate(dot(v, v) * 0.8));
                return InlayOut(saturate(c) * _Film.y, 1.0);
            }
            ENDCG
        }
    }
}
