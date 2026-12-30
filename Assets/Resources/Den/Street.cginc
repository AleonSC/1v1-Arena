// The street outside the house: what its light is like, and what things there are made of. Everything in Street.fbx (Art/Den/street.py) and the sky behind it, Outside.png (Art/Den/outside.py).
// It's summer, just after sunset. There are no Unity lights: the sky, the lamps, the lights over the doors and the cars' headlights are all worked out here.
// All sums are in linear light, and so is what comes out: the street's camera draws to a picture of its own that Den.cginc looks at (DenStreet.cs).
#ifndef STREET_INCLUDED
#define STREET_INCLUDED
#include "UnityCG.cginc"

float4 _StreetLamps[16];  // where the nearest street lamps hang, and how bright each one is
float4 _StreetCars[8];    // the nearest cars: where, and which way they face
float4 _StreetSizes[8];   // half how wide and how long each is, how bright its headlights are, and whether it's there
float4 _StreetFolk[10];   // the nearest people: where they stand, and how wide their shade is

static const float4 ROUND = float4(-180, 180, -10, 62); // what Outside.png covers, in degrees: directions clockwise from +z, and heights. The same as in Art/Den/outside.py
static const float3 SUNSET = float3(-0.0697, 0.05, 0.9963); // where the sun went down
static const half3 SODIUM = half3(1, 0.434, 0.133), BULB = half3(1, 0.56, 0.21);
static const float FAR = 900; // how far you'd see in this air

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// What's too bright gets paler instead of flat, as in the picture behind it.
half3 Calm(half3 c) { return min(c, 0.5) + 0.5 * (1 - exp(-max(c - 0.5, 0) / 0.5)); }

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

// Roughly what the sky looks like that way: for the haze, and for whatever mirrors it.
half3 Heaven(float3 way)
{
    half near = saturate(dot(normalize(way.xz + 1e-4), SUNSET.xz) * 0.5 + 0.5);
    near *= near * near;
    half low = saturate(1 - way.y * 2.2);
    return lerp(lerp(half3(0.012, 0.018, 0.080), half3(0.080, 0.030, 0.110), near), lerp(half3(0.13, 0.085, 0.24), half3(0.86, 0.30, 0.15), near), low * low);
}

half3 Haze(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    half near = saturate(dot(way.xz, SUNSET.xz) * 0.5 + 0.5);
    return lerp(c, lerp(half3(0.055, 0.045, 0.14), half3(0.50, 0.20, 0.13), near * near * near), 1 - exp(-far / FAR));
}
#endif
