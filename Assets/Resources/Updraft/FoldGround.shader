// Streets with their traffic, and the harbour. One flat sheet: what is where follows from the plan of the town (City.cs).
Shader "Arena/Updraft Ground"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            static const float AVENUE = 22, LOT = 56, STREET = 16, PITCH = 72, FIRST = 30, SHORE = 470, SIDE = 299;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            // Cars on one side of a road. x: along it, y: across it from its middle. Adds their paint and their lamps.
            half4 Cars(float2 p, float half_, float seed, float w, out half3 lamps)
            {
                lamps = 0;
                if (w > 2.2) { lamps = half3(1.0, 0.45, 0.2) * 0.05; return 0; }
                float way = p.y > 0 ? 1 : -1, lane = floor(abs(p.y) / 3.4), y = frac(abs(p.y) / 3.4) * 3.4 - 1.7;
                if (abs(p.y) > half_) return 0;
                float id = seed * 7.7 + lane * 3.1 + way * 1.7, speed = 6 + 3 * Hash(float2(id, 1.7));
                float x = p.x * way - _FoldTime.x * speed, n = floor(x / 13), here = Hash(float2(n, id));
                if (here > 0.52) return 0;
                x = (x / 13 - n) * 13 - 3.5 - here * 9;
                float body = smoothstep(w, -w, max(abs(x) - 2.1, abs(y) - 0.9));
                half3 paint = lerp(half3(0.05, 0.05, 0.06), half3(0.62, 0.60, 0.56), Hash(float2(n * 1.3, id)));
                if (Hash(float2(n, id * 2.1)) > 0.8) paint = half3(0.75, 0.42, 0.04); // a taxi
                paint = lerp(paint, 0.03, smoothstep(w, -w, abs(x + 0.2) - 1.1) * smoothstep(w, -w, abs(y) - 0.75) * 0.7);
                float ahead = x - 2.1, beam = saturate(1 - ahead / 9) * step(0, ahead) * saturate(1 - abs(y) / (0.8 + ahead * 0.16));
                lamps = half3(1.0, 0.82, 0.55) * (beam * beam * 0.45 + 2.2 * smoothstep(0.35 + w, 0.1, abs(x - 2.0)) * smoothstep(0.95, 0.6, abs(abs(y) - 0.55) + 0.4));
                lamps += half3(1.4, 0.10, 0.05) * smoothstep(0.35 + w, 0.1, abs(x + 2.05)) * smoothstep(0.95, 0.6, abs(abs(y) - 0.6) + 0.4);
                return half4(paint, body);
            }

            half3 Streets(float3 p, half sun)
            {
                float x = abs(p.x), side = p.x < 0 ? -1 : 1, col = floor((x - AVENUE * 0.5) / PITCH), row = floor((p.z - FIRST) / PITCH);
                float inx = x - AVENUE * 0.5 - col * PITCH, inz = p.z - FIRST - row * PITCH;
                bool avenue = x < AVENUE * 0.5, up = avenue || inx > LOT, across = inz > LOT, square = up && across;
                float w = max(fwidth(p.x), fwidth(p.z)) * 0.7;
                float dx = avenue ? p.x : inx - LOT - STREET * 0.5, dz = inz - LOT - STREET * 0.5, wide = avenue ? AVENUE * 0.5 - 3 : STREET * 0.5 - 2.6;
                half3 road = half3(0.040, 0.042, 0.050) * (0.8 + 0.4 * Noise(p.xz * 0.7)), walk = half3(0.17, 0.155, 0.145) * (0.85 + 0.3 * Noise(p.xz * 2.3));
                half3 c = walk, lamps = 0;
                half4 car = 0;
                if (up || across)
                {
                    bool z = up && !square; // it runs ahead
                    float2 q = z ? float2(p.z, dx) : float2(p.x, dz);
                    float most = z ? wide : STREET * 0.5 - 2.6;
                    float on = square ? 1 : smoothstep(w, -w, abs(q.y) - most);
                    c = lerp(walk, road, on);
                    if (!square)
                    {
                        float line_ = smoothstep(0.14 + w, 0.14 - w, abs(q.y)) * Cover(q.x / 6, 0, z && avenue ? 1 : 0.5, w / 6);
                        // Stripes to cross on, at both ends.
                        float end = z ? min(inz, LOT - inz) : min(inx, LOT - inx);
                        line_ = max(line_, smoothstep(w, -w, abs(end - 2.2) - 1.4) * Cover(q.y / 1.2, 0.0, 0.5, w / 1.2));
                        c = lerp(c, half3(0.62, 0.58, 0.50), line_ * on * 0.75 * saturate(0.35 / w));
                        car = Cars(q, most, (z ? col * side + 20 : row + 50), w, lamps);
                    }
                }
                c = lerp(c, car.rgb, car.a);
                // Street lamps have just come on.
                float2 post = float2(up ? abs(dx) - wide - 0.8 : 9, frac(p.z / 24) * 24 - 12);
                lamps += half3(1.0, 0.56, 0.22) * (0.50 * exp(-dot(post, post) * 0.022)) * (up ? 1 : 0);
                float2 post2 = float2(across ? abs(dz) - STREET * 0.5 + 1.8 : 9, frac(p.x / 24) * 24 - 12);
                lamps += half3(1.0, 0.56, 0.22) * (0.40 * exp(-dot(post2, post2) * 0.022)) * (across ? 1 : 0);
                return Lit(c, p, half3(0, 1, 0), sun, 0.42) + lamps * (0.25 + c * 4);
            }

            half3 Water(float3 p, float3 view, float far)
            {
                float t = _FoldTime.x;
                float2 q = p.xz * 0.11, blow = _FoldTime.yz * t * 0.12, e = float2(0.35, 0);
                // Waves fade into a shine the farther away they are.
                float calm = 1 / (1 + far * 0.0035);
                #define WAVE(s) (Clouds((s) - blow) * 1.3 + Noise((s) * 3.7 - blow * 2.1 + t * 0.13) * 0.45)
                float h = WAVE(q), hx = WAVE(q + e.xy), hy = WAVE(q + e.yx);
                half3 n = normalize(float3((h - hx) * 0.55 * calm, 1, (h - hy) * 0.55 * calm));
                float3 r = reflect(-view, n);
                r.y = abs(r.y) + 0.01;
                float f = 0.04 + 0.90 * pow(1 - saturate(dot(view, n)), 4);
                half3 c = half3(0.012, 0.035, 0.050) + Sky(normalize(r)) * f * 0.92;
                float shine = saturate(dot(normalize(float3(r.x, r.y * 0.5, r.z)), normalize(float3(SUN.x, SUN.y * 0.5, SUN.z))));
                c += SUNLIGHT * (pow(shine, 220) * 1.8 + pow(shine, 24) * 0.12);
                return c;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, view = _WorldSpaceCameraPos - p;
                float far = length(view);
                view /= far;
                half3 c;
                if (p.z > SHORE) c = Water(p, view, far);
                else if (p.z > SHORE - 8) // the quay
                {
                    c = half3(0.20, 0.17, 0.15) * (0.7 + 0.5 * Noise(p.xz * 1.3)) * (1 - 0.5 * Cover(p.x / 4, 0, 0.03, fwidth(p.x) / 4));
                    c = Lit(c, p, half3(0, 1, 0), Sunny(p, half3(0, 1, 0)), 0.8);
                }
                else c = Streets(p, Sunny(p, half3(0, 1, 0)));
                return Out(Haze(c, p), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
