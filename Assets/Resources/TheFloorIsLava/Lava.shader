// The floor. On House/Lava.fbx: colour.r = how steeply it falls there, colour.g = there's still carpet at the start; uv = metres
// across and along the way it runs. A geyser's column is the same stuff on its way up (_Spout).
Shader "Arena/Lava"
{
    Properties
    {
        _Carpet ("Carpet", 2D) = "gray" {}
        _Tint ("The carpet's colour", Color) = (0.36, 0.52, 0.72, 1)
        _Spout ("1: shoots up", Float) = 0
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
            #include "../Den/Den.cginc"

            sampler2D _Carpet;
            half4 _Tint;
            float _Spout;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; half3 normal : TEXCOORD2; half4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                float t = _Time.y;
                if (_Spout > 0.5)
                {
                    // Lumps that run up it.
                    float round = v.uv.x * 2.64; // 2.38 m is once round
                    float lump = sin(v.uv.y * 5 - t * 15 + round) * 0.05 + sin(v.uv.y * 9 - t * 24 - round * 2) * 0.035 + sin(v.uv.y * 3 - t * 9 + round * 3) * 0.03;
                    p += UnityObjectToWorldNormal(v.normal) * lump * saturate(v.uv.y * 2);
                }
                else p.y += 0.018 * (sin(p.x * 1.7 + t * 1.1) + sin(p.z * 1.3 - t * 0.9)) * saturate(1 - v.color.r * 2) * saturate(Melted(p, 0.5)); // it heaves
                o.world = p;
                o.pos = UnityWorldToClipPos(p);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            // How hot (0 crust, 1 white-hot) to what colour.
            half3 Molten(half h)
            {
                half3 c = lerp(half3(0.026, 0.007, 0.007), half3(0.42, 0.022, 0.004), smoothstep(0.05, 0.40, h));
                c = lerp(c, half3(1.35, 0.20, 0.012), smoothstep(0.34, 0.70, h));
                return lerp(c, half3(2.5, 1.05, 0.17), smoothstep(0.72, 1.05, h));
            }

            float Dice(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half4 frag (v2f i) : SV_Target
            {
                float3 p = i.world;
                float t = _Time.y;
                half falls = smoothstep(0.15, 0.5, i.color.r) * (1 - _Spout);
                half fast = max(falls, _Spout);

                // Plates of crust that drift about. Down the stairs they're torn to streaks.
                float2 at = p.xz;
                half3 cloud = tex2D(_LavaFlow, at * 0.075 + float2(t * 0.006, -t * 0.004)).rgb;
                float2 bent = at + (cloud.rb - 0.5) * 1.5;
                half big = tex2D(_LavaFlow, bent * 0.17 + float2(t * 0.011, -t * 0.015)).g, small = tex2D(_LavaFlow, bent * 0.47 + float2(-t * 0.017, t * 0.009)).g;
                half crust = smoothstep(0.04, 0.40, big) * (0.66 + 0.34 * smoothstep(0.02, 0.30, small));
                crust *= smoothstep(0.16, 0.42, cloud.r + 0.10); // where it's thin, there's none
                half heat = 1.0 - crust * 0.90 - 0.26 * cloud.b;
                heat += 0.07 * sin(t * 1.3 + cloud.r * 25); // it breathes
                if (fast > 0.01)
                {
                    float2 run = float2(i.uv.x * 0.42, (i.uv.y - t * (_Spout > 0.5 ? 4.5 : 1.5)) * 0.13);
                    half streak = tex2D(_LavaFlow, run + (cloud.rb - 0.5) * 0.10).r, thin = tex2D(_LavaFlow, run * float2(2.3, 1.7)).b;
                    half stream = 0.5 + 1.5 * (streak - 0.45) + 0.9 * (thin - 0.5);
                    heat = lerp(heat, _Spout > 0.5 ? stream * 0.75 + 0.30 : stream, fast);
                }

                // Round everything that stands in it, it's open, and laps.
                float2 uv = (p.xz - PLAN_FROM) / PLAN_SPAN;
                half2 map = tex2Dlod(_LavaMap, float4(uv, 0, 0)).rg;
                float far = (p.y > 4.9 ? map.r : p.y < 0.2 ? map.g : 1) * 0.8;
                for (int k = 0; k < 16; k++)
                {
                    float4 o = _LavaThings[k];
                    if (o.w > 0 && abs(o.y - p.y) < 0.6) far = min(far, distance(p.xz, o.xz) - o.w);
                }
                far += (cloud.b - 0.5) * 0.10;
                if (_Spout < 0.5)
                {
                    heat = max(heat, smoothstep(0.15, 0.02, far) * 1.05);
                    heat += 0.13 * sin(far * 30 - t * 2.6) * smoothstep(0.42, 0.06, far) * (1 - falls);
                }

                // Bubbles, one to a square and never at the same time.
                half glint = 0;
                if (fast < 0.5)
                {
                    float2 cell = floor(at / 1.15), in_ = at - (cell + 0.5) * 1.15;
                    float dice = Dice(cell), beat = t * (0.16 + 0.12 * dice) + dice * 9, life = frac(beat), size = 0.05 + 0.13 * Dice(cell + floor(beat));
                    in_ -= (float2(Dice(cell + 3 + floor(beat)), Dice(cell + 7 + floor(beat))) - 0.5) * 0.6;
                    float grown = size * sqrt(saturate(life / 0.55)), d = length(in_);
                    if (life < 0.55) { half dome = saturate(d / grown); heat = lerp(heat, 0.52 + 0.42 * dome * dome, step(d, grown)); glint = step(d, grown) * smoothstep(0.35, 0.1, length(in_ - float2(-0.3, 0.3) * grown) / grown); }
                    else heat += smoothstep(0.05, 0, abs(d - size - (life - 0.55) * 1.3)) * (1 - life) * 1.3;
                }

                // Where it's about to spout, it boils.
                for (int g = 0; g < 2; g++)
                {
                    float s = _LavaSpouts[g].w, d = distance(p.xz, _LavaSpouts[g].xz);
                    if (s <= 0 || d > 2 || abs(p.y - _LavaSpouts[g].y) > 1) continue;
                    heat += smoothstep(0.75, 0.2, d) * min(s, 1) * (0.75 + 0.25 * sin(t * 30 + d * 20)) + (s > 1 ? 0.5 * sin(d * 16 - t * 18) * smoothstep(1.6, 0.4, d) : 0);
                }

                half3 c = Molten(saturate(heat)) * (0.85 + 0.15 * sin(t * 0.8 + p.x * 0.4));
                half3 room; half2 hot;
                Air(p + float3(0, 0.5, 0), room, hot);
                c += room * (0.035 * (1 - saturate(heat))) + glint * 0.6;

                // Before it's lava, it's a carpet.
                if (i.color.g > 0.5)
                {
                    half rough = tex2D(_LavaFlow, at * 0.43).b;
                    float gone = Melted(p, rough);
                    if (gone < 0.12)
                    {
                        half3 wool = Lin(tex2D(_Carpet, at * 0.9).rgb) * 4.6 * Lin(_Tint.rgb) * room * Shade(p, half3(0, 1, 0));
                        half coal = smoothstep(-0.55, -0.12, gone), edge = smoothstep(-0.16, 0.02, gone);
                        half crack = smoothstep(0.16, 0.02, small) * smoothstep(-0.7, -0.2, gone);
                        wool = lerp(wool, 0.012, coal) + HOT * (crack * 1.7 + edge * 3.2);
                        c = lerp(wool, c, smoothstep(0, 0.12, gone));
                    }
                }

                // Where they would land.
                if (_Spout < 0.5)
                    for (int f = 0; f < 2; f++)
                    {
                        float up = _LavaFeet[f].y - p.y, near = distance(p.xz, _LavaFeet[f].xz);
                        if (up < -0.15 || up > 6 || near > 0.6 || _LavaTeam[f].a < 0.5) continue;
                        half fade = 1 - up / 7;
                        c *= 1 - 0.55 * smoothstep(0.33, 0.10, near) * fade;
                        c += _LavaTeam[f].rgb * (1.6 * fade * saturate((_LavaFeet[f].w - 0.12) * 5) * smoothstep(0.04, 0.012, abs(near - 0.34)));
                    }
                return Out(Calm(Haze(c, p)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
