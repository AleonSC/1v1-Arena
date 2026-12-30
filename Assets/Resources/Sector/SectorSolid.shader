// Everything solid in Double Time. Vertex colour, and its alpha is how much of it is a light. Which kind of surface (uv.z): 0 plain,
// 1 a wall with windows, 2 a shop, 3 letters of the signs, 4 stripes, 5 a grille.
// The road is wet: whatever stands on it is drawn once more upside down (_Flip), and the road over that.
Shader "Arena/Sector Solid"
{
    Properties
    {
        _Signs ("Letters", 2D) = "black" {}
        _Flip ("Upside down", Float) = 0
        _Floor ("Height of the road", Float) = 0
        _Tint ("Tint", Vector) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            sampler2D _Signs;
            float _Flip, _Floor;
            float4 _Tint; // what its lights are mixed with, and how much
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float over : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                float ground = v.more.x + _Floor;
                o.over = w.y - ground;
                o.world = w;
                if (_Flip > 0.5) w.y = 2.0 * ground - w.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Flip > 0.5) clip(i.over);
                float3 n = normalize(i.normal), c = i.color.rgb, look = normalize(_WorldSpaceCameraPos - i.world);
                float glow = i.color.a, kind = floor(i.uv.z + 0.5), seed = floor(i.uv.w * 64.0 + 0.5) / 64.0, beat = _SectorNow.z;
                float3 light = 0;
                if (kind == 1.0)
                {
                    float2 g = i.uv.xy / float2(1.4, 1.5), cell = floor(g), p = frac(g);
                    float h = Hash2(cell + seed * 17.0), far = saturate(length(_WorldSpaceCameraPos - i.world) / 60.0);
                    float2 w = max(fwidth(g), 0.001), edge = smoothstep(float2(0.14, 0.24) - w, float2(0.14, 0.24) + w, p) * (1.0 - smoothstep(float2(0.86, 0.74) - w, float2(0.86, 0.74) + w, p));
                    float open = edge.x * edge.y * step(3.3, i.uv.y);
                    c *= 0.82 + 0.18 * step(0.05, p.y);
                    c = lerp(c, float3(0.05, 0.04, 0.12), open);
                    float on = step(0.5, h);
                    float3 inside = lerp(float3(0.33, 0.25, 0.70), Neon(h * 9.7 + seed), step(0.86, h));
                    inside *= 0.55 + 0.45 * smoothstep(0.24, 0.74, p.y) - 0.22 * step(0.48, p.x) * step(p.x, 0.52);
                    light += inside * open * on * lerp(0.95, 0.75, far);
                }
                else if (kind == 2.0)
                {
                    float2 p = i.uv.xy; // metres, from the bottom corner
                    float bar = step(0.09, frac(p.x / 1.05)) * step(0.05, frac(p.y / 1.12));
                    float shelf = step(0.45, Hash2(floor(p * float2(5.0, 3.4)) + seed)) * 0.4 + 0.45;
                    light += c * bar * shelf * (0.62 + 0.4 * saturate(p.y / 2.2)) * (0.85 + 0.25 * beat);
                    light += White * bar * smoothstep(0.35, 0.0, abs(p.y - 2.0)) * 0.35;
                    c *= 0.12; glow = 0.0;
                }
                else if (kind == 3.0)
                {
                    float2 q = tex2D(_Signs, i.uv.xy).rg;
                    float bad = seed > 0.8 ? step(0.55, Hash1(floor(_SectorNow.x * 9.0) + seed * 50.0)) * 0.85 : 0.0;
                    light += (White * q.r * 0.82 + c * q.g * (0.45 + 0.35 * beat)) * (1.0 - bad);
                    c = Ink; glow = 0.0;
                }
                else if (kind == 4.0)
                {
                    float on = step(0.5, frac(i.uv.x));
                    c = lerp(c, White, on); glow *= lerp(1.0, 0.45, on);
                }
                else if (kind == 5.0) c *= 0.55 + 0.45 * step(0.4, frac(i.uv.y * 7.0));

                float3 lit = c * (0.36 + 0.55 * saturate(dot(n, normalize(float3(-0.25, 0.8, -0.55)))));
                lit += c * (Cyan * 0.34 * saturate(-n.x) + Pink * 0.34 * saturate(n.x) + Violet * 0.2 * saturate(-n.y));
                float rim = pow(1.0 - saturate(abs(dot(n, look))), 3.0);
                lit += float3(0.36, 0.22, 0.62) * rim * 0.4 * saturate(c.g + c.b);
                float3 own = lerp(c, _Tint.rgb, _Tint.a * step(0.02, glow));
                c = lerp(lit, own * (1.12 + 0.3 * beat), glow) + light;
                return Shown(Haze(c, i.world), 1.0);
            }
            ENDCG
        }
    }
}
