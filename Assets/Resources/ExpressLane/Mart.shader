// Everything solid in the shop: the building, the carts and all that's for sale. No Unity lights: see Mart.cginc.
Shader "Arena/Mart"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (1 a picture, 2 goods), shines (1 a lamp, 2 out in the street)", Vector) = (0.5, 0, 0, 0)
        _Still ("Its light: 0 the air's, 1 its own", Float) = 0
        _Tint ("Tint, extra glow", Color) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Mart.cginc"

            sampler2D _Main, _Bumps;
            half4 _Look, _Tint;
            float _Still;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.uv, v.uv1);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            // The bumps' own axes, worked out from how the texture runs across the screen.
            half3 Bumped(float3 p, half3 n, float2 uv)
            {
                half3 b = UnpackNormal(tex2D(_Bumps, uv));
                float3 dx = ddx(p), dy = ddy(p);
                float2 ux = ddx(uv), uy = ddy(uv);
                float3 a = cross(dy, n), c = cross(n, dx);
                float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
                float k = max(dot(t, t), dot(s, s));
                if (k < 1e-12) return n;
                k = rsqrt(k) * (dot(dx, a) < 0 ? -1 : 1); // some machines count the screen's rows from the bottom
                return normalize(t * k * b.x + s * k * b.y + n * b.z);
            }

            half4 frag (v2f i) : SV_Target
            {
                if (_Look.w > 1.5) return Out(i.color.rgb * 1.25, 1);
                if (_Look.w > 0.5) return Out(i.color.rgb * 2.2, 1);

                half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), n = plain, paint;
                half4 tex = tex2D(_Main, i.uv.xy);
                half metal = _Look.y, smooth;
                bool goods = _Look.z > 1.5, still = _Still > 0.5;
                if (goods) // every corner says how shiny it is: finish() in Art/Masquerade/base.py
                {
                    metal = step(0.5, i.color.a);
                    smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                    paint = Lin(tex.rgb) * i.color.rgb * Lin(_Tint.rgb);
                }
                else
                {
                    // The textures are painted round mid grey, so that vertex colours come out as they were picked.
                    paint = _Look.z > 0.5 ? Lin(tex.rgb) : Lin(tex.rgb) * 4.6 * i.color.rgb;
                    smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
                    n = Bumped(i.world, plain, i.uv.xy);
                }
                paint = min(paint, 0.93);
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
                half3 light = still ? Read(_MartLight, i.uv.zw) : AirLight(i.world, n);
                // The baked light has no direction: pretend it comes from the ceiling, just for the bumps.
                if (still) light *= clamp(1 + (n.y - plain.y) * 1.2, 0.3, 1.8);
                bool floor = still && plain.y > 0.9 && i.world.y < 0.03;
                half shade = floor ? Shade(i.world) : 1;
                light *= shade;
                // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
                half3 bend = fwidth(plain);
                smooth *= saturate(1.1 - dot(bend, bend) * 1.6);
                half rough = 1 - smooth, facing = saturate(dot(n, view)), bright = max(light.r, max(light.g, light.b));
                half3 mirror = Around(i.world, reflect(-view, n), 0.6 + rough * 5.5);
                mirror *= saturate(bright * 1.4 + 0.05) * (floor ? 0.4 + 0.6 * shade : 1); // nothing mirrors light where none gets to
                mirror += light * 0.3 * metal * (0.6 + 0.4 * n.y);
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
                half3 c = diff * light + mirror * shine;
                // The lamps on the ceiling, small and bright in whatever is smooth.
                half s = saturate(dot(n, normalize(half3(view.x, view.y + 1, view.z))));
                if (goods) c += spec * light * pow(s, 6 + 260 * smooth * smooth * smooth) * (0.15 + 3 * smooth * smooth);
                return Out(Calm(c * 1.12) + paint * _Tint.a, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
