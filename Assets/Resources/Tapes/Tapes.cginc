// What all shaders of Run It Back share: an afternoon in October, painted with few colours. Everything here is in the colours of the
// screen, not in amounts of light: the last step (TapeDeck.shader) puts that right for whatever the game counts in.
#ifndef TAPES_INCLUDED
#define TAPES_INCLUDED
#include "UnityCG.cginc"

// x: how many dots of the screen one of ours is wide, y: seconds, z: how far away the haze is, w: 0
float4 _TapeNow;

static const float3 TapeSun = float3(-0.620, 0.620, -0.480); // where it is: as TapesLook.Sun

/// 0 to 1, spread evenly over four by four of our dots.
float Spread(float2 pixel)
{
    int2 p = int2(floor(pixel / max(_TapeNow.x, 1.0))) & 3;
    float4 rows[4] = { float4(0, 8, 2, 10), float4(12, 4, 14, 6), float4(3, 11, 1, 9), float4(15, 7, 13, 5) };
    return (rows[p.y][p.x] + 0.5) / 16.0;
}

float TapeHash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float TapeNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(TapeHash(i), TapeHash(i + float2(1, 0)), f.x), lerp(TapeHash(i + float2(0, 1)), TapeHash(i + float2(1, 1)), f.x), f.y);
}

/// The colour of the haze, looking that way: warm towards the sun.
float3 TapeHaze(float3 way)
{
    float s = saturate(dot(normalize(way * float3(1, 0, 1) + 1e-4), normalize(TapeSun * float3(1, 0, 1))) * 0.5 + 0.5);
    return lerp(float3(0.80, 0.66, 0.74), float3(1.0, 0.76, 0.50), s * s);
}

/// Light and shade in three steps, with a row of dots between them. The shade is violet, not black.
float3 TapeLit(float3 paint, float3 n, float3 at, float shadow, float2 pixel)
{
    float lit = saturate(dot(n, TapeSun) * 1.25) * shadow, dots = (Spread(pixel) - 0.5) * 0.16;
    float a = step(0.22, lit + dots), b = step(0.62, lit + dots);
    float3 dark = lerp(float3(0.44, 0.38, 0.62), float3(0.56, 0.54, 0.80), saturate(n.y * 0.5 + 0.5)); // from below it's darker
    float3 c = paint * lerp(lerp(dark, float3(0.88, 0.76, 0.74), a), float3(1.10, 0.99, 0.84), b);
    float3 way = at - _WorldSpaceCameraPos;
    float far = saturate((length(way) - 30.0) / max(_TapeNow.z, 1.0));
    far = floor(far * 7.0 + Spread(pixel)) / 7.0; // in steps, too
    return lerp(c, TapeHaze(way), far * 0.85);
}
#endif
