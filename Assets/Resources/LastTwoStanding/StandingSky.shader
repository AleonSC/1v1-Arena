// Low cloud over the ruins, with a late sun behind it.
Shader "Arena/Standing Sky"
{
    Properties { _Grime ("Clouds", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Standing.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
                o.way = w - _WorldSpaceCameraPos;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                return o;
            }
            /// Smoke that stands over what burns behind the houses. at: where along the horizon, high: how far it has got, wide: of its foot.
            float Plume(float3 n, float2 at, float high, float wide, float off)
            {
                float along = dot(n.xz, float2(at.y, -at.x)), ahead = dot(n.xz, at), up = n.y / max(ahead, 0.05);
                if (ahead < 0.2 || up < 0.0) return 0.0;
                float x = along / ahead - up * up * 0.55 - (tex2Dlod(_Grime, float4(up * 0.5 - _StandingNow.x * 0.006, off, 0.0, 2.0)).r - 0.5) * 0.3 * up;
                float w = wide * (0.35 + up * 2.6), puff = tex2Dlod(_Grime, float4(x * 0.9 + off, up * 0.75 - _StandingNow.x * 0.008, 0.0, 1.0)).r;
                return smoothstep(0.1, 0.75, saturate(1.0 - abs(x) / w) * (0.45 + 1.1 * puff)) * smoothstep(high, high * 0.25, up) * smoothstep(0.0, 0.06, up);
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.way), c = SkyLight(n);
                float smoke = max(Plume(n, normalize(float2(0.35, 1.0)), 0.8, 0.11, 0.1), max(Plume(n, normalize(float2(-0.4, -1.0)), 0.9, 0.13, 0.55), Plume(n, normalize(float2(1.0, -0.25)), 0.6, 0.09, 0.8)));
                c = lerp(c, float3(0.03, 0.03, 0.032) + Haze(n) * 0.22, smoke * 0.85);
                return Film(c, 1.0);
            }
            ENDCG
        }
    }
}
