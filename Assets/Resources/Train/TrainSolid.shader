// Everything solid in Last Train: rock, sand, plants, the train and the two people. colour.rgb = its colour, darker where it's
// tucked away; colour.a = whether the sun gets there. _Kind says what it is made of; the grain is worked out here.
Shader "Arena/Train Solid"
{
    Properties
    {
        _Kind ("0 plain, 1 rock, 2 sand, 3 leaf, 4 wood, 5 paint, 6 iron, 7 brass, 8 cloth, 9 leather, 10 skin, 11 hair, 12 glow", Float) = 0
        _Goes ("0: with the land. 1: with the train. 2: turns about", Float) = 0
        _Slice ("Whether it is cut open for the camera beside the train", Float) = 0
        _Fade ("Thinned out near the eye", Float) = 0
        _Dye ("The player's colour, on what takes it", Color) = (1, 1, 1, 1)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Cull Off // cloth, leaves and rock that is cut open

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Train.cginc"

            float _Kind, _Goes, _Slice, _Fade;
            half4 _Dye, _Flash;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
                float3 spot : TEXCOORD2; // where on the thing itself, for its grain
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.spot = world + float3(0, 0, _Goes < 0.5 ? _TrainRide.x : -unity_ObjectToWorld._m23);
                o.world = world;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            // Tilts the normal by the slope of a height that was worked out for this pixel.
            half3 Bump(float3 p, half3 n, float high, float deep)
            {
                float3 px = ddx(p), py = ddy(p), a = cross(py, n), b = cross(n, px);
                float det = dot(px, a), hx = ddx(high), hy = ddy(high);
                float3 slope = (det < 0 ? -1 : 1) * (hx * a + hy * b) * deep;
                return normalize(abs(det) * n - slope);
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 to = _WorldSpaceCameraPos - i.world;
                float far = length(to), near = saturate(1 - far / 55);
                half3 view = to / max(far, 1e-3), n = normalize(i.normal);
                if (_Fade > 0) // in a fine grain of holes, so that nothing has to be drawn in order
                    clip(smoothstep(0.30, 0.95, far) - 0.004 - 0.99 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))));
                int kind = (int)(_Kind + 0.5);
                bool behind = dot(n, view) < 0;
                if (_Slice > 0.5 && _TrainRide.y > 0.5)
                {
                    clip(_TrainRide.z - i.world.x);
                    // Beams and lanterns on this side, below the ceiling: nothing in front of the two
                    if (_Kind > 1.5 && i.world.y < 1.2) clip(0.3 - i.world.x);
                    if (behind && kind == 1) // the inside of the mountain
                    {
                        float3 q = float3(i.pos.xy * 0.006, 1);
                        return Out(half3(0.060, 0.030, 0.022) * (0.75 + 0.5 * Noise(q * float3(5, 1.2, 1))), 1);
                    }
                }
                half3 base = i.color.rgb;
                half polish = 0.12, soft = 0, through = 0, sheen = 0, metal = 0, lit = i.color.a, close = 1;
                float3 p = i.spot;
                if (kind != 1 && kind != 2 && behind) n = -n;

                if (kind == 1) // beds of red stone, cracks, crumbs
                {
                    float wander = Noise(p * 0.21) * 1.6;
                    float beds = Noise(float3(p.x * 0.09, (p.y + wander) * 1.7, p.z * 0.09)), fine = Rough(p * float3(0.9, 1.9, 0.9)), grit = Noise(p * 7);
                    float crack = Noise(float3(p.x * 0.8, p.y * 0.06, p.z * 0.8)), split = smoothstep(0.035, 0.0, abs(crack - 0.5)) * smoothstep(0.35, 0.65, fine);
                    n = Bump(p, n, beds * 0.6 + fine * 0.6 + grit * 0.10 * near - split * 0.5, 0.30 * (0.3 + 0.7 * near));
                    base *= (0.64 + 0.56 * fine + 0.30 * (beds - 0.5)) * (1 - 0.5 * split);
                    polish = 0.05;
                }
                else if (kind == 2) // sand, and it goes by fast: longer than it's wide
                {
                    float3 q = float3(p.x, p.y, p.z * 0.22);
                    float big = Rough(q * 0.42), fine = Rough(q * float3(4.5, 1, 4.5));
                    n = Bump(p, n, fine * 0.7 + big, 0.16 * near);
                    base = lerp(dot(base, half3(0.3, 0.55, 0.15)), base, 0.88) * (0.60 + 0.36 * big + 0.26 * fine * (0.3 + 0.7 * near));
                    polish = 0.04; soft = 0.12;
                }
                else if (kind == 3) { through = 0.45; soft = 0.30; base *= 0.8 + 0.4 * Noise(p * 6); }
                else if (kind == 4)
                {
                    if (_Goes < 1.5)
                    {
                        float3 q = abs(n.y) > 0.6 ? float3(p.x * 46, p.y * 9, p.z * 2.4) : float3(p.x * 34, p.y * 2.2, p.z * 34);
                        if (_Goes > 0.5) { float grain = Noise(q) * 0.6 + Noise(q * 2.7 + 3) * 0.4; base *= 0.70 + 0.55 * grain; n = Bump(p, n, grain, 0.010 * near); base *= 0.82 + 0.34 * Rough(p * float3(1.7, 1.7, 0.6)); }
                        else if (abs(p.x) < 1.6 && p.y < -4) base = lerp(base, half3(0.27, 0.155, 0.095) * i.color.a, 0.62); // sleepers: too quick to see one by one
                    }
                    polish = 0.20;
                }
                else if (kind == 5) { float worn = Rough(p * float3(2.6, 3.4, 1.3)); base *= 0.78 + 0.40 * worn; base = lerp(base, half3(0.33, 0.19, 0.11), saturate(0.55 - i.color.g) * 0.10 + 0.10 * saturate(n.y)); polish = 0.52 - 0.25 * worn; }
                else if (kind == 6) { polish = 0.60; metal = 0.7; }
                else if (kind == 7) { polish = 0.80; metal = 1; }
                else if (kind == 8) { soft = 0.22; through = 0.10; sheen = 0.10; polish = 0.05; }
                else if (kind == 9) { polish = 0.46; }
                else if (kind == 10) { soft = 0.36; polish = 0.36; }
                else if (kind == 11) { polish = 0.45; }
                base *= Lin(_Dye.rgb);
                if (kind == 12) return Out(Dust(base * 3.2, i.world), 1);

                half dark = Under(i.world);
                lit *= 1 - dark;
                if (_Goes > 0.5 && _Goes < 1.5 && i.world.y > -1.5) { half2 s = Shadows(i.world + n * 0.004); lit *= s.x; close = 0.45 + 0.55 * s.y; }
                half sun = dot(n, _TrainSun.xyz);
                half3 light = SUNLIGHT * saturate((sun + soft) / (1 + soft)) * lit;
                if (kind == 10) light += SUNLIGHT * half3(0.30, 0.06, 0.02) * saturate(1 - abs(sun) * 3) * lit; // blood under the skin
                light += SUNLIGHT * through * saturate(-sun) * lit * 0.8;
                light += Around(n) * (0.60 + 0.40 * max(lit, _Fade > 0 ? dark : 0)) * close * (1 - (_Fade > 0 ? 0.10 : 0.50) * dark);
                float3 shot = _TrainFlash.xyz - i.world;
                float away2 = dot(shot, shot);
                light += half3(6.0, 3.4, 1.4) * _TrainFlash.w * saturate(dot(n, shot) / sqrt(max(away2, 1e-4)) * 0.7 + 0.3) / (0.35 + away2);
                half3 c = base * light * (1 - 0.55 * metal);

                half3 h = normalize(view + _TrainSun.xyz);
                half rim = 1 - saturate(dot(n, view)), edge = rim * rim * rim * rim;
                half shiny = exp2(2.5 + polish * 7.5), glint = pow(saturate(dot(n, h)), shiny) * polish * polish * (1 + polish * 6);
                half3 mirror = lerp(half3(0.4, 0.4, 0.4), base * 1.7, max(metal, 0.3));
                c += SUNLIGHT * glint * lit * mirror;
                half3 back = reflect(-view, n);
                half3 seen = lerp(half3(0.42, 0.22, 0.13), Evening(float3(back.x, abs(back.y), back.z)), smoothstep(-0.12, 0.10, back.y));
                c += seen * (polish * polish * 0.05 + edge * polish * 0.40 + metal * polish * 0.55) * mirror * (0.45 + 0.55 * lit) * close * (1 - 0.85 * dark);
                c += base * Around(half3(0, 1, 0)) * sheen * edge * 6; // fluff on cloth, against the light
                if (_Fade > 0) c += SUNLIGHT * 0.12 * edge * saturate(0.55 - dot(view, _TrainSun.xyz)) * (0.3 + 0.7 * lit); // round both of them, so they stand out
                c = Dust(c, i.world);
                c = lerp(c, Lin(_Flash.rgb) * 1.4, _Flash.a * (0.4 + 0.6 * rim));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
