// Shared by the shaders of Mixed Signals: daylight from high windows in a sorting hall, on enamel. All sums are in linear light,
// whichever way the project is set. One Unity light only casts the shadows; everything else is worked out here.
#ifndef BELT_INCLUDED
#define BELT_INCLUDED
#include "UnityCG.cginc"

float4 _BeltClock;            // time, how much of the lamps is left (they go down for the end), 0, 0
float4 _BeltSpot;             // where the lamp points once the boxes are opened: x and z, how wide, how bright

static const float STATION = 3.15; // as in Place in Sim/Rules.cs

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, such as a vertex colour, which Unity never converts.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c = c / (1 + max(c.r, max(c.g, c.b)) * 0.12);
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The hall in direction r: a warm floor, cream walls, and a row of tall windows high up. The rougher, the blurrier.
half3 Hall(half3 r, half rough)
{
    half3 c = lerp(half3(0.20, 0.13, 0.09), half3(0.62, 0.55, 0.44), smoothstep(-0.5 - rough, 0.3 + rough, r.y));
    half soft = 0.04 + rough * 0.7;
    half high = smoothstep(0.42 - soft, 0.42 + soft, r.y) * smoothstep(0.90 + soft, 0.90 - soft, r.y);
    half bars = abs(frac(atan2(r.x, r.z) * 1.2732) - 0.5) * 2;
    half pane = smoothstep(0.80 + soft, 0.80 - soft, bars);
    return c + half3(1.0, 0.95, 0.84) * high * lerp(pane, 0.7, saturate(rough * 1.6)) * lerp(2.6, 0.8, rough);
}

struct Stuff { half3 paint; half smooth, metal, open; };

half3 Lit(Stuff s, float3 p, half3 n, half3 v, half shade)
{
    half rough = 1 - s.smooth, facing = saturate(dot(n, v)), open = s.open, up = n.y * 0.5 + 0.5;
    half3 spec = lerp(half3(0.04, 0.04, 0.04), s.paint, s.metal), diff = s.paint * (1 - s.metal);
    half3 key = normalize(half3(-0.45, 1.0, -0.35));
    half day = _BeltClock.y;
    // Lamp light once the day has gone
    float2 to = float2(p.x - (p.x < 0 ? -STATION : STATION), p.z) - _BeltSpot.xy; // one over each station
    half spot = _BeltSpot.w * smoothstep(_BeltSpot.z, _BeltSpot.z * 0.45, length(to));

    half3 light = half3(1.0, 0.92, 0.78) * 1.15 * saturate(dot(n, key) * 0.85 + 0.15) * shade * (day + spot);
    light += lerp(half3(0.20, 0.13, 0.10), half3(0.36, 0.42, 0.50), up) * open * lerp(0.32, 1, day);
    half3 c = diff * light;
    half3 tint = lerp(spec, max(spec, s.smooth.xxx), pow(1 - facing, 5) * (1 - rough * 0.85));
    c += tint * Hall(reflect(-v, n), rough) * lerp(open, 1, 0.1) * lerp(0.5, 1, shade) * lerp(0.35, 1, day);
    half3 h = normalize(key + v);
    c += tint * pow(saturate(dot(n, h)), 10 + 500 * s.smooth * s.smooth * s.smooth) * (0.3 + 4 * s.smooth * s.smooth) * shade * open * day;
    return c;
}
#endif
