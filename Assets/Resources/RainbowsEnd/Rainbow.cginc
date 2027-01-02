// Shared by the shaders of Rainbow's End: a clear morning after the rain, above the clouds. No Unity lights: one sun behind
// whoever runs, the sky, and the light that comes back up from the clouds (RainLook.cs sets what changes). All sums here
// are in linear light. What the models carry in their vertices: see Art/RainbowsEnd/base.py.
#ifndef RAINBOW_INCLUDED
#define RAINBOW_INCLUDED
#include "UnityCG.cginc"

float4 _RainSun;        // which way the sun is, and the time
float4 _RainBody[4];    // who casts a shadow: soles and height of the two carriers, middle and radius of their sacks
float4 _RainBall[6];    // hammers and acorns near the carriers: middle and radius (0: none)
float4 _RainWind;       // x: how the gust on the ridge blows now, -1 to 1

static const half3 SUNLIGHT = half3(1.95, 1.62, 1.18);
#define SEA -26.0       // how high the clouds are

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
    // Bright parts bend off softly instead of being cut.
    c = max(c, 0);
    half3 over = max(c - 0.72, 0);
    c = min(c, 0.72) + over / (1 + over * 1.15);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + float2(0.071, 0.113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Hash3(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Noise3(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    float a = lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
float Clouds(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.15 + Noise(p * 8.9) * 0.08; }

// The sky without its clouds: what the haze takes its colour from, and gold what it shines with.
half3 Sky(float3 way)
{
    float up = way.y, sun = saturate(dot(normalize(float3(way.x, 0.02, way.z)), normalize(float3(_RainSun.x, 0.02, _RainSun.z))) * 0.5 + 0.5);
    half3 low = lerp(half3(0.45, 0.60, 0.77), half3(0.88, 0.69, 0.50), sun * sun);
    half3 mid = lerp(half3(0.22, 0.44, 0.76), half3(0.42, 0.56, 0.76), sun);
    half3 top = half3(0.055, 0.19, 0.52);
    half3 c = lerp(low, mid, smoothstep(-0.02, 0.30, up));
    c = lerp(c, top, smoothstep(0.18, 0.95, up));
    c = lerp(c, half3(0.48, 0.53, 0.68), smoothstep(0.02, -0.35, up)); // the clouds below
    float close = saturate(dot(way, _RainSun.xyz));
    return c + half3(1.0, 0.74, 0.42) * (pow(close, 8) * 0.16 + pow(close, 90) * 0.5);
}

// Light from everywhere but the sun.
half3 Around(half3 n)
{
    half up = n.y * 0.5 + 0.5;
    return lerp(half3(0.40, 0.37, 0.42), half3(0.33, 0.45, 0.68), up) * 0.98;
}

half3 Haze(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    half thick = 1 - exp(-pow(max(far - 12, 0) * 0.0052, 1.25));
    // Whatever goes down among the clouds disappears in them.
    half deep = saturate((-6 - p.y) / 20);
    c = lerp(c, Sky(float3(way.x, way.y * 0.6 + 0.03, way.z)), thick * 0.92);
    return lerp(c, half3(0.50, 0.54, 0.68), deep * deep * (3 - 2 * deep));
}

// The shadows of the two carriers and their sacks: one the sun casts, and one straight below, which shows where they will come down.
half Shaded(float3 p, half3 n, out half below)
{
    half lit = 1;
    below = 1;
    float3 d = _RainSun.xyz;
    for (int i = 0; i < 2; i++)
    {
        float4 body = _RainBody[i], sack = _RainBody[i + 2];
        float3 to = body.xyz - p;
        if (dot(to.xz, to.xz) > 90) continue;
        // How near the ray to the sun passes to the line up the middle of the body, and to the middle of the sack.
        float3 low = to + float3(0, 0.25, 0);
        float high = body.w - 0.5, b = d.y, k = dot(low, d), m = low.y;
        float s = clamp((k * b - m) / max(1 - b * b, 1e-3), 0, high);
        float3 at = low + float3(0, s, 0);
        float t = dot(at, d);
        if (t > 0.05) lit *= lerp(1, smoothstep(0.17, 0.42 + 0.03 * t, length(at - d * t)), saturate(1.4 - t * 0.09));
        at = sack.xyz - p; t = dot(at, d);
        if (t > 0.05) lit *= lerp(1, smoothstep(sack.w * 0.62, sack.w * 1.2 + 0.03 * t, length(at - d * t)), saturate(1.4 - t * 0.09));
        float over = to.y;
        if (over > -0.35 && over < 9) below *= 1 - 0.55 * saturate(1 - length(to.xz) / 0.55) * saturate(1.05 - over * 0.105) * saturate(n.y * 3);
    }
    for (int k = 0; k < 6; k++)
    {
        float4 ball = _RainBall[k];
        float3 to = ball.xyz - p;
        if (ball.w > 0 && to.y > 0 && to.y < 12) below *= 1 - 0.5 * smoothstep(ball.w * 1.25, ball.w * 0.6, length(to.xz)) * (1 - to.y / 14) * saturate(n.y * 3);
    }
    return lit;
}

// What comes right in front of the camera is dithered away.
void Near(float4 at, float far)
{
    float2 p = floor(at.xy);
    clip((far - 1.5) / 1.6 - frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))));
}
#endif
