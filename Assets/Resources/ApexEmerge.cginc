// Before a race the circuit is built in front of everyone's eyes (see RaceIntro.cs): the road is laid lengthwise from one place, and
// the world follows from there. This is what a thing looks like that is only partly there yet. Without APEX_INTRO none of it exists.
#ifndef APEX_EMERGE_INCLUDED
#define APEX_EMERGE_INCLUDED

#ifdef APEX_INTRO

sampler2D_float _ApexWay;   // r: metres along the road from where it begins, g: metres off its edge
sampler2D_float _ApexReach; // r: when the world gets to a place, in the same metres
float4 _ApexWayBox, _ApexReachBox; // xy: a corner of what the picture covers, zw: 1 / its size
float2 _ApexWaySize;        // how many pixels wide each of them is
float4 _ApexLaid;           // x: how much of the road is laid, y: how much was a moment ago, z: how low the lowest of it is, w: how much haze there is
float4 _ApexGrown;          // x: how far the world is, y: how far it was a moment ago, z: the light where the road begins, w: the time
float4 _ApexDawn;           // x: how much of the sky is there, y: how far a ring of light has gone, z: how bright it is
float4 _ApexOrigin;         // xyz: where the road begins
float4 _ApexHue, _ApexHue2; // rgb: the neon along both barriers, as screen colours

// Of the thing that is drawn.
float _ApexPart;            // 0: this is none of its business, 1: the road, 2: the world, 3: a car that comes out of a portal
float4 _ApexCut, _ApexCutHue; // the portal's plane, the car's neon and how much of it there is

/// Light is added on the screen here, as it is meant to look like a drawing.
float3 ApexShown(float3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
    #endif
}

float ApexDice(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yxz + 33.33);
    return frac((p.x + p.y) * p.z);
}

/// How far along the road a place is, and how far off it. Smooth, except where the road comes round to where it began.
float2 ApexAlong(float2 p)
{
    float2 at = saturate((p - _ApexWayBox.xy) * _ApexWayBox.zw) * _ApexWaySize.x - 0.5, c = floor(at), f = at - c;
    float2 one = tex2Dlod(_ApexWay, float4((floor(at + 0.5) + 0.5) / _ApexWaySize.x, 0.0, 0.0)).rg, sum = 0.0;
    float all = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 o = float2(i & 1, i >> 1), v = tex2Dlod(_ApexWay, float4((c + o + 0.5) / _ApexWaySize.x, 0.0, 0.0)).rg;
        float same = step(abs(v.x - one.x), 12.0) * step(abs(v.y - one.y), 12.0);
        float w = lerp(1.0 - f.x, f.x, o.x) * lerp(1.0 - f.y, f.y, o.y) * same;
        sum += v * w;
        all += w;
    }
    return all > 0.001 ? sum / all : one;
}

float ApexWhen(float2 p)
{
    float2 at = saturate((p - _ApexReachBox.xy) * _ApexReachBox.zw) * _ApexWaySize.y - 0.5, c = floor(at), f = at - c;
    float4 v;
    v.x = tex2Dlod(_ApexReach, float4((c + 0.5) / _ApexWaySize.y, 0.0, 0.0)).r;
    v.y = tex2Dlod(_ApexReach, float4((c + float2(1.5, 0.5)) / _ApexWaySize.y, 0.0, 0.0)).r;
    v.z = tex2Dlod(_ApexReach, float4((c + float2(0.5, 1.5)) / _ApexWaySize.y, 0.0, 0.0)).r;
    v.w = tex2Dlod(_ApexReach, float4((c + 1.5) / _ApexWaySize.y, 0.0, 0.0)).r;
    return lerp(lerp(v.x, v.y, f.x), lerp(v.z, v.w, f.x), f.y);
}

float ApexSetting() { return max(_ApexLaid.x - _ApexLaid.y, 14.0); }
float ApexGrownAt(float2 p) { return (_ApexGrown.x - ApexWhen(p)) / max(_ApexGrown.x - _ApexGrown.y, 60.0); }

/// The road swings up into its place from below, and what stands in the world rises out of the ground.
float3 ApexLift(float3 p)
{
    if (_ApexPart < 0.5 || _ApexPart > 2.5) return p;
    float2 way = float2(0.0, 999.0);
    if (_ApexPart < 1.5) way = ApexAlong(p.xz);
    float down = 0.0;
    if (way.y < 4.5)
    {
        float k = (_ApexLaid.x - way.x) / 26.0, left = 1.0 - saturate(k);
        down = k < -2.0 ? 0.0 : 5.0 * left * left * left;
    }
    else
    {
        float k = ApexGrownAt(p.xz), back = saturate(k / 1.6) - 1.0;
        down = k < -1.0 ? 0.0 : max(p.y - _ApexLaid.z, 0.0) * -(back * back * back * 2.2 + back * back * 1.2);
    }
    return float3(p.x, p.y - down, p.z);
}

/// How a pixel comes to be: c is what it will be in the end. light: it adds to what is behind it. Throws away what isn't there yet.
float4 ApexEmerge(float4 c, float3 p, bool light)
{
    float3 fw = max(fwidth(p), 1e-5);
    float2 way = float2(0.0, 999.0);
    if (_ApexPart > 0.5 && _ApexPart < 1.5) way = ApexAlong(p.xz);
    float across = max(fwidth(way.x), 0.02), away = length(p - _WorldSpaceCameraPos);
    if (_ApexPart < 0.5) return c;

    if (_ApexPart > 2.5) // a car: nothing of it on the far side of the portal
    {
        float past = dot(p, _ApexCut.xyz) + _ApexCut.w;
        float3 bit = floor(p / 0.14);
        clip(past - 0.45 * ApexDice(bit));
        if (light) return c;
        float g = (exp(-max(past, 0.0) * 1.7) + 0.22 * _ApexCutHue.w * step(0.8, ApexDice(bit + floor(_ApexGrown.w * 24.0)))) * step(0.004, _ApexCutHue.w);
        c.rgb += ApexShown((_ApexCutHue.rgb * 1.4 + 0.25) * min(g, 1.0));
        return c;
    }

    if (way.y < 4.5) // the road: a slab at a time, each there all at once, hot, and its joints alight until it has set
    {
        float slab = 6.0 * exp2(floor(log2(clamp(away * 0.012, 1.0, 16.0)))), from = floor(way.x / slab) * slab, k = (_ApexLaid.x - from) / ApexSetting();
        if (light) { clip(k - 0.5); return c * smoothstep(0.5, 1.4, k); }
        clip(k);
        float left = 1.0 - smoothstep(1.2, 2.6, k), joint = min(way.x - from, from + slab - way.x), seam = 1.0 - smoothstep(0.06 + across * 0.4, 0.06 + across * 1.6, joint);
        float head = exp(-max(_ApexLaid.x - from, 0.0) / slab * 0.9);
        float3 hot = _ApexHue.rgb * (0.30 + 0.5 * ApexDice(floor(p / (slab / 12.0) + 0.371)));
        c.rgb = lerp(c.rgb, ApexShown(hot), exp(-max(k, 0.0) * 3.2) * 0.85 * step(k, 2.6)) + ApexShown(_ApexHue.rgb * (seam * (0.35 + 1.1 * exp(-max(k, 0.0) * 1.5)) * left + head * 0.55));
        return c;
    }

    // The world: lines first, then block after block.
    float k = ApexGrownAt(p.xz);
    if (light) { clip(k - 0.5); return c * smoothstep(0.5, 1.4, k); }
    if (k > 1.9) return c;
    clip(k + 0.7);
    float3 hue = lerp(_ApexHue.rgb, _ApexHue2.rgb, step(0.5, ApexDice(floor(p / 60.0))));
    float size = exp2(floor(log2(clamp(away * 0.022, 0.5, 16.0)))), wide = size * 6.0;
    float3 cell = floor(p / size + 0.371), at = p / wide + 0.113, big = smoothstep(0.04, 0.2, fw / max(fw.x, max(fw.y, fw.z)));
    float3 lines = (1.0 - smoothstep(0.4, 1.6, (0.5 - abs(frac(at) - 0.5)) * wide / fw)) * big;
    float wire = max(lines.x, max(lines.y, lines.z)), old = k - ApexDice(cell) * 0.85, early = smoothstep(-0.7, -0.1, k), left = 1.0 - smoothstep(1.0, 1.9, k);
    float3 glow = hue * wire * (0.9 + 0.9 * early) * left * 0.72;
    clip(old >= 0.0 ? 1.0 : wire * early - 0.25);
    if (old < 0.0) return float4(ApexShown(glow * early), 1.0);
    c.rgb = lerp(c.rgb, ApexShown(hue * (0.35 + 0.8 * ApexDice(cell + 7.0))), exp(-old * 5.0) * left * 0.9) + ApexShown(glow * 0.55 + hue * 0.5 * exp(-old * 22.0) * left);
    return c;
}

/// The same for shadows and depth, where there is only there or not there.
void ApexAbsent(float3 p)
{
    if (_ApexPart < 0.5) return;
    if (_ApexPart > 2.5) { clip(dot(p, _ApexCut.xyz) + _ApexCut.w - 0.45 * ApexDice(floor(p / 0.14))); return; }
    float2 way = float2(0.0, 999.0);
    if (_ApexPart < 1.5) way = ApexAlong(p.xz);
    float away = length(p - _WorldSpaceCameraPos);
    if (way.y < 4.5)
    {
        float slab = 6.0 * exp2(floor(log2(clamp(away * 0.012, 1.0, 16.0))));
        clip(_ApexLaid.x - floor(way.x / slab) * slab);
        return;
    }
    float size = exp2(floor(log2(clamp(away * 0.022, 0.5, 16.0))));
    clip(ApexGrownAt(p.xz) - ApexDice(floor(p / size + 0.371)) * 0.85);
}

/// Nothing yet: dark, with a grid far below, and the sky put in from the horizon up. d: where to, c: what the sky will be there.
float3 ApexNight(float3 c, float3 d)
{
    float up = d.y, k = up < 0.0 ? (_ApexDawn.x - 0.75) * 6.0 : _ApexDawn.x * 1.9 - 0.02 - up * 0.75;
    float t = (_ApexLaid.z - _WorldSpaceCameraPos.y) / min(up, -0.002);
    float2 q = _WorldSpaceCameraPos.xz + d.xz * t, w = max(fwidth(q), 1e-4);
    float2 cell = floor(float2(atan2(d.x, d.z) * 26.0, up * 34.0));
    float h = ApexDice(float3(cell, 3.0)), old = k - h * 0.8;
    float3 none = float3(0.010, 0.013, 0.032) + float3(0.018, 0.030, 0.070) * exp(-abs(up) * 5.0);
    if (up < -0.002)
    {
        float2 a = 1.0 - smoothstep(0.3, 1.5, (0.5 - abs(frac(q / 40.0) - 0.5)) * 40.0 / w), b = 1.0 - smoothstep(0.3, 1.5, (0.5 - abs(frac(q / 8.0) - 0.5)) * 8.0 / w);
        float coarse = max(a.x, a.y), fine = max(b.x, b.y), far = length(q - _ApexOrigin.xz), fade = exp(-t * 0.0016) * (1.0 - smoothstep(6.0, 22.0, max(w.x, w.y)));
        none += _ApexHue.rgb * (coarse * 0.16 + fine * 0.06 * exp(-t * 0.02)) * fade;
        none += _ApexHue.rgb * (coarse * 0.7 + fine * 0.3) * exp(-abs(far - _ApexDawn.y) * 0.03) * _ApexDawn.z * fade;
        none += _ApexHue.rgb * (1.6 * exp(-far * 0.5) + 0.25 * exp(-far * 0.09)) * _ApexGrown.z;
    }
    float there = step(0.0, old);
    return lerp(ApexShown(none), c, there) + ApexShown(lerp(_ApexHue.rgb, _ApexHue2.rgb, step(0.5, h)) * exp(-max(old, 0.0) * 7.0) * there * step(k, 1.8) * 0.30 * step(0.35, ApexDice(float3(cell, 9.0))));
}

#else

#define ApexLift(p) (p)
#define ApexEmerge(c, p, light) (c)
#define ApexAbsent(p)
#define ApexNight(c, d) (c)

#endif
#endif
