// Everything solid in the station and on the train, and everybody in them. No Unity lights: see Hushed.cginc.
Shader "Arena/Hushed"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (1 a picture, 2 somebody), shines (1 a lamp, 2 the carriage's lamp, 3 darkness)", Vector) = (0.5, 0, 0, 0)
        _Still ("Its light: 0 the air's, 1 the station's picture, 2 the carriage's", Float) = 0
        _Painted ("Somebody with pictures of their own: in their alpha, how much of the picked colour each spot takes", Float) = 0
    }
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
            #include "Hushed.cginc"

            sampler2D _Main, _Bumps;
            half4 _Look;
            float _Still, _Painted;
            float4 _Tints[6]; // somebody's own colours: none, coat, legs, hair, skin, extra. Of the first, x: which player this is, or 0; w: how brightly their screen shines

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 color : COLOR;
                float4 from : TEXCOORD3;
                half skin : TEXCOORD4;
                half scarf : TEXCOORD5; // 1 on a player's scarf where it should stand out
                half3 tint : TEXCOORD6; // somebody's picked colour for this part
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
                if (_Look.z > 1.5)
                {
                    // Which of their colours this is: with pictures, the first coordinates are its place on them.
                    int slot = clamp((int)(_Painted > 0.5 ? v.uv1.x : v.uv.x), 0, 5);
                    o.tint = slot > 0 ? Pick(_Tints[slot].rgb) : half3(1, 1, 1);
                    if (_Painted < 0.5) o.color.rgb *= o.tint;
                    o.skin = slot == 4 ? 1 : 0;
                    // On the platform only your own: nothing points at the rival but what they do. In the carriage, both.
                    o.scarf = slot == 5 && _Tints[0].x > 0.5 && (_HushMood.y > 0.5 || _HushBoth > 0.5 || abs(_Tints[0].x - _HushMine) < 0.5) ? 1 : 0;
                }
                o.from = _Still < 0.5 && _HushMood.y < 0.5 ? Globes(o.world) : float4(0, 1, 0, 1);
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
                Cut(i.world);
                float far = Far(i.world);
                if (_Look.w > 2.5) return Out(Night(i.color.rgb * 0.4, 0, far, Gloom(), 0), 1);
                if (_Look.w > 1.5) return Out(i.color.rgb * (0.02 + 2.6 * _HushMood.z), 1);
                if (_Look.w > 0.5) return Out(i.color.rgb * 2.3, 1);

                half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), n, paint;
                if (dot(plain, view) < -0.1) plain = -plain; // the inside of a sleeve, the back of a page
                half metal, smooth;
                bool somebody = _Look.z > 1.5, station = _Still > 0.5 && _Still < 1.5, carriage = _Still > 1.5;
                if (somebody) // every corner says how shiny it is: finish() in Art/Masquerade/base.py
                {
                    metal = step(0.5, i.color.a);
                    smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                    n = plain;
                    paint = i.color.rgb;
                    if (_Painted > 0.5) // the corners' colour is only shade then, and the picture says what is there
                    {
                        half4 tex = tex2D(_Main, i.uv.xy);
                        i.color.rgb *= lerp(half3(1, 1, 1), i.tint, tex.a);
                        paint = i.color.rgb * Lin(tex.rgb);
                        n = Bumped(i.world, plain, i.uv.xy);
                    }
                }
                else
                {
                    half4 tex = tex2D(_Main, i.uv.xy);
                    // The textures are painted round mid grey, so that vertex colours come out as they were picked.
                    paint = _Look.z > 0.5 ? Lin(tex.rgb) : Lin(tex.rgb) * 4.6 * i.color.rgb;
                    metal = _Look.y;
                    smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
                    n = Bumped(i.world, plain, i.uv.xy);
                }
                paint = min(paint, 0.95);
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
                float4 from = station ? Globes(i.world) : i.from;
                bool inside = carriage || _HushMood.y > 0.5;
                if (inside) from = float4(normalize(float3(-0.4 * (i.world.x - _HushAboard.x), 1.2, 0)), 1);
                half3 light;
                if (station) light = Station(Read(_HushLight, i.uv.zw), i.world, n, from.w);
                else if (carriage) light = Read(_HushTrainLight, i.uv.zw) * (_HushMood.z + 0.015) + Flash(i.world, n);
                else light = AirLight(i.world, n, from);
                // The baked light has no direction: pretend it comes from the lamps, just for the bumps.
                light *= clamp(1 + dot(n - plain, from.xyz) * 1.3, 0.2, 2);
                // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
                half3 bend = fwidth(plain);
                smooth *= saturate(1.1 - dot(bend, bend) * 1.6);
                half rough = 1 - smooth, facing = saturate(dot(n, view));
                half bright = max(light.r, max(light.g, light.b));
                half3 mirror = Around(i.world, reflect(-view, n), 0.6 + rough * 5.5, inside);
                mirror *= saturate(bright * 1.5 + 0.06); // nothing mirrors light where none gets to
                if (station) mirror *= 1 - _HushMatte;
                mirror += light * 0.3 * metal * (0.6 + 0.4 * n.y);
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
                half3 c = diff * light + mirror * shine;
                // The lamps themselves, small and bright in whatever is smooth.
                half s = saturate(dot(n, normalize(from.xyz + view)));
                c += spec * light * pow(s, 6 + 400 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(n, from.xyz) * 4);
                if (somebody)
                {
                    // Wool and hair catch the light along their edges, which sets everybody off from the wall; skin lets some of it through.
                    c += (paint * 0.7 + 0.03) * light * pow(1 - facing, 3) * (1 - metal) * (0.8 - 0.4 * smooth);
                    c += paint * half3(0.16, 0.05, 0.03) * light * i.skin;
                }
                half lit = Bright(light), how = Gloom();
                c = Night(Calm(c), lit, far, how, somebody ? 1 : 0);
                if (somebody)
                {
                    // A thin cold edge up and to the left sets everybody off from the dark.
                    half3 seen = mul((float3x3)UNITY_MATRIX_V, n);
                    half edge = smoothstep(0.45, 0.95, 1 - facing) * saturate((seen.y - seen.x) * 1.4) * clamp(1.3 - far / 16, 0.2, 1) * how * (1 - _HushCalm);
                    c = GammaToLinearSpace(saturate(LinearToGammaSpace(c) + half3(0.18, 0.35, 0.46) * edge));
                    // A scarf to know by keeps its whole colour, and glows a little.
                    half3 own = GammaToLinearSpace(LinearToGammaSpace(i.color.rgb) * (0.55 + 0.45 * saturate(lit)));
                    c = lerp(c, own * 1.2, i.scarf);
                    c += i.color.rgb * _Tints[0].w * step(0.6, i.color.g);
                }
                if (!station && !carriage)
                {
                    // The film's own light: on people, and on what they hold, which shows mostly by its shine.
                    float3 to = _HushKeyAt.xyz - i.world, k = normalize(to);
                    half fall = 1 / (1 + dot(to, to) * 0.35);
                    c += diff * _HushKey.rgb * saturate(dot(n, k) * 0.8 + 0.2) * fall;
                    if (!somebody) c += (spec * 0.6 + 0.02) * _HushKey.rgb * fall * (saturate(dot(n, k)) + 3 * pow(saturate(dot(n, normalize(k + view))), 24));
                }
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
