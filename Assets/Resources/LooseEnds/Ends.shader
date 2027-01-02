// Everything solid in the space station: its walls, what floats about in it, and what holds it down. No Unity lights: see Ends.cginc.
Shader "Arena/Ends"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (0 painted, 1 a picture that may shine, 2 every corner its own, 3 a strap, 4 a label), shines (1 a lamp, 2 a light in _Tint)", Vector) = (0.5, 0, 0, 0)
        _Still ("Its light: 0 the air's, 1 its own, 2 the sun's", Float) = 0
        _Tint ("Tint, how bright", Color) = (1, 1, 1, 1)
        _Cell ("The label on the sheet: size and place", Vector) = (1, 1, 0, 0)
        _Cut ("A strap: how far it has come", Float) = 1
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
            #include "Ends.cginc"

            sampler2D _Main, _Bumps;
            half4 _Look, _Tint;
            float4 _Cell;
            float _Still, _Cut;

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
                o.uv = float4(v.uv * _Cell.xy + _Cell.zw, v.uv1);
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
                if (_Look.w > 1.5) return Out(Lin(_Tint.rgb) * _Tint.a, 1);
                if (_Look.w > 0.5) // 0 a lamp, 0.5 the alarm, 1 always on
                {
                    half lamp = step(i.color.a, 0.25), alarm = step(0.25, i.color.a) * step(i.color.a, 0.75);
                    return Out(i.color.rgb * (lamp * 2.0 * _EndsAlarm.x + (1 - lamp - alarm) * 1.6 + alarm * 0.12) + AMBER * (alarm * _EndsAlarm.y * 3), 1);
                }
                float kind = _Look.z;
                bool still = _Still > 0.5 && _Still < 1.5;
                half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), n = plain, paint, shines = 0;
                half metal = _Look.y, smooth = _Look.x;
                if (kind > 2.5 && kind < 3.5)
                {
                    clip(_Cut - i.uv.x);
                    bool buckle = i.color.a < 0.7;
                    // Woven, with a pale line along either edge
                    half edge = step(0.36, abs(frac(i.uv.y * 4) - 0.5)) * step(i.uv.y, 0.25), weave = 0.86 + 0.14 * sin(i.uv.x * 420);
                    paint = buckle ? half3(0.60, 0.64, 0.68) : lerp(Lin(_Tint.rgb) * weave, 0.8, edge * 0.55);
                    metal = buckle ? 0.8 : 0; smooth = buckle ? 0.6 : 0.25;
                    shines = buckle ? 0 : Lin(_Tint.rgb) * _Tint.a * 0.10; // whose it is stays plain, even in the dark
                }
                else if (kind > 1.5 && kind < 2.5) // every corner says how shiny it is: finish() in Art/LooseEnds/base.py
                {
                    metal = step(0.5, i.color.a);
                    smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                    paint = i.color.rgb;
                }
                else
                {
                    half4 tex = tex2D(_Main, i.uv.xy);
                    if (kind < 0.5)
                    {
                        // The textures are painted round mid grey, so that vertex colours come out as they were picked. Up here it's cleaner than
                        // in the bank they come from.
                        paint = lerp(half3(1, 1, 1), Lin(tex.rgb) * 4.6, 0.45) * i.color.rgb;
                        smooth = saturate(smooth * (0.55 + 0.9 * tex.a));
                        n = Bumped(i.world, plain, i.uv.xy);
                    }
                    else
                    {
                        paint = Lin(tex.rgb);
                        shines = kind < 1.5 ? paint * tex.a * 1.5 : paint * 0.07;
                    }
                }
                paint = min(paint, 0.93);
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal), light;
                if (_Still > 1.5) // out in the open: the sun, and the Earth's blue from below
                {
                    light = half3(3.4, 3.2, 2.9) * saturate(dot(n, half3(-0.86, 0.38, -0.34))) + half3(0.20, 0.34, 0.55) * saturate(0.5 - n.x * 0.35 - n.y * 0.5);
                    return Out(Calm(diff * light + spec * light * 0.6) + shines, 1);
                }
                if (still)
                {
                    light = Now(tex2D(_EndsLight, i.uv.zw));
                    // The baked light has no direction: pretend it comes from the middle of the room, just for the bumps.
                    light *= clamp(1 + dot(n - plain, normalize(half3(view.x, view.y + 0.6, view.z))) * 1.2, 0.3, 1.8);
                }
                else light = AirLight(i.world, n);
                // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
                half3 bend = fwidth(plain);
                smooth *= saturate(1.1 - dot(bend, bend) * 1.6);
                half rough = 1 - smooth, facing = saturate(dot(n, view)), bright = max(light.r, max(light.g, light.b));
                half3 mirror = Around(reflect(-view, n), 0.8 + rough * 5.2) * saturate(bright * 1.4 + 0.05);
                mirror += light * 0.3 * metal * (0.6 + 0.4 * n.y);
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
                half3 c = diff * light + mirror * shine;
                if (_Still < 0.5)
                {
                    // The lamps in whatever is smooth, and an edge of light: loose things have to be found.
                    half s = saturate(dot(n, normalize(half3(view.x, view.y + 1, view.z))));
                    c += spec * light * pow(s, 6 + 260 * smooth * smooth * smooth) * (0.15 + 3 * smooth * smooth);
                    c += (diff * 0.35 + 0.03) * light * pow(1 - facing, 3);
                }
                return Out(Calm(c * 1.1) + shines, 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
