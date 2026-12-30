// The sky over the city: dusk, two rows of towers with lights in them, traffic in the air, and at the end of the street the tower with the
// seven on it. Below the horizon it is all there again, upside down, for the wet road.
Shader "Arena/Sector Sky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Geometry+400" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Sector.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };
            v2f vert(float4 vertex : POSITION) { v2f o; o.pos = UnityObjectToClipPos(vertex); o.way = vertex.xyz; return o; }

            /// One row of towers. p: across and up, in towers and in heights
            float Row(float2 p, float n, float low, float high, float seed, out float2 id, out float2 in0)
            {
                float k = floor(p.x * n), f = frac(p.x * n), h = low + Hash1(k + seed) * (high - low), step0 = Hash1(k * 3.7 + seed);
                h += (f > 0.3 && f < 0.3 + 0.4 * step0 ? 0.02 : 0.0) + (abs(f - 0.62) < 0.02 && step0 > 0.6 ? 0.05 : 0.0);
                id = float2(k, h); in0 = float2(f, p.y);
                return step(p.y, h);
            }
            float Lights(float2 at, float2 cells, float seed, float share)
            {
                float2 g = at * cells, c = floor(g), f = frac(g);
                return step(share, Hash2(c + seed)) * step(0.3, f.x) * step(f.x, 0.75) * step(0.3, f.y) * step(f.y, 0.7);
            }
            float Line2(float2 p, float2 a, float2 b) { float2 v = b - a, w = p - a; return length(w - v * saturate(dot(w, v) / dot(v, v))); }

            float4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.way);
                float up = abs(d.y), across = atan2(d.x, d.z), t = _SectorNow.x, beat = _SectorNow.z;
                float3 c = SkyAt(up);
                c += Pink * 0.32 * exp(-dot(float2(across, up - 0.05) * float2(2.2, 4.2), float2(across, up - 0.05) * float2(2.2, 4.2))) * (0.8 + 0.4 * beat);
                c += 0.05 * Cloud(float2(across * 4.0 + t * 0.01, up * 14.0)) * float3(0.8, 0.3, 0.9) * smoothstep(0.0, 0.3, up);
                float2 id, f;
                if (Row(float2(across, up), 11.0, 0.05, 0.30, 3.0, id, f) > 0.0) { c = lerp(float3(0.24, 0.075, 0.37), float3(0.42, 0.10, 0.38), saturate(1.0 - up * 8.0)); c += float3(1.0, 0.42, 0.63) * 0.55 * Lights(float2(across, up), float2(95.0, 62.0), 5.0, 0.74); }
                // Traffic, on two levels
                for (int k = 0; k < 2; k++)
                {
                    float s = k == 0 ? 1.0 : -1.0, u = across * 7.0 * s - t * 0.16, cell = floor(u), h = 0.33 + 0.045 * k + 0.012 * sin(across * 3.0 + k) + 0.012 * Hash1(cell + k * 9.0);
                    float x = (frac(u) - 0.5) / 7.0, y = up - h, on = step(0.35, Hash1(cell * 1.7 + k));
                    c = lerp(c, (k == 0 ? Cyan : Amber), on * step(abs(x), 0.012) * step(abs(y), 0.0022)); c = lerp(c, White, on * step(abs(x - 0.0135), 0.003) * step(abs(y), 0.0026));
                }
                if (Row(float2(across + 0.03, up), 7.6, 0.03, 0.19, 8.0, id, f) > 0.0) { c = lerp(float3(0.082, 0.047, 0.2), float3(0.2, 0.06, 0.24), saturate(1.0 - up * 11.0)); c += float3(0.48, 0.91, 1.0) * 0.8 * Lights(float2(across, up), float2(120.0, 78.0), 9.0, 0.80); }
                // The tower
                float x = abs(across), side = up < 0.39 ? 0.163 - up * 0.08 : 0.063 - (up - 0.39) * 0.09, edge = up < 0.39 ? side - x : up < 0.5 ? side - x : -1.0;
                float2 p = float2(across, up);
                if (edge > 0.0)
                {
                    c = lerp(Ink * 1.2, Violet * 1.1, 1.0 - smoothstep(0.001, 0.005, edge));
                    c += Amber * 0.8 * Lights(p, float2(150.0, 90.0), 2.0, 0.86) * step(0.012, edge) * step(up, 0.36);
                }
                c = lerp(c, Ink, step(x, 0.0035) * step(0.49, up) * step(up, 0.6)); c += Pink * 1.4 * exp(-length(p - float2(0.0, 0.61)) * lerp(240.0, 120.0, beat));
                float seven = min(Line2(p, float2(-0.062, 0.285), float2(0.062, 0.285)), Line2(p, float2(0.062, 0.285), float2(0.008, 0.115)));
                c = lerp(c, Pink * 1.25, 1.0 - smoothstep(0.0095, 0.012, seven)); c = lerp(c, White, 1.0 - smoothstep(0.003, 0.005, seven));
                c += Pink * (0.42 + 0.4 * beat) * exp(-seven * 26.0);
                c = lerp(c, float3(0.33, 0.07, 0.34), 0.75 * exp(-up * 26.0));
                return Shown(c, 1.0);
            }
            ENDCG
        }
    }
}
