// Shared by Tightrope's shaders: the morning sun, the sky, the mist in the gorge, and how the rope hangs. No Unity lights:
// WireLook.cs hands over the few numbers below. All sums here are in linear light.
#ifndef WIRE_INCLUDED
#define WIRE_INCLUDED
#include "UnityCG.cginc"

float4 _WireSun;    // which way the sun is, and the time
float4 _WireLoad;   // where each of the two stands along the rope (z), and how far it gives there: z, y, z, y
float4 _WireSway;   // how far it has swung aside there, twice; half the rope's length; the wind
float4 _WireRiver;  // how high the river is

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

half4 Out(half3 c, half a)
{
    c = min(c, 8);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float3 p)
{
    p = frac(p * float3(0.1031, 0.1130, 0.0973) + 0.07);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float Rough(float3 p) { return Noise(p) * 0.52 + Noise(p * 2.07 + 5.3) * 0.28 + Noise(p * 4.19 + 1.7) * 0.2; }

// Without clouds: what the mist and the water take their colour from. Honey round the sun, jade away from it.
half3 Morning(float3 way)
{
    float up = max(way.y, 0), sun = saturate(dot(normalize(float3(way.x, 0.03, way.z)), normalize(float3(_WireSun.x, 0.03, _WireSun.z))) * 0.5 + 0.5);
    half3 low = lerp(half3(0.50, 0.66, 0.70), half3(1.12, 0.90, 0.66), pow(sun, 2.2));
    half3 mid = lerp(half3(0.26, 0.47, 0.60), half3(0.66, 0.66, 0.60), pow(sun, 3));
    half3 top = half3(0.075, 0.21, 0.40);
    half3 c = lerp(low, mid, smoothstep(0.0, 0.32, up));
    c = lerp(c, top, smoothstep(0.18, 0.95, up));
    float close = saturate(dot(way, _WireSun.xyz));
    return c + half3(1.0, 0.72, 0.42) * (pow(close, 6) * 0.10 + pow(close, 40) * 0.22);
}

static const half3 SUNLIGHT = half3(1.95, 1.58, 1.14);

// Light from everywhere: blue from above, warm and green from below.
half3 Around(half3 n) { return lerp(half3(0.23, 0.25, 0.19), half3(0.40, 0.50, 0.62), n.y * 0.5 + 0.5); }

// Thin air far off, and mist that lies in the gorge: thickest on the river.
half3 Mist(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    const float deep = 8.5;
    float a = max(_WorldSpaceCameraPos.y - _WireRiver.x, 0) / deep, b = max(p.y - _WireRiver.x, 0) / deep, d = b - a;
    float lying = abs(d) < 0.01 ? exp(-a) : (exp(-a) - exp(-b)) / d;
    half thick = 1 - exp(-far * (0.0056 + 0.040 * lying));
    half3 to = Morning(float3(way.x, abs(way.y) * 0.35 + 0.02, way.z));
    return lerp(c, to, thick);
}

// ---------------------------------------------------------------- the rope. WireRope.At in the game says the same.

float Tent(float z, float at)
{
    float h = _WireSway.z, up = (z + h) / max(at + h, 0.01), down = (h - z) / max(h - at, 0.01);
    float k = 0.03, t = saturate(0.5 + 0.5 * (down - up) / k); // rounded where they stand
    return saturate(lerp(down, up, t) - k * t * (1 - t));
}

float3 RopeAt(float z)
{
    float s = saturate(abs(z) / _WireSway.z), a = Tent(z, _WireLoad.x), b = Tent(z, _WireLoad.z);
    float free = 1 - s * s;
    return float3(_WireSway.x * a + _WireSway.y * b + 0.012 * free * sin(_WireSun.w * 2.3 + z * 0.9), -0.10 * free + _WireLoad.y * a + _WireLoad.w * b, z);
}
#endif
