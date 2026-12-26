// The sky over the city, on the inside of a ball round the camera: a few stars, a moon, and clouds lit from below.
Shader "Getaway/Sky"
{
    SubShader
    {
        Tags { "Queue" = "Geometry+40" "RenderType" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.world - _WorldSpaceCameraPos);
                float up = way.y, t = _GetTime.x;
                float3 c = Heaven(way);
                float3 cell = floor(way * 190.0);
                float star = step(0.9975, Hash(cell)) * saturate(up * 3.0 - 0.6);
                float disc = smoothstep(0.99930, 0.99945, dot(way, MOON));
                float2 at = way.xz / max(up + 0.10, 0.04);
                float cloud = smoothstep(0.42, 0.78, Fbm(float3(at * 0.9 + t * 0.006, t * 0.004)) + 0.06) * saturate(up * 6.0);
                c += (float3(0.75, 0.85, 1.0) * (star * Hash(cell + 3.0) * 0.8) + float3(1.5, 1.6, 1.7) * disc) * (1.0 - cloud * 0.9);
                float3 lit = float3(0.150, 0.085, 0.085) * (0.35 + 0.9 * exp(-max(up, 0.0) * 3.0)) + float3(0.05, 0.06, 0.085) * pow(saturate(dot(way, MOON)), 12.0) * 4.0;
                c = lerp(c, lit, cloud * 0.62);
                // The helicopter's lamp and the siren don't reach up here.
                return GetOut(c, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
