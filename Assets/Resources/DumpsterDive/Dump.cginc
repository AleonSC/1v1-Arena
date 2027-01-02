// Shared by the shaders of Dumpster Dive: late afternoon in a concrete pit, with a furnace at the far end. No Unity lights but the
// sun's shadow map: DumpAir.cs sets the _Dump... globals. All sums here are in linear light. What the models carry in their
// vertices: see Art/DumpsterDive/base.py.
#ifndef DUMP_INCLUDED
#define DUMP_INCLUDED
#include "UnityCG.cginc"

float4 _DumpSun;    // xyz: which way the sun is, w: the time
float4 _DumpFire;   // xyz: the mouth of the incinerator, w: how it burns, 0 to 1 and a bit
float4 _DumpFlash;  // xyz: something bright for a moment, w: how bright

static const float3 SUNLIGHT = float3(3.1, 2.25, 1.35);
static const float3 FIRELIGHT = float3(9.0, 3.3, 0.75);

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 DumpOut(float3 c, float a)
{
    // Filmic: bright parts bend off softly instead of being cut.
    c = max(c, 0.0) * 0.92;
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
float3 DumpSky(float3 way)
{
    float up = way.y, sun = saturate(dot(normalize(float3(way.x, 0.02, way.z)), normalize(float3(_DumpSun.x, 0.02, _DumpSun.z))) * 0.5 + 0.5);
    float3 low = lerp(float3(0.50, 0.52, 0.56), float3(1.25, 0.78, 0.42), sun * sun);
    float3 mid = lerp(float3(0.20, 0.36, 0.52), float3(0.62, 0.56, 0.50), sun * sun);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.34, up));
    c = lerp(c, float3(0.09, 0.22, 0.42), smoothstep(0.22, 0.95, up));
    float close = saturate(dot(way, _DumpSun.xyz));
    return c + float3(1.0, 0.62, 0.30) * (pow(close, 7.0) * 0.30 + pow(close, 60.0) * 0.8);
}

// Dust in the air, thickest at the bottom of the pit.
float3 DumpHaze(float3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float thick = 1.0 - exp(-max(far - 3.0, 0.0) * (0.0078 + 0.0070 * saturate(1.0 - p.y / 6.0)));
    float3 air = lerp(DumpSky(normalize(float3(way.x, abs(way.y) * 0.4 + 0.05, way.z))), float3(0.46, 0.41, 0.33), 0.45);
    float2 to = _DumpFire.xz - p.xz;
    air += FIRELIGHT * (_DumpFire.w * 0.05 / (1.0 + dot(to, to) * 0.05));
    return lerp(c, air, thick);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; };

float DumpGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 30.0);
}

// What a surface sends towards the eye. shadow: 1 in the sun.
float3 DumpLight(Stuff s, float3 p, float shadow)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal, l = _DumpSun.xyz;
    float rough = clamp(1.0 - s.smooth, 0.08, 1.0), nl = dot(n, l), nv = saturate(dot(n, v));
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal), body = s.color * (1.0 - s.metal);
    float open = s.open, up = n.y * 0.5 + 0.5;

    // The sky from above, cool; what the walls and the rubbish throw back from the side and below, warm. Deeper down there is less of both.
    float deep = lerp(0.55, 1.0, smoothstep(-0.5, 5.0, p.y));
    float3 around = lerp(float3(0.30, 0.235, 0.16), float3(0.44, 0.58, 0.72), smoothstep(0.1, 1.0, up)) * (0.95 * deep) * lerp(open, 1.0, 0.15);
    float lit = saturate(nl) * shadow * smoothstep(0.0, 0.45, open);
    float3 c = body * (around + SUNLIGHT * (lit + s.thin * saturate(-nl * 0.8 + 0.2) * shadow));

    // Shine, and a sky to mirror.
    float3 f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0);
    float3 r = reflect(-v, n);
    float3 sky = lerp(DumpSky(normalize(float3(r.x, max(r.y, 0.03), r.z))), float3(0.30, 0.27, 0.22), saturate(0.35 - r.y) * 0.9);
    c += sky * f * lerp(0.35, 1.0, s.smooth) * open * open * deep;
    c += SUNLIGHT * f0 * (DumpGloss(n, v, l, rough) * lit * 3.0);

    // The furnace.
    if (_DumpFire.w > 0.01)
    {
        float3 to = _DumpFire.xyz - p;
        float far = dot(to, to);
        to /= sqrt(max(far, 1e-3));
        float3 fire = FIRELIGHT * (_DumpFire.w / (1.0 + far * 0.32));
        c += (body * saturate(dot(n, to) * 0.8 + 0.2) + f0 * (DumpGloss(n, v, to, max(rough, 0.3)) * saturate(dot(n, to)))) * fire * lerp(0.4, 1.0, open);
    }
    if (_DumpFlash.w > 0.01)
    {
        float3 to = _DumpFlash.xyz - p;
        c += body * float3(1.0, 0.75, 0.3) * (_DumpFlash.w * saturate(dot(n, normalize(to)) * 0.7 + 0.3) / (1.0 + dot(to, to) * 0.5));
    }
    return c + s.glow;
}
#endif
