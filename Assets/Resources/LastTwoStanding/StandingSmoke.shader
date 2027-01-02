// Smoke and dust, and what bullets leave behind. StandingPuffs.cs turns the cards to the camera.
// Colour is a quarter of the light (fires go above 1), alpha how thick. uv: over the card, then how far away, and what it is:
// 0 smoke, 1 a glow, 2 a bullet hole, 3 a burn, 4 plain, 5 the shade under things, 6 fire (red: how hot).
// 7 is the star in front of a barrel: see StandingGlow.
Shader "Arena/Standing Smoke"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+5" }
        Cull Off ZWrite Off Offset -1, -1 Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Standing.cginc"
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 way : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos = mul(UNITY_MATRIX_VP, float4(v.vertex.xyz, 1.0)); o.color = v.color; o.uv = v.uv; o.way = v.vertex.xyz - _WorldSpaceCameraPos; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.uv.w + 0.5), far = i.uv.z, r = length(i.uv.xy - 0.5) * 2.0, fog = 1.0 - exp(-far * far * 0.00042);
                float3 c = i.color.rgb * 4.0, way = normalize(i.way);
                float a = saturate(1.0 - r);
                if (kind == 2.0) { float hole = 1.0 - smoothstep(0.24, 0.36, r); return Hazy(lerp(float3(0.19, 0.15, 0.12), float3(0.004, 0.003, 0.002), hole), far, way, i.color.a * lerp(0.75 * a, 1.0, hole)); }
                if (kind == 3.0) return Hazy(float3(0.004, 0.003, 0.002), far, way, i.color.a * smoothstep(0.0, 0.6, a) * 0.92);
                if (kind == 4.0) return Hazy(c, far, way, i.color.a);
                if (kind == 5.0) { float2 e = saturate(min(i.uv.xy, 1.0 - i.uv.xy) * 4.0); e = smoothstep(0.0, 1.0, e); return Film(0.0, e.x * e.y * i.color.a); }
                float puff = tex2D(_Grime, i.uv.xy * 0.33 + i.color.a * 0.05).r; // no two bits of it are alike
                float near = smoothstep(0.25, 1.1, far);
                if (kind == 6.0)
                {
                    // ragged, white hot in the middle, and sooty where it has cooled down
                    float fine = tex2D(_Grime, i.uv.xy * 0.8 + i.color.a * 0.35).g, body = a * (0.35 + 1.25 * puff) + (fine - 0.5) * 0.3, heat = saturate(body * 1.5) * c.r;
                    float3 f = lerp(float3(0.035, 0.028, 0.024), float3(0.42, 0.045, 0.004), smoothstep(0.12, 0.42, heat));
                    f = lerp(f, float3(0.62, 0.17, 0.016), smoothstep(0.36, 0.72, heat));
                    f = lerp(f, float3(1.05, 0.48, 0.1), smoothstep(0.75, 1.15, heat));
                    return Film(lerp(f, Haze(way), fog * 0.6), smoothstep(0.1, 0.42, body) * saturate(i.color.a * 1.6) * near);
                }
                a = smoothstep(0.0, 0.75, a * (0.55 + 0.9 * puff));
                // round, and lit by the sun from its side
                float2 q = i.uv.xy * 2.0 - 1.0;
                float3 x = normalize(ddx(i.way)), y = normalize(ddy(i.way)) ;
                float2 gx = ddx(i.uv.xy), gy = ddy(i.uv.xy);
                float3 out1 = x * dot(q, normalize(gx + 1e-7)) + y * dot(q, normalize(gy + 1e-7));
                float sun = saturate(0.5 + 0.5 * dot(out1, _WorldSpaceLightPos0.xyz) + 0.35 * pow(saturate(dot(way, Low)), 4.0));
                c *= lerp(float3(0.62, 0.72, 0.84), float3(1.75, 1.25, 0.86), sun * sun);
                return Film(lerp(c * (0.55 + 0.75 * puff), Haze(way), fog), a * i.color.a * near);
            }
            ENDCG
        }
    }
}
