// The street. Its light is already in its colours (Art/Tin/street.py); what's added here is what's too small for that: asphalt, the shine on a car.
Shader "Arena/TinStreet"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; o.normal = v.normal;
                o.paint = float4(Real(v.color.rgb) * 2, floor(v.color.a * 255 / 20 + 0.5));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float kind = floor(i.paint.w + 0.5), far = length(i.world - _WorldSpaceCameraPos); float3 c = i.paint.rgb, n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float2 p = i.world.xz;
                if (kind == 2)
                {
                    // Small stones catch the low sun, and old patches don't
                    float near = saturate(1.5 - far * 0.12), stones = Noise(p * 95) * 0.6 + Noise(p * 41) * 0.4;
                    c *= 0.86 + 0.30 * Noise(p * 0.8 + 3) + (stones - 0.5) * 0.62 * near + 0.7 * step(0.86, stones) * near;
                    c += c * pow(saturate(1 - view.y), 5) * saturate(dot(-view.xz, _TinSun.xz)) * 0.9;
                }
                else if (kind == 3) c *= 0.66 + 0.45 * Noise(p * 1.3) + 0.35 * Noise(p * 14);
                else if (kind == 1 || kind == 5) { float3 r = reflect(-view, n); c = c * (kind == 1 ? 0.7 : 0.95) + Heaven(abs(r)) * (kind == 1 ? 0.42 : 0.05 + 0.4 * pow(1 - saturate(dot(n, view)), 4)); }
                else if (kind == 0) c *= 0.93 + 0.14 * Noise(float2(p.x + p.y, i.world.y) * 9);
                return half4(Film(Air(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
