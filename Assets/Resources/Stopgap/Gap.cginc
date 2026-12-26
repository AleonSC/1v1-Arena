// Shared by the shaders of Stopgap: late afternoon in canyon country. No Unity lights but the sun's shadow map: GapAir.cs sets the
// _Gap... globals. All sums here are in linear light. What the models carry in their corners: see Art/Stopgap/bench.py.
#ifndef GAP_INCLUDED
#define GAP_INCLUDED
#include "UnityCG.cginc"

float4 _GapSun;    // xyz: which way the sun is, w: the time

static const float3 SUNLIGHT = float3(3.25, 2.50, 1.62);

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 GapOut(float3 c, float a)
{
    // Filmic: bright parts bend off softly instead of being cut.
    c = max(c, 0.0) * 0.86;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(max(c, 0.0), 0.4545);
    #endif
    return float4(c, a);
}

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
float Fbm(float3 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.16; }

// The sky without its clouds: also what the haze takes its colour from.
float3 GapSky(float3 way)
{
    float up = way.y, sun = saturate(dot(normalize(float3(way.x, 0.02, way.z)), normalize(float3(_GapSun.x, 0.02, _GapSun.z))) * 0.5 + 0.5);
    float3 low = lerp(float3(0.86, 0.66, 0.56), float3(1.45, 1.00, 0.60), sun * sun);
    float3 mid = lerp(float3(0.26, 0.50, 0.70), float3(0.62, 0.68, 0.66), sun * sun);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.26, up));
    c = lerp(c, float3(0.055, 0.21, 0.50), smoothstep(0.16, 0.90, up));
    float close = saturate(dot(way, _GapSun.xyz));
    return c + float3(1.0, 0.72, 0.40) * (pow(close, 8.0) * 0.22 + pow(close, 70.0) * 0.7);
}

// Warm dust far away, and cool shade down in the canyon.
float3 GapHaze(float3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float thick = 1.0 - exp(-max(far - 8.0, 0.0) * 0.0030), below = saturate(-p.y / 34.0);
    float3 air = GapSky(normalize(float3(way.x, abs(way.y) * 0.4 + 0.04, way.z)));
    c = lerp(c, float3(0.34, 0.34, 0.42), below * (1.0 - exp(-far * 0.012)) * 0.75);
    return lerp(c, air, thick * 0.92);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; };

float GapGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// What a surface sends towards the eye. shadow: 1 in the sun.
float3 GapLight(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal, l = _GapSun.xyz;
    float rough = clamp(1.0 - s.smooth, 0.08, 1.0), nl = dot(n, l), nv = saturate(dot(n, v));
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal), body = s.color * (1.0 - s.metal);
    float open = s.open, up = n.y * 0.5 + 0.5;

    // Blue from above, and orange from the rock and the sand all round. Down in the canyon there is less of both.
    float deep = lerp(0.42, 1.0, smoothstep(-26.0, -0.5, p.y));
    float3 around = lerp(float3(0.58, 0.33, 0.20), float3(0.46, 0.60, 0.80), smoothstep(0.25, 1.0, up)) * (0.95 * deep) * lerp(open, 1.0, 0.15);
    float lit = saturate(nl) * shadow * smoothstep(0.0, 0.45, open);
    float3 c = body * (around + SUNLIGHT * (lit + s.thin * saturate(-nl * 0.8 + 0.2) * shadow));

    // Shine, and a sky to mirror.
    float3 f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    float3 r = reflect(-v, n);
    float3 sky = lerp(GapSky(normalize(float3(r.x, max(r.y, 0.03), r.z))), float3(0.50, 0.29, 0.18), saturate(0.35 - r.y) * 0.9);
    c += sky * f * lerp(0.35, 1.0, s.smooth) * open * open * deep;
    c += SUNLIGHT * f0 * (GapGloss(n, v, l, rough) * lit * 3.0);
    return c + s.glow;
}
#endif
