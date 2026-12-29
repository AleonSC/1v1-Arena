// The night over the farm: two blues with a wavy edge, round stars, a big yellow moon, and flat clouds. Towards the end the east goes red.
Shader "Taken/Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Taken.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                // Always round the camera, as far away as it goes.
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 260.0, 1.0));
                return o;
            }

            // One size of stars, in a grid laid over the six sides of a cube. grid: how many to a side, some: how many of the places have one.
            float Stars(float3 way, float grid, float some, float size)
            {
                float3 a = abs(way);
                float side = a.x > a.y && a.x > a.z ? 0.0 : a.y > a.z ? 1.0 : 2.0;
                float2 q = side < 0.5 ? way.zy / a.x : side < 1.5 ? way.xz / a.y : way.xy / a.z;
                float sign_ = side < 0.5 ? way.x : side < 1.5 ? way.y : way.z;
                q *= grid;
                float2 cell = floor(q);
                float3 id = float3(cell, side * 2.0 + step(0.0, sign_) + grid);
                float x = Hash(id + 11.3), y = Hash(id + 27.1), much = Hash(id + 43.7), r = length(q - cell - 0.2 - 0.6 * float2(x, y));
                float w = length(fwidth(way)) * grid; // how much of a cell a pixel is
                size = max(size * (0.45 + 0.9 * much * much), w * 0.75);
                return step(1.0 - some, Hash(id)) * saturate((size - r) / max(w, 1e-4) + 0.5) * step(0.12, frac(y * 7.0 + _TakenMoon.w * 0.21 * (0.5 + x)));
            }

            // Black bubbles round something with more power in it than there ought to be: they swarm, and are larger further out. p: from its middle, 1 at the edge.
            float Bubbles(float2 p, float seed)
            {
                float all = 0.0; float t = _TakenMoon.w;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float2 q = p * (k == 0 ? 5.0 : 8.5) + float2(seed + 3.7 * k, 0.4 * t * (k == 0 ? 1.0 : -0.7)), cell = floor(q);
                    [unroll] for (int j = 0; j < 9; j++)
                    {
                        float2 c = cell + float2(j % 3 - 1, j / 3 - 1); float a = Hash(float3(c, seed + k)), b = Hash(float3(c, seed + k + 9.0));
                        float2 at = c + 0.5 + 0.36 * float2(sin(t * (1.0 + a) + b * 6.3), cos(t * (1.2 + b) + a * 6.3)), home = (at - float2(seed + 3.7 * k, 0.4 * t * (k == 0 ? 1.0 : -0.7))) / (k == 0 ? 5.0 : 8.5);
                        float ring = saturate(1.0 - abs(length(home) - 0.80) * 3.2), size = (0.12 + 0.52 * a) * ring;
                        all = max(all, step(length(q - at), size) * step(0.35, b));
                    }
                }
                return all;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                float up = way.y, dawn = _TakenSky.x, around = atan2(way.x, way.z), wave = 0.06 * sin(around * 3.0 + 1.0) + 0.035 * sin(around * 7.0 + 0.5) + 0.05 * (Noise(way * 6.0) - 0.5);
                float3 c = lerp(Ink(4, 2, 0), Ink(4, 3, 0), Crisp(up + wave, 0.26));
                c = lerp(c, Ink(4, 4, 1), Crisp(up + wave * 1.4, 0.74));
                // Morning, in bands: yellow over the hills, then red and violet, and the blue goes pale.
                float east = dot(normalize(float3(way.x, 0.02, way.z)), float3(0.97, 0.0, 0.24)) * 0.5 + 0.5, rise = dawn * (0.35 + 0.75 * east) - up + wave * 0.6;
                c = lerp(c, Ink(3, 2, 0), Crisp(dawn + 0.3 * wave - up * 0.4, 0.40));
                c = lerp(c, Ink(2, 3, 0), Crisp(rise, 0.26)); c = lerp(c, Ink(0, 3, 1), Crisp(rise, 0.42)); c = lerp(c, Ink(0, 2, 3), Crisp(rise, 0.60)); c = lerp(c, Ink(0, 1, 3), Crisp(rise, 0.78)); c = lerp(c, Ink(0, 0, 3), Crisp(rise, 0.92));

                float3 side = normalize(cross(float3(0, 1, 0), MOON_AT)), top = cross(MOON_AT, side);
                float2 q = float2(dot(way, side), dot(way, top)) / 0.085; float r = length(q), there = step(0.0, dot(way, MOON_AT)), night = 1.0 - step(0.62, dawn);
                float stars = max(Stars(way, 9.0, 0.45, 0.034), Stars(way, 24.0, 0.42, 0.040)) * step(0.05, up) * step(dawn, 0.35) * (1.0 - there * step(r, 1.9));
                c = lerp(c, Ink(0, 0, 0), stars);

                // The moon, with a halo in two steps and its seas in a second yellow.
                c = lerp(c, Ink(3, 1, 0), there * night * Crisp(-r - 0.05 * sin(atan2(q.y, q.x) * 11.0), -1.85) * step(dawn, 0.35));
                c = lerp(c, Ink(2, 0, 0), there * night * Crisp(-r, -1.38) * step(dawn, 0.35));
                float3 face = lerp(Ink(0, 0, 2), Ink(0, 1, 3), Crisp(Fbm2(q), 0.56)); face = lerp(face, Ink(0, 1, 4), Crisp(length(q - float2(-0.28, 0.16)), 1.02));
                c = lerp(c, face, there * night * Crisp(-r, -1.0));
                c = lerp(c, 0.0, there * night * Crisp(-abs(r - 1.02), -0.022));

                // Clouds: long, flat below and bumpy above.
                float t = _TakenMoon.w * 0.004, cloud = 0.0, rim = 0.0;
                [unroll] for (int k = 0; k < 2; k++)
                {
                    float high = k == 0 ? 0.17 : 0.40, a = around * (k == 0 ? 2.0 : 4.0) + t * (k + 1) + k * 2.0, long_ = Noise(float3(cos(a * 0.5) * 3.0 + k * 5.0, sin(a * 0.5) * 3.0, 4.0 * k + 1.0));
                    float bumps = abs(sin(a * 9.0 + k)) * 0.35 + abs(sin(a * 5.5 + 1.7)) * 0.65, body = saturate((long_ - 0.52) * 4.0), roof = high + 0.075 * body * (0.45 + 0.55 * bumps), base = high - 0.012 * body;
                    float in_ = Crisp(roof - up, 0.0) * Crisp(up - base, 0.0) * step(0.02, body), line_ = Crisp(roof + 0.0035 - up, 0.0) * Crisp(up - base + 0.0035, 0.0) * step(0.02, body);
                    float3 white = lerp(Ink(2, 1, 0), Ink(0, 2, 1), step(0.35, dawn)), low = lerp(Ink(3, 2, 0), Ink(1, 3, 1), step(0.35, dawn));
                    c = lerp(c, 0.0, line_); c = lerp(c, lerp(low, white, Crisp(up, base + 0.45 * (roof - base))), in_);
                }

                // The sun itself, once it's over.
                float sun = acos(clamp(dot(way, normalize(float3(0.97, lerp(-0.10, 0.075, saturate(dawn * 2.0 - 1.0)), 0.24))), -1.0, 1.0)) / 0.10;
                c = lerp(c, Ink(0, 0, 1), Crisp(-sun, -1.0) * step(0.5, dawn));

                // What the ship does to the air round it.
                float3 to = _TakenShip.xyz + float3(0, 0.8, 0) - _WorldSpaceCameraPos; float off = length(to); to /= max(off, 0.1);
                if (_TakenShip.y > 6.0 && dot(to, way) > 0.2 && off < 160.0)
                {
                    float3 right = normalize(cross(float3(0, 1, 0), to) + float3(1e-4, 0, 0)), above = cross(to, right);
                    float2 e = float2(dot(way, right), dot(way, above)) / dot(way, to) * off / float2(8.2, 5.4); float d = length(e) + 0.10 * (Noise(float3(e * 3.0, _TakenMoon.w * 0.7)) - 0.5) + 0.03 * sin(atan2(e.y, e.x) * 9.0 + _TakenMoon.w);
                    float3 hue = Hue(_TakenShipLook.rgb * _TakenShipLook.rgb);
                    c = lerp(c, lerp(hue, 1.0, 0.45), step(d, 1.0)); c = lerp(c, 1.0, step(d, 0.66));
                    c = lerp(c, 0.0, Bubbles(e, 3.0) * step(length(e), 1.5));
                }

                if (_TakenEyes.y > 0.5) c = lerp(Thermal(0.05), Thermal(0.14), step(0.5, dot(c, float3(0.3, 0.5, 0.2))));
                return TakenOut(c, 0.04);
            }
            ENDCG
        }
    }
    Fallback Off
}
