// The river at the bottom, jade green, with rings where somebody went in.
Shader "Arena/Wire River"
{
    Properties
    {
        _Ring0 ("Where, and how long ago (less than 0: not)", Vector) = (0, 0, -1, 0)
        _Ring1 ("The same for the other", Vector) = (0, 0, -1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Wire.cginc"

            float4 _Ring0, _Ring1;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            float Ripple(float2 p)
            {
                float t = _WireSun.w;
                return Noise(float3(p.x * 0.55 + t * 0.25, t * 0.22, p.y * 0.8 + t * 0.6)) * 0.6 + Noise(float3(p.x * 1.7 - t * 0.3, t * 0.4, p.y * 1.9 + t * 0.9)) * 0.28 + Noise(float3(p.x * 4.6, t * 0.7, p.y * 4.9 + t)) * 0.12;
            }

            float Rings(float2 p, float4 ring, out float foam)
            {
                foam = 0;
                if (ring.z < 0) return 0;
                float d = distance(p, ring.xy), wide = 1.2 + ring.z * 3.4, alive = exp(-ring.z * 0.7);
                foam = smoothstep(wide * 0.75, wide * 0.3, d) * exp(-ring.z * 0.9);
                return sin((d - ring.z * 3.4) * 4.2) * smoothstep(wide, wide * 0.8, d) * alive;
            }

            half4 frag(v2f i) : SV_Target
            {
                float2 p = i.world.xz;
                float a, b, e = 0.14, here = Ripple(p);
                float3 n = normalize(float3((here - Ripple(p + float2(e, 0))) * 1.6, 1, (here - Ripple(p + float2(0, e))) * 1.6));
                float r = Rings(p, _Ring0, a) + Rings(p, _Ring1, b);
                n = normalize(n + float3(ddx(r), 0, ddy(r)) * 0.5);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half away = pow(1 - saturate(dot(n, view)), 4);
                half3 deep = lerp(half3(0.012, 0.105, 0.085), half3(0.05, 0.26, 0.19), here);
                half3 c = deep * (SUNLIGHT * 0.45 + Around(half3(0, 1, 0))) + Morning(reflect(-view, n)) * (0.05 + 0.9 * away);
                c += SUNLIGHT * pow(saturate(dot(n, normalize(view + _WireSun.xyz))), 220) * 0.8;
                half foam = saturate(a + b) * (0.4 + 0.6 * Noise(float3(p * 5, _WireSun.w * 2))) + smoothstep(0.72, 0.86, here) * 0.25;
                c = lerp(c, half3(0.9, 1.0, 0.98), foam);
                return Out(Mist(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
