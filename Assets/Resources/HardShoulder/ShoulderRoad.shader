// The freeway: asphalt, its lines, and in the rain the whole city standing on its head in it. _Truck: 1 if something darkens the road there.
Shader "Arena/Shoulder Road"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Shoulder.cginc"
            #include "AutoLight.cginc"
            float4 _Shades[14]; // cars: where across and along, half as wide, half as long
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; SHADOW_COORDS(2) };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = float3(0.0, 1.0, 0.0);
                TRANSFER_SHADOW(o)
                return o;
            }
            float Dark(float2 p, float2 half_, float soft) { float2 q = max(abs(p) - half_, 0.0); return exp(-dot(q, q) / (soft * soft)); }
            float Line(float x, float at, float wide, float px) { return 1.0 - smoothstep(wide - px, wide + px, abs(x - at)); }
            float4 frag(v2f i) : SV_Target
            {
                float3 w = i.world, d = _WorldSpaceCameraPos - w; float far = length(d); float3 v = d / far;
                float2 r = float2(w.x - _ShNow.z, w.z + _ShNow.y); // on the road itself
                float shade = SHADOW_ATTENUATION(i), rush = _ShNow.w;
                // Close by it rushes too fast to be anything but streaks
                float blur = saturate(rush * 1.2 - 0.1) * saturate(1.6 - far * 0.045);
                float streak = Noise(float2(r.x * 0.31, r.y / 96.0)).r, grain = lerp(Noise(r * 0.625).b, Noise(float2(r.x * 1.9, r.y / 18.0)).b, blur), big = Noise(r * float2(0.055, 0.03125)).g;
                float lane = abs(frac(r.x / Lane) - 0.5), wear = smoothstep(0.10, 0.02, abs(lane - 0.27)); // where wheels run
                float3 paint = 0.052 * lerp(0.6, 1.5, streak) * lerp(0.65, 1.4, grain) * lerp(1.0, 0.72, wear);
                float seam = Line(frac(r.y / 24.0) * 24.0, 12.0, 0.03, 0.03 + far * 0.004) * 0.6; paint *= 1.0 - seam;
                // lines: dashes between the lanes, one all along on either side
                float px = max(fwidth(r.x) * 0.7, 0.004), dash = lerp(smoothstep(0.0, 0.02, 0.15 - abs(frac(r.y / 12.0) - 0.5)), 0.3, blur * 0.45);
                float white = (Line(abs(r.x), Lane, 0.065, px) + Line(r.x, 0.0, 0.065, px)) * dash + Line(r.x, 7.75, 0.08, px), yellow = Line(r.x, -7.75, 0.08, px), worn = smoothstep(0.22, 0.42, grain * 0.5 + big * 0.5);
                paint = lerp(paint, float3(0.62, 0.60, 0.55), saturate(white) * worn); paint = lerp(paint, float3(0.62, 0.34, 0.03), saturate(yellow) * worn);
                float rough = lerp(0.62, 0.88, streak), open = 1.0;
                float3 n = i.normal;
                if (RAIN)
                {
                    float pool = smoothstep(0.30, 0.72, big + (grain - 0.5) * 0.12 + wear * 0.12);
                    rough = lerp(0.24, 0.10, pool); paint *= lerp(0.55, 0.35, pool);
                    float2 rip = lerp(Noise(r * 0.875 + _ShNow.x * float2(0.0, 0.7)).ga, Noise(r * float2(0.875, 0.0625) + _ShNow.x * float2(0.0, 0.7)).ga, blur) - 0.5;
                    n = normalize(float3(rip.x * lerp(0.06, 0.025, pool), 1.0, rip.y * lerp(0.06, 0.025, pool)));
                }
                open *= 1.0 - 0.86 * Dark(w.xz - float2(0.0, -4.8), float2(1.15, 8.3), 0.42);
                for (int k = 0; k < 14; k++) open *= 1.0 - 0.82 * Dark(w.xz - _Shades[k].xy, _Shades[k].zw, 0.32) * step(0.01, _Shades[k].z);
                float3 c = Lit(paint, n, v, w, shade, rough, 0.0, 0.0, open);
                if (RAIN)
                {
                    // What is wet draws every light out towards whoever looks
                    float shine = 0.05 + 0.95 * pow(1.0 - saturate(dot(n, v)), 5.0); float3 smear = 0.0;
                    for (int s = 0; s < 6; s++) smear += Around(w, reflect(-v, normalize(n + float3(0.0, 0.0, (s - 2.5) * 0.045))), 0.35);
                    c += smear / 6.0 * shine * open * 1.5;
                }
                // the truck's own lamps
                float2 q = float2(w.x, w.z - 3.6); float reach = max(q.y, 0.1);
                float beam = exp(-pow(q.x / (0.9 + reach * 0.24), 2.0)) * smoothstep(0.0, 6.0, q.y) * exp(-reach / 26.0) * _ShLook.y;
                c += (RAIN ? float3(1.0, 0.9, 0.72) * 0.9 : float3(1.0, 0.85, 0.6) * 0.25) * beam * (paint + (RAIN ? 0.035 : 0.0));
                return Out(Hazy(c, w), 1.0);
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
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
