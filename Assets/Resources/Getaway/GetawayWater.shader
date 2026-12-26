// The canal and the harbour: black water that draws the lights out into long streaks.
Shader "Getaway/Water"
{
    Properties { _Tint ("", Vector) = (1, 1, 1, 0) }
    SubShader
    {
        Tags { "Queue" = "Geometry+11" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            sampler2D _GetMirror;
            float4 _GetMirrorOn;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, v = normalize(_WorldSpaceCameraPos - p);
                float far = length(_WorldSpaceCameraPos - p), t = _GetTime.x, calm = saturate(1.2 - far / 160.0);
                float2 tilt = float2(Noise(float3(p.xz * 0.55 + t * 0.35, t * 0.5)) - 0.5, Noise(float3(p.xz * 0.55 - t * 0.28 + 31.0, t * 0.5)) - 0.5) * 0.16;
                tilt += float2(Noise(float3(p.xz * 2.4 - t * 0.6, t)) - 0.5, Noise(float3(p.xz * 2.4 + t * 0.5 + 17.0, t)) - 0.5) * (0.11 * calm);
                float3 n = normalize(float3(tilt.x, 1.0, tilt.y)), r = reflect(-v, n);
                float fresnel = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 seen = Heaven(normalize(float3(r.x, abs(r.y) + 0.02, r.z)));
                if (_GetMirrorOn.x > 0.5)
                {
                    float3 right = normalize(float3(UNITY_MATRIX_V[0].x, 0.0, UNITY_MATRIX_V[0].z)), front = float3(-right.z, 0.0, right.x);
                    float2 at = i.screen.xy / i.screen.w + float2(dot(tilt, right.xz), dot(tilt, front.xz)) * float2(0.18, 0.75) * saturate(14.0 / far + 0.12);
                    float3 c = tex2D(_GetMirror, at).rgb * 0.5 + tex2D(_GetMirror, at + float2(0.0, 0.02)).rgb * 0.25 + tex2D(_GetMirror, at - float2(0.0, 0.02)).rgb * 0.25;
                    #ifdef UNITY_COLORSPACE_GAMMA
                    c = c * c;
                    #endif
                    seen = c / max(1.06 - c, 0.12);
                }
                Stuff s;
                s.color = float3(0.006, 0.013, 0.017); s.normal = n; s.smooth = 0.9; s.metal = 0.0; s.open = 0.25; s.glow = float3(0.0, 0.0, 0.0); s.thin = 0.0; s.coat = 0.0;
                float3 c2 = CityLight(s, p) + seen * lerp(fresnel, 1.0, 0.05);
                float4 air = Air(p);
                return GetOut(c2 * air.a + air.rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
