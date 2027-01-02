// Everything solid in the house, and what moves in it. No Unity lights: see LavaLight.cginc.
//   colour.rgb = paint. colour.a, on what moves: 1 takes _Tint, 0.5 takes _Trim, 0 neither.
// Whatever stands in the lava is charred at its foot, and glows where it touches.
Shader "Arena/Lava House"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, texture (0 painted round grey, 1 a picture), kind (0 solid, 1 shines, 2 lamp shade, 4 the night outside)", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the house", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Trim ("Second tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Cell ("Texture size and place", Vector) = (1, 1, 0, 0)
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
            #include "../Den/Den.cginc"

            sampler2D _Main, _Bumps;
            half4 _Look, _Tint, _Trim, _Glow;
            float4 _Cell;
            float _Still;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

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
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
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

            // Outside it's night: a moon, stars, hills, and people who still have their light on.
            half3 Night(float3 way)
            {
                half3 c = lerp(half3(0.030, 0.050, 0.13), half3(0.006, 0.010, 0.045), saturate(way.y * 1.6));
                float3 moon = normalize(float3(-0.55, 0.42, 0.72));
                if (way.z < 0) moon.z = -moon.z; // everybody gets one
                if (way.x > 0.5) moon.x = -moon.x;
                half near = dot(way, moon);
                c += half3(0.9, 0.95, 1.0) * smoothstep(0.9975, 0.9981, near) * 1.4 + half3(0.10, 0.14, 0.24) * pow(saturate(near), 40);
                float2 at = float2(atan2(way.x, way.z) * 28, way.y * 30);
                float2 cell = floor(at), in_ = frac(at) - 0.5;
                float dice = frac(sin(dot(cell, float2(12.99, 78.23))) * 43758.5);
                c += step(0.80, dice) * smoothstep(0.10, 0.02, length(in_ + float2(dice * 7 - 6.3, frac(dice * 31) - 0.5) * 0.6)) * (0.35 + dice * 0.5) * step(0.05, way.y);
                float hill = 0.035 + 0.03 * sin(at.x * 0.21) + 0.015 * sin(at.x * 0.57 + 1);
                if (way.y < hill)
                {
                    c = half3(0.006, 0.010, 0.016);
                    float2 home = float2(at.x * 1.6, (hill - way.y) * 34);
                    float lit = frac(sin(dot(floor(home), float2(39.3, 11.1))) * 24634.6);
                    float2 pane = abs(frac(home) - 0.5);
                    c += step(0.90, lit) * step(pane.x, 0.13) * step(pane.y, 0.16) * half3(1.0, 0.62, 0.22) * 0.9;
                }
                return c;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 p = i.world;
                half4 tex = tex2D(_Main, i.uv.xy);
                half a = i.color.a;
                half3 tint = a > 0.25 ? lerp(Lin(_Trim.rgb), Lin(_Tint.rgb), saturate(a * 2 - 1)) : 1, view = normalize(_WorldSpaceCameraPos - p), plain = normalize(i.normal);
                half3 baked = tex2D(_LavaLight, i.uv.zw).rgb, heat = tex2D(_LavaHeat, i.uv.zw).rgb;
                if (_Look.w > 0.5)
                {
                    if (_Look.w < 1.5) return Out(Haze(i.color.rgb * (_Still < 0.5 ? tint : 1) * _Glow.a + i.color.rgb * 0.05 + Lin(_Glow.rgb), p), 1);
                    if (_Look.w < 2.5) return Out(Haze(lerp(1, Lin(tex.rgb) * 4.6, 0.3) * i.color.rgb * half3(1.35, 0.86, 0.62) * _Glow.a, p), 1); // the bulb shows through
                    return Out(Night(-view), 1);
                }
                half3 paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
                if (_Still < 0.5) paint *= tint;
                paint = min(paint, 0.92);
                half metal = _Look.y, smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
                half3 n = Bumped(p, plain, i.uv.xy), burn = 0;

                // The foot of whatever stands in it.
                float high = p.y - LavaAt(p);
                if (high < 0.6)
                {
                    half rough = tex2D(_LavaFlow, float2(p.x + p.z, p.y * 1.3 + p.x * 0.4) * 0.55).b;
                    half old = saturate(Melted(p, 0.5) * 0.8) * (1 - 0.65 * saturate(plain.y));
                    half h = high + (rough - 0.5) * 0.34, coal = smoothstep(0.24, 0.02, h) * old, flick = 0.75 + 0.25 * sin(_Time.y * 3.1 + rough * 30);
                    paint *= 1 - 0.93 * coal;
                    smooth *= 1 - 0.7 * coal;
                    metal *= 1 - coal;
                    burn = HOT * old * (exp(-max(high, 0) * 24) * 2.6 + smoothstep(0.10, 0, abs(h - 0.13)) * smoothstep(0.45, 0.62, rough) * 0.8 * flick);
                }

                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
                if (_Still < 0.5) return Out(Calm(InHouse(p, n, view, diff, spec, smooth) + burn) + Lin(_Glow.rgb), 1);

                // The baked light has no direction: the lamps' comes from above and the lava's from below, just for the bumps.
                half3 lean = n - plain, room = baked * baked * 4 * _LavaPower.rgb;
                half hot = dot(heat * heat * 4, _LavaNow.yzw);
                half open = Shade(p, plain);
                half3 light = room * clamp(1 + dot(lean, half3(0.3, 0.8, -0.5)) * 1.2, 0.3, 1.8) * open + HOT * hot * clamp(1 - lean.y * 1.4, 0.3, 1.9) * (0.4 + 0.6 * open) + Spouting(p, n);

                // Where they would land.
                if (plain.y > 0.5)
                    for (int k = 0; k < 2; k++)
                    {
                        float up = _LavaFeet[k].y - p.y, far = distance(p.xz, _LavaFeet[k].xz);
                        if (up < -0.15 || up > 6 || far > 0.6 || _LavaTeam[k].a < 0.5) continue;
                        half air = saturate((_LavaFeet[k].w - 0.12) * 5), fade = 1 - up / 7;
                        light *= 1 - 0.62 * smoothstep(0.33, 0.10, far) * fade;
                        burn += _LavaTeam[k].rgb * (0.9 * air * fade * smoothstep(0.035, 0.012, abs(far - 0.34)));
                    }

                half3 bend = fwidth(plain);
                smooth *= saturate(1.1 - dot(bend, bend) * 2); // or thin round things glitter
                half less = 1 - smooth, facing = saturate(dot(n, view));
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + less * less * 3);
                half3 c = diff * light + MirrorInHouse(p, reflect(-view, n), less, room + 0.05, half2(hot, hot * 0.3)) * shine * open;
                return Out(Calm(Haze(c, p) + burn), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow (appdata_base v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
