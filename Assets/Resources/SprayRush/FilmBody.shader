// The two players and the two cans in Spray Rush's intro (FilmShapes.cs). Vertex colour: what it's made of; alpha: 1 for what shines by itself.
Shader "Spray/FilmBody"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Spray.cginc"

            float4 _Studio; // the cans, over the town: a lamp of their own. xyz: towards it, w: how much
            float4 _Fill;   // and light from the other side

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 gloss : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float gloss : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal; o.color = v.color; o.gloss = v.gloss.x;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world), base = GammaToLinearSpace(i.color.rgb);
                float studio = saturate(_Studio.w), rim = pow(1.0 - saturate(dot(n, eye)), 3.0);
                float3 light = MOONLIGHT * 1.6 * saturate(dot(n, _WorldSpaceLightPos0.xyz)) + lerp(_SprayLow.rgb, _SprayHigh.rgb, n.y * 0.5 + 0.5) * 1.2;
                light += PaintLight(i.world, n, 0.0, eye, 0.6 + i.gloss) * 1.3 * (1.0 - studio);
                float3 c = base * light + _SprayHigh.rgb * rim * 0.9 * (1.0 - studio);
                float3 half_ = normalize(_Studio.xyz + eye), other = normalize(_Fill.xyz + eye);
                c += studio * base * (0.12 + 1.5 * saturate(dot(n, _Studio.xyz)) + 0.5 * saturate(dot(n, _Fill.xyz)));
                c += studio * i.gloss * (1.6 * pow(saturate(dot(n, half_)), 60.0) + 0.5 * pow(saturate(dot(n, other)), 24.0) * float3(0.6, 0.4, 1.0) + 0.25 * rim * float3(0.6, 0.45, 1.0));
                float4 o = SprayOut(Hazy(c, lerp(i.world, _WorldSpaceCameraPos, studio)));
                return float4(lerp(o.rgb, Picked(i.color.rgb), i.color.a), 1.0);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata_base v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
