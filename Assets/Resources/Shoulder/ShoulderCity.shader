// Houses and towers: boxes whose windows are worked out here. Colour: the wall, alpha: how many windows are lit at night.
// uv: along the wall in windows, up in floors (negative: a roof), which house it is.
Shader "Arena/Shoulder City"
{
    Properties { _Far ("1: it stands on the horizon, in a haze that is always the same", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "DisableBatching" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            float _Far;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 uv : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.uv = v.uv;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), wall = Paint(i.color.rgb);
                float seed = floor(i.uv.z + 0.5); float2 f = frac(i.uv.xy), cell = floor(i.uv.xy), px = max(fwidth(i.uv.xy), 0.0001), e = px * 0.7;
                float win = smoothstep(0.13 - e.x, 0.13 + e.x, f.x) * smoothstep(0.90 + e.x, 0.90 - e.x, f.x) * smoothstep(0.28 - e.y, 0.28 + e.y, f.y) * smoothstep(0.90 + e.y, 0.90 - e.y, f.y);
                win = lerp(win, 0.48, saturate(max(px.x, px.y) * 1.6 - 0.35));
                if (i.uv.y < 0.0) win = 0.0;
                wall *= 0.75 + 0.5 * Noise(i.uv.xy * 0.05 + i.uv.z).r;
                float low = saturate(i.world.y / 30.0 + 0.55), h = Hash(cell + seed * 7.0);
                float3 c, r = reflect(-v, n);
                if (RAIN)
                {
                    c = wall * (lerp(float3(0.022, 0.028, 0.046), float3(0.030, 0.034, 0.05), n.y) + tex2Dlod(_ShWall, float4((i.world.z + _ShNow.y) / 144.0, i.world.x < _ShNow.z ? 0.2 : 0.7, 0.0, 5.5)).rgb * 0.9 * (1.0 - low * 0.7));
                    float on = step(h, i.color.a), cool = Hash(cell.yx + 3.0 + seed);
                    c = lerp(c, (cool > 0.75 ? float3(0.35, 0.62, 0.72) : float3(1.0, 0.52, 0.17)) * (0.35 + 0.75 * cool) * on * 1.6 + 0.004, win);
                }
                else
                {
                    float3 sun = SunLight * saturate(dot(n, SunWay)) * 0.8;
                    c = wall * (sun + lerp(float3(0.30, 0.24, 0.2), float3(0.44, 0.55, 0.68), n.y * 0.5 + 0.5) * low + Horizon(n) * 0.25) / 3.14159;
                    float fres = 0.08 + 0.7 * pow(1.0 - saturate(dot(n, v)), 4.0);
                    c = lerp(c, 0.02 + Sky(float3(r.x, abs(r.y) + 0.02, r.z), 0.15) * (fres + 0.16) * (0.75 + 0.5 * h) + SunGlow(r) * fres * 3.0, win);
                }
                if (_Far > 0.5) return Out(lerp(c, Horizon(normalize(float3(-v.x, 0.0, -v.z))), 0.80 - 0.12 * saturate(i.world.y / 160.0)), 1.0);
                // The next stretch of it comes out of the haze
                c = Hazy(c, i.world); return Out(lerp(c, Horizon(normalize(float3(-v.x, 0.0, -v.z))), smoothstep(380.0, 560.0, i.world.z)), 1.0);
            }
            ENDCG
        }
    }
}
