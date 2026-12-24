// The fighters. A vertex doesn't carry a colour but says which of four paints it takes (see Art/Sunder/base.py), so that one
// model can be in any form, or half way between two.
Shader "Arena/Sunder Body"
{
    Properties
    {
        _Paint0 ("Plate", Color) = (1, 1, 1, 1)
        _Paint1 ("Trim", Color) = (1, 1, 1, 1)
        _Paint2 ("Under", Color) = (0, 0, 0, 1)
        _Paint3 ("Accent", Color) = (1, 1, 1, 1)
        _Shine ("What shines, and how strong", Color) = (1, 1, 1, 1)
        _Veins ("How many, how wide, how fine, 0 cracks 1 flowing", Vector) = (0, 0.05, 7, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
        _Edge ("Light from behind", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off // the fins are thin

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            half4 _Paint0, _Paint1, _Paint2, _Paint3, _Shine, _Flash, _Edge;
            float4 _Veins;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 local : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 color : COLOR;
                half lit : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.local = v.vertex.xyz * length(float3(unity_ObjectToWorld[0][0], unity_ObjectToWorld[1][0], unity_ObjectToWorld[2][0])); // in metres, however the file was scaled
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.lit = Sunlit(o.world);
                return o;
            }

            float3 Spot(float3 c)
            {
                c = frac(c * float3(0.1031, 0.1130, 0.0973));
                c += dot(c, c.yxz + 33.33);
                return frac((c.xxy + c.yxx) * c.zyx);
            }

            // How far it is to where two cells meet: the line of a crack.
            float Crack(float3 p)
            {
                float3 cell = floor(p), f = p - cell, near = 0;
                float best = 8;
                int x, y, z;
                for (z = -1; z <= 1; z++) for (y = -1; y <= 1; y++) for (x = -1; x <= 1; x++)
                {
                    float3 g = float3(x, y, z), r = g + Spot(cell + g) - f;
                    float d = dot(r, r);
                    if (d < best) { best = d; near = r; }
                }
                float edge = 8;
                for (z = -1; z <= 1; z++) for (y = -1; y <= 1; y++) for (x = -1; x <= 1; x++)
                {
                    float3 g = float3(x, y, z), r = g + Spot(cell + g) - f, apart = r - near;
                    float d = dot(apart, apart);
                    if (d > 1e-4) edge = min(edge, dot((near + r) * 0.5, apart / sqrt(d)));
                }
                return edge;
            }

            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                half slot = i.color.r * 4;
                half3 paint = Lin(slot < 1 ? _Paint0.rgb : slot < 2 ? _Paint1.rgb : slot < 3 ? _Paint2.rgb : _Paint3.rgb);
                half shade = i.color.g * 2, polish = i.color.a, glow = i.color.b;
                half3 n = normalize(i.normal) * (facing > 0 ? 1 : -1), view = normalize(_WorldSpaceCameraPos - i.world);

                half vein = 0, soot = 1;
                half many = saturate(glow / 0.5) * (glow < 0.65 ? 1 : 0) * _Veins.x;
                if (many > 0.01)
                {
                    float3 p = i.local * _Veins.z;
                    if (_Veins.w > 0.5) p += 0.28 * sin(p.yzx * 1.9 + _SunderSun.w * float3(0.7, 0.9, 0.6)); // it drifts
                    float edge = Crack(p), wide = _Veins.y * (0.45 + 0.55 * many), soft = max(fwidth(edge), 0.004);
                    vein = 1 - smoothstep(wide - soft, wide + soft, edge);
                    soot = lerp(1, saturate(edge / (wide * 3.5)), 0.55 * many);
                    half beat = _Veins.w > 0.5 ? 0.45 + 0.55 * pow(0.5 + 0.5 * sin(dot(i.local, float3(3, 9, 4)) - _SunderSun.w * 3.1), 2)
                                               : 0.72 + 0.28 * sin(dot(i.local, float3(5, 4, 6)) + _SunderSun.w * 2.3);
                    vein *= beat * many;
                }

                half3 base = paint * shade * soot;
                half sun = dot(n, _SunderSun.xyz), step_ = smoothstep(-0.06, 0.16, sun) * 0.62 + saturate(sun) * 0.5; // a firm edge between light and shade
                half3 light = SUNLIGHT * step_ * i.lit + Around(n) + Lamps(i.world, n);
                light /= 1 + 0.4 * max(0, max(light.r, max(light.g, light.b)) - 0.7); // pale plates mustn't drown in their own fire
                half3 half_ = normalize(view + _SunderSun.xyz);
                half shiny = exp2(2 + polish * 8);
                half spec = pow(saturate(dot(n, half_)), shiny) * polish * polish * (2 + polish * 5);
                half away = 1 - saturate(dot(n, view)), rim = pow(away, 3.2);
                half3 c = base * light;
                c += spec * SUNLIGHT * i.lit * lerp(half3(0.35, 0.35, 0.35), base, 0.5);
                c += Dusk(reflect(-view, n)) * polish * polish * (0.07 + 0.6 * rim) * lerp(half3(1, 1, 1), base * 2, 0.4) * shade;
                c += Lin(_Edge.rgb) * _Edge.a * rim * (0.35 + 0.65 * saturate(n.y * 0.6 + 0.5)) * min(shade, 1);
                half3 hot = Lin(_Shine.rgb);
                c += hot * _Shine.a * vein;
                half solid = saturate((glow - 0.62) / 0.36);
                c = lerp(c, hot * (0.9 + _Shine.a * 0.75) + 0.12 * _Shine.a, solid);
                c = lerp(Haze(c, i.world), Lin(_Flash.rgb) * 1.5, _Flash.a * (0.55 + 0.45 * away));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
