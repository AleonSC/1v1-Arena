// What all of Half Light's shaders share: the sky, the air, the two walls of light and what they throw onto the pipe. The numbers are those
// of the Daylight pictures in Art/HalfLight/source (stills.js, STYLES.day): change them there and here, or not at all.
// Colours are worked out as they look on a screen, whatever the project's colour space: the film they go to only keeps numbers (HalfEye.cs).
#ifndef HALFPIPE
#define HALFPIPE
#include "UnityCG.cginc"

sampler2D _HalfClouds;
float4 _HalfSun;    // where it is, and how much of a tunnel there is round the camera
float4 _HalfC[2];   // the colours of whoever sits here and of their rival
float4 _HalfB[2];   // each bike: how far along, how far round, how far back its light reaches, if there is any
float4 _HalfWay[32]; // where their light stands, for each 16 times 4, every 8 units back from the last multiple of 8 they passed
float4 _HalfPads[6]; // arrows: how far along, how far round, how bright they are lit
float4 _HalfFar;    // from where to where things go into the sky, and how far along whoever looks is

/// How wide the pipe is, as in Track.cs: from the middle to the wall, and a degree round it.
static const float Wide = 16.0, Degree = Wide * 0.0174533;
/// From here to its end the light goes out, and doesn't count any more: Rules.Solid.
static const float Solid = 0.85;

float Wrap(float d) { return d + 180.0 - floor((d + 180.0) / 360.0) * 360.0 - 180.0; }

// ---- the sky ----
// The clouds' noise: six sheets, each twice as fine as the one before. Read from a picture, because no two graphics cards agree on a
// sine of large numbers, and these are the clouds of the pictures. Where each of them lies there: Tools/HalfPress/clouds.js.
static const float4 Sheets[6] = { float4(-6, -9, 824, 283), float4(7, 1, 786, 283), float4(33, 21, 713, 283), float4(86, 61, 571, 283), float4(193, 142, 571, 0), float4(409, 306, 0, 0) };
float Clouds(float2 p)
{
    float a = 0.5, r = 0.0;
    for (int i = 0; i < 6; i++)
    {
        float2 n = floor(p), f = p - n;
        f = f * f * (3.0 - 2.0 * f);
        r += a * tex2Dlod(_HalfClouds, float4((n + f - Sheets[i].xy + Sheets[i].zw + 0.5) / float2(854.0, 571.0), 0.0, 0.0)).r;
        p = p * 2.03 + 17.1;
        a *= 0.5;
    }
    return r;
}

float3 Sky(float3 d)
{
    float y = max(d.y, 0.0), a = acos(clamp(dot(d, _HalfSun.xyz), -1.0, 1.0));
    float3 c = lerp(float3(0.86, 0.95, 0.99), float3(0.2, 0.56, 0.9), pow(smoothstep(0.0, 0.9, y), 0.7));
    float there = smoothstep(0.02, 0.14, d.y);
    if (there > 0.0)
    {
        float2 p = float2(d.x, -d.z) / (d.y + 0.12) * 1.1 + float2(4.0, 1.0);
        float k = smoothstep(0.5, 0.66, Clouds(p));
        if (k > 0.0)
        {
            float m = Clouds(p + float2(_HalfSun.x, -_HalfSun.z) * 0.12);
            c = lerp(c, lerp(float3(1.0, 1.0, 1.0), float3(0.78, 0.86, 0.94), clamp((m - 0.5) * 4.0, 0.0, 1.0)), k * there);
        }
    }
    c += float3(1.0, 0.97, 0.88) * (exp(-a * 8.0) * 0.4 + 1.0 - smoothstep(0.04, 0.05, a));
    if (d.y < 0.0) c = lerp(c, float3(0.75, 0.88, 0.95), smoothstep(0.0, 0.4, -d.y));
    return c;
}

/// What is far away goes white, and what is further still into the sky.
/// gone: how much of it is in the sky already.
float3 Air(float3 c, float3 view, float far, float gone)
{
    c = lerp(c, lerp(float3(0.86, 0.94, 0.985), float3(0.97, 0.97, 0.97), _HalfSun.w), (1.0 - exp(-far / 620.0)) * 0.92);
    return gone > 0.0 ? lerp(c, Sky(view), gone) : c;
}

// ---- the light the bikes leave ----
float Way(int who, float s)
{
    float x = floor(_HalfB[who].x / 8.0) - s / 8.0;
    if (x < 0.0) return lerp(_HalfWay[who * 16].x, _HalfB[who].y, saturate(-x / max(frac(_HalfB[who].x / 8.0), 0.0001)));
    int i = min((int)x, 62), j = i + 1;
    return lerp(_HalfWay[who * 16 + i / 4][i % 4], _HalfWay[who * 16 + j / 4][j % 4], saturate(x - i));
}

/// How far it is from the wall of light of one of them, along the pipe, and how much of that wall there is here.
float2 Near(int who, float2 at)
{
    float back = _HalfB[who].x - at.y, there = 1.0 - smoothstep(_HalfB[who].z * Solid, _HalfB[who].z, back);
    if (there * _HalfB[who].w <= 0.0 || back < -60.0) return float2(1000.0, 0.0);
    float d = abs(Wrap(at.x - Way(who, at.y))) * 0.0174533, q = 2.0 * Wide * sin(d * 0.5);
    return float2(length(float2(q, max(-back, 0.0))), there * _HalfB[who].w);
}

/// The dark spot under a bike.
float Under(int who, float2 at)
{
    float2 q = float2(Wrap(at.x - _HalfB[who].y) * Degree, (at.y - _HalfB[who].x + 0.3) * 0.42);
    return 1.0 - smoothstep(0.2, 1.5, length(q));
}

#endif
