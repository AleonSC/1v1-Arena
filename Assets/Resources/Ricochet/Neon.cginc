// Shared by Ricochet's shaders: the court and its lines, what lies outside the glass, the light of the balls and what has just been
// hit. No Unity lights: NeonLook.cs sets it all. All sums here are in linear light.
#ifndef NEON_INCLUDED
#define NEON_INCLUDED
#include "UnityCG.cginc"

#define BALLS 5
#define HITS 12
float4 _NeonClock;             // the time; how loud the crowd is; lightning; how far the last rush is on
float4 _NeonRed, _NeonBlue;    // the two halves, as picked
float4 _NeonBalls[BALLS];      // where, and how brightly it burns
float4 _NeonBallColor[BALLS];
float4 _NeonHits[HITS];        // where something met the glass, and how long ago
float4 _NeonHitColor[HITS];    // colour, and how hard
float4 _NeonFolk[2];           // where the two of them are, and how much light their suits still give

static const float3 COURT = float3(4.2, 4.6, 8.0); // Rules.HalfWide, High, HalfLong

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, which Unity never converts: vertex colours, vectors, textures that are imported as plain numbers.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c = min(c, 8);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + float2(0.071, 0.113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Heaps(float2 p) { return Noise(p) * 0.52 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.19; }

// Player 1's half is theirs, and so is player 2's; between them it is white.
half3 Side(float z)
{
    half3 c = z < 0 ? Pick(_NeonRed.rgb) : Pick(_NeonBlue.rgb);
    return lerp(half3(0.75, 0.9, 1), c, saturate(abs(z) * 1.6));
}

// A thin line: d is how far it is off, w half its width, soft how many metres a pixel is there.
half Thin(float d, float w, float soft) { return saturate((w - abs(d)) / soft + 0.5) * saturate(w * 2 / soft); }

// Honeycomb with cells one unit wide. xy: from the middle of the cell, zw: where that is.
float4 Comb(float2 p)
{
    const float2 s = float2(1, 1.7320508);
    float2 a = (floor(p / s) + 0.5) * s, b = (floor((p - s * 0.5) / s) + 1) * s;
    return dot(p - a, p - a) < dot(p - b, p - b) ? float4(p - a, a) : float4(p - b, b);
}
float Rim(float2 q) { q = abs(q); return 0.5 - max(dot(q, float2(0.5, 0.8660254)), q.x); }

// ---------------------------------------------------------------- outside

// Stands all round, the city's light behind them, clouds above and a pit below. The court hangs in the middle of it.
half3 Outside(float3 p, float3 way)
{
    const float wide = 19, slope = 1.45;
    float t = _NeonClock.x, reach = wide + slope * p.y;
    float a = dot(way.xz, way.xz) - slope * slope * way.y * way.y, b = dot(p.xz, way.xz) - slope * way.y * reach, c = dot(p.xz, p.xz) - reach * reach, d = b * b - a * c;
    float far = (-b + sqrt(max(d, 0))) / (abs(a) < 1e-5 ? 1e-5 : a);
    float3 at = p + way * far;
    float round = atan2(at.x, at.z);
    half3 side = lerp(Pick(_NeonRed.rgb), Pick(_NeonBlue.rgb), smoothstep(-6, 6, at.z));
    half3 sum;
    if (d < 0 || far < 0 || at.y > 12.6)
    {
        // The sky: clouds that the arena lights from below
        float up = max(way.y, 0.02);
        float2 q = way.xz / (up + 0.12);
        float cloud = Heaps(q * 1.3 + float2(t * 0.013, 0.7)), more = Heaps(q * 3.1 - float2(t * 0.021, 3.1));
        half thick = smoothstep(0.34, 0.78, cloud * 0.72 + more * 0.28);
        half low = exp(-up * 3.2);
        half3 glow = lerp(half3(0.030, 0.085, 0.120), side * 0.16, 0.45);
        sum = half3(0.0025, 0.0055, 0.010) + glow * low * 0.75 + half3(0.012, 0.030, 0.046) * thick * (0.35 + low);
        sum += half3(0.45, 0.65, 0.9) * _NeonClock.z * smoothstep(0.35, 0.9, more) * thick * smoothstep(0.75, 0, abs(frac(atan2(way.x, way.z) * 0.159 + floor(t * 0.37) * 0.31) - 0.5) * 2 - 0.1);
        // Beams that stand up from the rim, and lean a little
        float turn = atan2(way.x, way.z) * 1.2732395, one = abs(frac(turn + 0.05 * sin(t * 0.17 + floor(turn) * 2.1) * way.y) - 0.5);
        sum += lerp(half3(0.4, 0.75, 1), side, 0.5) * (exp(-one * one * 2600) * 0.16 + exp(-one * one * 160) * 0.03) * smoothstep(0.85, 0.1, way.y);
        // Towers of the city look over the edge
        float cell = floor(turn * 14), high = 0.505 + 0.10 * Hash(float2(cell, 3)) * step(0.35, Hash(float2(cell, 9))) + 0.10 * step(0.94, Hash(float2(cell, 5)));
        float in_ = frac(turn * 14), lit = step(0.72, Hash(floor(float2(turn * 14 * 5, way.y * 130)) + 0.5));
        half tower = smoothstep(high, high - 0.004, way.y) * step(0.06, in_);
        sum = lerp(sum, half3(0.004, 0.010, 0.016) + side * 0.10 * lit * step(0.2, frac(in_ * 5)) * step(0.3, frac(way.y * 130)) + half3(0.3, 0.7, 0.9) * 0.25 * smoothstep(0.006, 0, abs(way.y - high + 0.004)), tower);
        return sum;
    }
    float pixel = max(far, 6) * 0.0022;
    // Light runs along the edge of every tier, and up the stairs
    float tier = frac((at.y + 2.2) / 5.0) * 5.0, along = round * 26, stairs = abs(frac(along / 10.21 + 0.5) - 0.5) * 10.21;
    half ledge = Thin(tier - 0.16, 0.055, pixel) + 0.22 * exp(-abs(tier - 0.16) * 3.2);
    half seats = smoothstep(0.55, 0.75, tier) * smoothstep(0.45, 0.6, stairs) * step(-2.2, at.y);
    // People: heads and shoulders, darker than what is behind them; some wave a light
    float2 grid = float2(along / 0.62, at.y / 0.78); grid.x += 0.5 * fmod(floor(grid.y) + 60, 2);
    float2 who = floor(grid), q = frac(grid) - float2(0.5, 0);
    float seed = Hash(who + 0.5), hop = max(0, sin(t * (5 + seed * 5) + seed * 40)) * _NeonClock.y * 0.16;
    q += float2((seed - 0.5) * 0.25, -hop);
    half body = max(smoothstep(0.17, 0.12, length(q - float2(0, 0.62))), smoothstep(0.36, 0.28, length((q - float2(0, 0.12)) * float2(1, 0.85))));
    half stick = step(0.87 - 0.22 * _NeonClock.y, Hash(who + 7.7)) * smoothstep(0.13, 0.02, length(q - float2(0.24 + 0.08 * sin(t * 6 + seed * 30) * _NeonClock.y, 0.68)));
    half fade = smoothstep(13, 0, at.y);
    sum = side * (0.014 + 0.022 * fade) * (1 - 0.72 * body) * seats + side * 0.012;
    sum += (side + 0.10) * stick * seats * (1.0 + 1.6 * _NeonClock.y);
    sum += side * ledge * (0.30 + 0.35 * _NeonClock.y) + lerp(side, 1, 0.3) * Thin(stairs, 0.05, pixel) * 0.35 * step(-2.2, at.y);
    if (at.y < -2.2)
    {
        // Down into the pit
        half deep = exp((at.y + 2.2) * 0.16);
        half ribs = Thin(abs(frac(along / 2.55 + 0.5) - 0.5) * 2.55, 0.035, pixel), rings = Thin(abs(frac(at.y / 2.5) - 0.5) * 2.5, 0.03, pixel);
        sum = side * (ribs * 0.35 + rings * 0.22) * deep + lerp(side, half3(0.2, 0.6, 0.9), 0.5) * (1 - deep) * 0.05;
    }
    return sum * lerp(0.8, 0.4, saturate(far / 70));
}

// ---------------------------------------------------------------- light

// What the balls and the suits throw on something.
half3 Lamps(float3 p, float3 n)
{
    half3 sum = 0;
    int k;
    for (k = 0; k < BALLS; k++)
    {
        float3 to = _NeonBalls[k].xyz - p;
        float far2 = dot(to, to);
        sum += Pick(_NeonBallColor[k].rgb) * (_NeonBalls[k].w * saturate(dot(n, to) / sqrt(far2 + 0.01) * 0.75 + 0.25) / (0.35 + far2 * 1.3));
    }
    return sum;
}

// What shows in something smooth: the lights of the court near by, and all that is outside, blurred down to a few bands.
half3 Glance(float3 p, float3 way)
{
    float3 room = (float3(way.x < 0 ? -COURT.x : COURT.x, way.y < 0 ? 0 : COURT.y, way.z < 0 ? -COURT.z : COURT.z) - p) / (abs(way) < 1e-4 ? 1e-4 : way);
    float far = min(room.x, min(room.y, room.z));
    float3 at = p + way * far;
    half3 side = Side(at.z);
    // The lamps along the edges of the box
    float3 off = COURT - float3(abs(at.x), abs(at.y - COURT.y * 0.5) + COURT.y * 0.5, abs(at.z));
    float near = off.x < off.y ? (off.x < off.z ? min(off.y, off.z) : min(off.x, off.y)) : (off.y < off.z ? min(off.x, off.z) : min(off.x, off.y));
    half3 sum = side * exp(-near * near * 9) * 1.1 + side * 0.035;
    float2 tile = abs(frac(at.xz) - 0.5);
    if (way.y < 0 && room.y <= far + 1e-3) sum += side * smoothstep(0.44, 0.5, max(tile.x, tile.y)) * 0.35;
    else sum += lerp(side, half3(0.5, 0.8, 1), 0.4) * 0.16 * smoothstep(0.32, 0.0, abs(way.y - 0.10));
    for (int k = 0; k < BALLS; k++) { float3 to = normalize(_NeonBalls[k].xyz - p); sum += Pick(_NeonBallColor[k].rgb) * _NeonBalls[k].w * pow(saturate(dot(way, to)), 60) * 2.2; }
    return sum;
}

// Waves that run over the glass from wherever it has been hit. d2 is measured straight through the air, so they go round corners.
half3 Waves(float3 p, float3 cell, half edge)
{
    half3 sum = 0;
    for (int k = 0; k < HITS; k++)
    {
        float age = _NeonHits[k].w;
        if (age > 1.6) continue;
        float far = distance(cell, _NeonHits[k].xyz), near = distance(p, _NeonHits[k].xyz), run = age * 8.5;
        half ring = exp(-(far - run) * (far - run) * 5.5) * exp(-age * 2.4) * smoothstep(0, 0.35, run);
        half wake = exp(-max(0, run - far) * 1.6) * step(far, run) * exp(-age * 3.2) * 0.35;
        half spot = exp(-near * near * 14) * exp(-age * 7) * 3.2;
        sum += Pick(_NeonHitColor[k].rgb) * _NeonHitColor[k].w * ((ring * (0.35 + 1.5 * edge) + wake * (0.08 + edge)) + spot);
    }
    return sum;
}
#endif
