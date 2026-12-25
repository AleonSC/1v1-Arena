// Everything solid in Tightrope: rock, leaves, wood, rope, and the two people. colour.rgb = its colour, darker where it's
// tucked away; colour.a = whether the sun gets there. _Kind says what it is made of; the grain is worked out here.
Shader "Arena/Wire Solid"
{
    Properties
    {
        _Kind ("0 plain, 1 rock, 2 leaf, 3 wood, 4 rope, 5 cloth, 6 skin, 7 hair, 8 gloss, 9 cane", Float) = 0
        _Dye ("The player's colour, on what takes it", Color) = (1, 1, 1, 1)
        _Moves ("1: hangs from the rope's line. 2: a flag, from a pole at y w", Vector) = (0, 0, 0, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
        _Fade ("Thinned out near the eye", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off // leaves, cloth and flags are thin

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Wire.cginc"

            float _Kind, _Fade;
            half4 _Dye, _Flash;
            float4 _Moves;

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
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz, normal = UnityObjectToWorldNormal(v.normal);
                o.spot = world;
                if (_Moves.x > 1.5) // a flag: tied along the top and to the pole's side, the rest goes with the wind
                {
                    float hang = saturate((_Moves.w - world.y) / 1.9), t = _WireSun.w;
                    float wind = _WireSway.w * 0.012;
                    float roll = sin(t * 3.1 + world.y * 2.6 + world.x * 3 + world.z) * 0.55 + sin(t * 5.3 + world.y * 4.7 + world.x * 5) * 0.25;
                    float out_ = hang * (0.05 + 0.12 * hang) * (1 + abs(wind));
                    world.z += roll * out_;
                    world.x += (wind * 0.35 + 0.02 * roll) * hang * hang;
                    normal = normalize(normal + float3(0, cos(t * 3.1 + world.y * 2.6 + world.x * 3 + world.z) * 2.2 * out_, 0));
                }
                else if (_Moves.x > 0.5)
                {
                    float3 at = RopeAt(world.z), on = RopeAt(world.z + 0.02) - at;
                    world.xy += at.xy;
                    normal = normalize(normal - float3(0, 0, 1) * dot(normal.xy, on.xy) * 50);
                }
                else if (_Kind > 1.5 && _Kind < 2.5) // leaves shiver
                    world += sin(_WireSun.w * float3(1.9, 1.3, 1.7) + world.yzx * 1.7) * 0.012 * (1 + abs(_WireSway.w) * 0.04);
                o.world = world;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.normal = normal;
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

            half4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                if (_Fade > 0) // in a fine grain of holes, so that nothing has to be drawn in order
                    clip(smoothstep(0.35, 1.1, distance(_WorldSpaceCameraPos, i.world)) - 0.004 - 0.99 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 base = i.color.rgb;
                half polish = 0.12, soft = 0, through = 0, sheen = 0, lit = i.color.a;
                float far = distance(_WorldSpaceCameraPos, i.world), near = saturate(1 - far / 60);
                int kind = (int)(_Kind + 0.5);
                if (kind == 1) // sandstone: beds, cracks, crumbs
                {
                    float3 p = i.world;
                    float wander = Noise(p * 0.35) * 1.4;
                    float beds = Noise(float3(p.x * 0.12, (p.y + wander) * 2.3, p.z * 0.12)), fine = Rough(p * float3(1.6, 3.2, 1.6)), grit = Noise(p * 13);
                    float crack = Noise(float3(p.x * 1.3, p.y * 0.07, p.z * 1.3)), split = smoothstep(0.035, 0.0, abs(crack - 0.5)) * smoothstep(0.35, 0.65, fine);
                    float high = beds * 0.5 + fine * 0.55 + grit * 0.10 * near - split * 0.45;
                    n = Bump(p, n, high, 0.20 * (0.25 + 0.75 * near));
                    base *= 0.60 + 0.62 * fine + 0.22 * (beds - 0.5) + 0.16 * (grit - 0.5) * near;
                    base *= 1 - 0.55 * split;
                    half green = smoothstep(0.05, 0.28, i.color.g - i.color.r * 0.98); // moss, where Blender put it
                    base = lerp(base, base * (0.65 + 0.7 * Noise(p * 9)), green);
                    polish = 0.06;
                }
                else if (kind == 2) { through = 0.65; soft = 0.35; n = facing > 0 ? n : -n; if (dot(n, half3(0, 1, 0)) < 0) n = -n; n = normalize(n + half3(0, 0.7, 0)); }
                else
                {
                    if (kind != 4 || true) n = facing > 0 ? n : -n;
                    if (kind == 3) // boards and poles, by their colour alone: the grain runs along x or z on the deck, up a pole
                    {
                        float3 p = i.spot;
                        float3 q = abs(n.y) > 0.6 ? float3(p.x * 2.2, p.y * 9, p.z * 42) : float3(p.x * 34, p.y * 2.4, p.z * 34);
                        float grain = Noise(q) * 0.6 + Noise(q * 2.7 + 3) * 0.4;
                        base *= 0.70 + 0.55 * grain;
                        n = Bump(p, n, grain, 0.010 * near);
                        polish = 0.22;
                    }
                    else if (kind == 5) { soft = _Moves.x > 1.5 ? 0.9 : 0.25; through = _Moves.x > 1.5 ? 0.8 : 0.06; sheen = 0.10; polish = 0.05; }
                    else if (kind == 6) { soft = 0.38; polish = 0.38; }
                    else if (kind == 7) { polish = 0.55; }
                    else if (kind == 8) { polish = 0.92; }
                    else if (kind == 9) { polish = 0.62; }
                }
                base *= Lin(_Dye.rgb);

                half sun = dot(n, _WireSun.xyz);
                half3 light = SUNLIGHT * saturate((sun + soft) / (1 + soft)) * lit;
                if (kind == 6) light += SUNLIGHT * half3(0.30, 0.06, 0.02) * saturate(1 - abs(sun) * 3) * lit; // blood under the skin
                light += SUNLIGHT * through * saturate(-sun) * lit * 0.7;
                light += Around(n) * (0.55 + 0.45 * lit);
                half3 c = base * light;

                half3 h = normalize(view + _WireSun.xyz);
                half away = 1 - saturate(dot(n, view)), edge = away * away * away * away;
                half shiny = exp2(2.5 + polish * 7.5), glint = pow(saturate(dot(n, h)), shiny) * polish * polish * (1 + polish * 6);
                half3 mirror = kind == 8 ? base * 1.6 : lerp(half3(0.4, 0.4, 0.4), base, 0.35);
                c += SUNLIGHT * glint * lit * mirror;
                c += Morning(reflect(-view, n)) * (polish * polish * 0.06 + edge * polish * 0.5) * mirror * (kind == 8 ? 3 : 1) * (0.4 + 0.6 * lit);
                c += base * Around(half3(0, 1, 0)) * sheen * edge * 6; // fluff on cloth, against the light
                if (kind >= 5) c += SUNLIGHT * 0.10 * edge * saturate(0.6 + dot(-view, _WireSun.xyz)) * lit; // and round both of them, so they stand out
                c = Mist(c, i.world);
                c = lerp(c, Lin(_Flash.rgb) * 1.4, _Flash.a * (0.4 + 0.6 * away));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
