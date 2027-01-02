// The light on the bridge, for its two shaders: three lamps, the night, and what shines out of a full case. No Unity lights.
// All sums are in linear light, whichever way the project is set.
#ifndef BRIDGE_INCLUDED
#define BRIDGE_INCLUDED
#include "UnityCG.cginc"

#define BALLS 16
float4 _BridgeBalls[BALLS]; // what throws a shadow: everyone in balls, and the two cases. Set by BridgeView.cs
float4 _BridgeGold[2];      // an open case with gold in it: where, and how strongly it shines
float4 _BridgeNow;          // the clock, and how bright the lamps are

static const float3 LAMPS[3] = { float3(0, 2.25, 1.40), float3(-4.6, 2.25, 1.40), float3(4.6, 2.25, 1.40) }; // as in Art/TheHandoff/bridge.py
static const half3 WARM = half3(1.0, 0.60, 0.27), GOLD = half3(1.0, 0.56, 0.12), HAZE = half3(0.040, 0.076, 0.104);

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A vertex colour, which Unity never converts.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c /= 1 + max(c.r, max(c.g, c.b)) * 0.10; // softens what would burn out
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The same for what's drawn over the picture so far: c is added, and covers a of it. That's right as it is in linear colour. In gamma the picture
// holds roots, and light added to a root counts for many times too much: the night turned white. So this finds the pair that comes out
// as it should over what's usually behind the fog, and close to it over anything darker or brighter.
half4 Over(half3 c, half a)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    c /= 1 + max(c.r, max(c.g, c.b)) * 0.10;
    const half3 usual = 0.035, bright = 0.20;
    half3 was = LinearToGammaSpace(usual), now = LinearToGammaSpace(c + (1 - a) * usual);
    half left = saturate(dot(LinearToGammaSpace(c + (1 - a) * bright) - now, 0.3333) / (LinearToGammaSpace(bright).r - was.r));
    return half4(max(now - left * was, 0), 1 - left);
    #else
    return Out(c, a);
    #endif
}

// How much gets past everyone on the way from a spot in some direction. soft: how fast a shadow's edge blurs.
half Past(float3 p, float3 way, float most, float soft)
{
    half open = 1;
    for (int i = 0; i < BALLS; i++)
    {
        float3 to = _BridgeBalls[i].xyz - p;
        float along = clamp(dot(to, way), 0, most), r = _BridgeBalls[i].w, off = length(to - way * along);
        open *= lerp(1, smoothstep(r * 0.55, r * 1.15 + along * soft, off), step(0.001, r));
    }
    return open;
}

// How much a light hangs in the fog between two spots along a line of sight: the sum of 1 / distance squared.
float Hang(float3 eye, float3 way, float3 lamp, float from, float to)
{
    float3 off = lamp - eye;
    float near = dot(off, way), miss = sqrt(max(dot(off, off) - near * near, 0) + 0.0012);
    return (atan((to - near) / miss) - atan((from - near) / miss)) / miss;
}

half3 Lamps(float3 p, half3 n, half wrap)
{
    half3 sum = 0;
    for (int i = 0; i < 3; i++)
    {
        float3 to = LAMPS[i] - p;
        float far = length(to);
        to /= far;
        half facing = saturate((dot(n, to) + wrap) / (1 + wrap));
        sum += WARM * facing / (0.35 + far * far) * (i == 0 ? Past(p, to, far, 0.10) : 1);
    }
    return sum * _BridgeNow.y;
}

// It shines up and out of the case, and hardly on the ground.
half3 Golden(float3 p, half3 n)
{
    half3 sum = 0;
    for (int i = 0; i < 2; i++)
    {
        float3 to = _BridgeGold[i].xyz - p;
        float far = length(to);
        to /= max(far, 0.01);
        sum += GOLD * (_BridgeGold[i].w * saturate(dot(n, to) * 0.7 + 0.3) * (0.25 + 0.75 * smoothstep(-0.2, 0.5, -to.y)) / (0.12 + far * far));
    }
    return sum;
}
#endif
