// Shared by Apex Rush's shaders: the dusk sky, haze, and light from the sun, the street lamps, the cars and the explosions.
// Like ArenaArt.cginc, everything is worked out in linear light and turned into screen colours by ApexOut, so the picture
// is the same whichever colour space the project uses. RaceView.cs sets the _Apex... globals.
#ifndef APEX_ART_INCLUDED
#define APEX_ART_INCLUDED

#include "UnityCG.cginc"

float _ApexTime;              // seconds, runs with the game
sampler2D _ApexNoise;         // r: grit, g: blotches, b: big blotches, a: streaks along v
float4 _ApexCar[8];           // xyz: where each car is, w: how much its engine glows (boost)
float4 _ApexCarWay[8];        // xyz: the way it points, w: brake lights
float4 _ApexCarGlow[8];       // rgb: light underneath it, w: height off the road
float4 _ApexFlash[4];         // xyz: explosions and other bursts, w: reach
float4 _ApexFlashColor[4];    // rgb: their light

static const float3 ApexSunDir = float3(-0.6780, 0.2060, 0.7055); // the same as RaceView.SunFrom
static const float3 ApexSun = float3(3.6, 1.62, 0.62);
static const float3 ApexCyan = float3(0.03, 0.62, 1.0);
static const float3 ApexPink = float3(1.0, 0.045, 0.36);
static const float3 ApexLampLight = float3(1.0, 0.66, 0.36);

// Street lamps stand in pairs, this far apart, hanging over both edges of the main road.
static const float ApexLampGap = 42.0, ApexLampFirst = 20.0, ApexLampHigh = 7.7;

// ---------------------------------------------------------------- noise

float ApexHash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float2 ApexHash2(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}

float ApexValue(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(ApexHash(i), ApexHash(i + float2(1.0, 0.0)), f.x), lerp(ApexHash(i + float2(0.0, 1.0)), ApexHash(i + float2(1.0, 1.0)), f.x), f.y);
}

/// 1 inside a..b, with edges as soft as a pixel.
float ApexBand(float x, float a, float b, float soft) { return saturate((x - a) / soft + 0.5) * saturate((b - x) / soft + 0.5); }

// ---------------------------------------------------------------- colour

float3 ApexLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float ApexGrey(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }

/// Light to screen colour: a filmic curve, with very bright things going past 1, which is what the bloom looks for.
float3 ApexOut(float3 light)
{
    float peak = max(light.r, max(light.g, light.b));
    float3 c = saturate(light * (2.51 * light + 0.03) / (light * (2.43 * light + 0.59) + 0.14));
    c *= 1.0 + saturate((peak - 1.6) * 0.12) * 1.4;
    #ifdef UNITY_COLORSPACE_GAMMA
    return pow(max(c, 0.0), 0.4545);
    #else
    return c;
    #endif
}

// ---------------------------------------------------------------- sky and haze

/// The clear sky in a direction, without clouds, stars or the sun's disc.
float3 ApexSky(float3 d)
{
    float up = saturate(d.y), side = saturate(dot(d, ApexSunDir) * 0.5 + 0.5);
    float s2 = side * side, s4 = s2 * s2;
    float3 low = lerp(float3(0.17, 0.075, 0.26), float3(1.15, 0.36, 0.12), s4);
    float3 mid = lerp(float3(0.045, 0.036, 0.15), float3(0.42, 0.11, 0.20), s2);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.24, up));
    c = lerp(c, float3(0.012, 0.018, 0.075), smoothstep(0.08, 0.7, up));
    c += float3(1.0, 0.42, 0.14) * (pow(side, 26.0) * 0.55 + pow(side, 180.0) * 1.4);
    return lerp(c, float3(0.030, 0.022, 0.050), smoothstep(0.01, -0.22, d.y));
}

/// What a shiny thing sees around it: the sky, with the city cutting into the bottom of it.
float3 ApexAround(float3 d, float blur)
{
    float3 c = ApexSky(d);
    float around = atan2(d.x, d.z) * 12.0, cell = floor(around);
    float roof = 0.05 + 0.16 * ApexHash(float2(cell, 3.0)) * ApexHash(float2(cell, 9.0));
    float city = smoothstep(roof + 0.02 + blur * 0.2, roof - blur * 0.2, d.y);
    float lights = step(0.62, ApexHash(floor(float2(around * 6.0, d.y * 90.0)))) * saturate(1.0 - blur * 4.0) * 0.5 + 0.12;
    return lerp(c, float3(0.028, 0.024, 0.045) + float3(0.30, 0.19, 0.12) * lights * step(-0.01, d.y), city);
}

/// Haze over distance, coloured like the sky behind it.
float3 ApexHaze(float3 c, float3 p)
{
    float3 d = p - _WorldSpaceCameraPos;
    float far = length(d);
    d /= max(far, 0.001);
    float3 air = ApexSky(normalize(float3(d.x, max(d.y, 0.0) * 0.6 + 0.015, d.z)));
    float away = far * 0.00125, low = saturate(1.0 - p.y / 60.0);
    return lerp(air * 0.92, c, exp(-away * away - far * 0.0011 * low * low));
}

// ---------------------------------------------------------------- light

struct ApexMatter
{
    float3 albedo; // linear
    float3 normal;
    float rough;
    float metal;
    float open;    // how much of the sky it sees
    float3 glow;   // light it gives off
};

float ApexGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.002), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 60.0);
}

/// Light falling on a surface from the cars nearby: headlights in front, brake lights behind, neon underneath.
/// `under` darkens what is right below a car.
float3 ApexCarLight(float3 p, float3 n, out float under)
{
    float3 sum = 0.0;
    under = 1.0;
    for (int i = 0; i < 8; i++)
    {
        float3 d = p - _ApexCar[i].xyz, f = _ApexCarWay[i].xyz;
        float far = dot(d, d);
        if (far > 4900.0) continue;
        float ahead = dot(d, f);
        float3 off = d - f * ahead;
        float rise = off.y, wide = length(float2(off.x, off.z));
        // Two beams that spread into one.
        float reach = max(ahead - 2.2, 0.0), lobe = (wide - 0.5) / (0.45 + reach * 0.16);
        float beam = exp(-lobe * lobe) * saturate(reach * 0.5) / (1.0 + reach * reach * 0.0032) * saturate(1.0 - far / 4900.0);
        beam *= exp(-max(rise - 1.0, 0.0) * 0.9);
        sum += float3(0.95, 0.92, 0.80) * beam * 0.55 * saturate(0.35 - dot(n, f) * 0.65);
        // Tail lights, and the flames under boost.
        float3 t = d + f * 2.6;
        float back = dot(t, t);
        sum += (float3(1.0, 0.03, 0.02) * _ApexCarWay[i].w * 0.5 + float3(0.25, 0.5, 1.0) * _ApexCar[i].w * 1.1) / (1.0 + back * 0.55) * step(ahead, 1.0);
        // Underneath.
        float2 out2 = max(float2(wide - 0.75, abs(ahead) - 2.0), 0.0);
        float near = dot(out2, out2), height = max(_ApexCarGlow[i].w, 0.0);
        sum += _ApexCarGlow[i].rgb * exp(-near * 1.1 - height * 0.8) * saturate(1.2 - rise) * 0.75;
        under *= 1.0 - 0.86 * exp(-near * 3.5) * saturate(1.0 - height * 0.7) * step(rise, 0.6);
    }
    return sum;
}

float3 ApexFlashes(float3 p, float3 n)
{
    float3 sum = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float3 d = _ApexFlash[i].xyz - p;
        float far = dot(d, d), fade = saturate(1.0 - far / max(_ApexFlash[i].w * _ApexFlash[i].w, 0.01));
        sum += _ApexFlashColor[i].rgb * fade * fade * saturate(dot(n, d) / sqrt(far + 0.01) * 0.6 + 0.4);
    }
    return sum;
}

/// Metres along the road to the nearest pair of street lamps.
float ApexToLamp(float s)
{
    float gap = s - ApexLampFirst;
    return gap - floor(gap / ApexLampGap + 0.5) * ApexLampGap;
}

/// Light from the nearest street lamps for something at (x across, y up, s along), and from the tubes on the tunnel's ceiling.
/// Axes of n: x right, y up, z forward. half: half the width of the road. cover: 1 in the tunnel.
float3 ApexLamps(float3 at, float3 n, float reach, float cover)
{
    float gap = ApexToLamp(at.z);
    float3 sum = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float3 d = float3((i == 0 ? 0.5 - reach : reach - 0.5) - at.x, ApexLampHigh - at.y, -gap);
        float far = dot(d, d);
        d *= rsqrt(far);
        sum += saturate(dot(n, d)) * saturate(d.y) * 26.0 / (far + 5.0);
    }
    float ring = abs(frac(at.z / 14.0) - 0.5) * 2.0;
    return lerp(ApexLampLight * sum, float3(0.45, 0.72, 1.0) * (0.10 + 0.42 * ring * ring) * (n.y * 0.4 + 0.6), cover);
}

/// The same lights mirrored in something shiny. r: where it looks, in the road's axes. The rougher, the longer the streaks.
float3 ApexLampGloss(float3 at, float3 r, float rough, float reach, float cover)
{
    if (r.y < 0.01) return 0.0;
    float t = (lerp(ApexLampHigh, 6.0, cover) - at.y) / r.y;
    float2 hit = float2(at.x + r.x * t, at.z + r.z * t);
    float wide = 0.5 + rough * t * 0.16, deep = 0.22 + rough * t * (0.35 + 0.8 * (1.0 - r.y));
    float dx = (abs(hit.x) - reach + 0.5) / wide, dz = ApexToLamp(hit.y) / deep;
    float3 lamps = ApexLampLight * exp(-dx * dx - dz * dz) * 1.6 / (wide * deep + 0.06);
    float ring = (abs(frac(hit.y / 14.0) - 0.5) * 14.0 - 7.0) / deep;
    float3 tubes = float3(0.55, 0.85, 1.0) * exp(-ring * ring) * 1.6 / (deep + 0.2);
    return min(lerp(lamps, tubes, cover), 14.0);
}

/// The neon along both barriers mirrored in something shiny, `left` and `right` metres away from them.
float3 ApexNeonGloss(float left, float right, float y, float3 r, float rough)
{
    float t = (r.x > 0.0 ? right : left) / max(abs(r.x), 0.02), h = y + r.y * t - 1.08, soft = 0.09 + rough * t * 0.22;
    float glow = exp(-h * h / (soft * soft)) * 0.24 / (soft + 0.03) * saturate(1.0 - t / 140.0);
    return (r.x > 0.0 ? ApexPink : ApexCyan) * min(glow, 2.2);
}

/// The neon's light on things close to the barriers.
float3 ApexNeon(float left, float right, float y)
{
    float2 d = float2(left, right) + 0.42;
    d = d * d + (y - 1.08) * (y - 1.08);
    return ApexCyan * 0.75 / (d.x + 0.55) + ApexPink * 0.75 / (d.y + 0.55);
}

/// What a surface sends towards the eye. v: towards the eye, shadow: 1 = in the sun, extra: light from lamps and cars.
float3 ApexLight(ApexMatter m, float3 v, float shadow, float3 extra)
{
    float3 n = m.normal;
    float nv = max(dot(n, v), 0.02), nl = saturate(dot(n, ApexSunDir));
    float3 f0 = lerp(0.04, m.albedo, m.metal), body = m.albedo * (1.0 - m.metal);
    float up = n.y * 0.5 + 0.5, towards = saturate(dot(n, ApexSunDir) * 0.5 + 0.5);
    float3 sky = lerp(float3(0.050, 0.036, 0.070), lerp(float3(0.13, 0.085, 0.21), float3(0.42, 0.17, 0.15), towards * towards), up) * m.open;
    float3 light = body * (sky + extra + ApexSun * shadow * nl);
    light += ApexSun * shadow * nl * f0 * ApexGloss(n, v, ApexSunDir, m.rough);
    float3 r = reflect(-v, n);
    float3 edge = f0 + (max(1.0 - m.rough, f0) - f0) * pow(1.0 - nv, 5.0);
    light += (ApexAround(normalize(lerp(r, n, m.rough * m.rough * 0.7)), m.rough) * m.open + extra * 0.25) * edge * lerp(0.4, 1.0, 1.0 - m.rough);
    return light + m.glow;
}

#endif
