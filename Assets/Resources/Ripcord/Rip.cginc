// Shared by Ripcord's shaders: the hall, its lamps and its colours. No Unity lights: two big lamps over the dish, the ring of
// small ones over the seats, and four that the fight carries round with it (RipLook.cs sets them all). All sums here are in
// linear light.
#ifndef RIP_INCLUDED
#define RIP_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 4

float4 _RipTime;            // the time, the music's beat (0..1), how bright the house is, how far it steps back for a beast
float4 _RipTone;            // rgb: what it is tinted while it does. w: how worked up the crowd is
float4 _RipLampAt[LAMPS];   // where, and one over its reach
float4 _RipLamp[LAMPS];     // its light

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

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030) + float2(0.071, 0.113)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x * 7.31); }
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Clouds(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.13 + 7.1) * 0.27 + Noise(p * 4.31 + 3.7) * 0.15 + Noise(p * 8.9) * 0.08; }

static const float3 KEY = float3(-0.36, 0.84, -0.41), BACK = float3(0.46, 0.62, 0.63);
static const half3 KEYLIGHT = half3(1.12, 1.02, 0.88), BACKLIGHT = half3(0.36, 0.52, 0.85);

// The lamps shine on the dish and what is near it.
half Pool(float3 p) { half d = length(p.xz); return smoothstep(12.5, 4.5, d) * 0.93 + 0.07; }

half3 Lamps(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _RipLampAt[i].xyz - p;
        float far = length(to), k = saturate(1 - far * _RipLampAt[i].w);
        c += _RipLamp[i].rgb * (k * k * (0.3 + 0.7 * saturate(dot(n, to / max(far, 1e-3)))));
    }
    return c;
}

half3 Around(half3 n) { return lerp(half3(0.055, 0.06, 0.09), half3(0.20, 0.25, 0.36), n.y * 0.5 + 0.5); }

// What shiny things reflect: the dark hall, the ring of lamps, and the two big ones. rough: 0 a mirror, 1 a blur.
half3 Room(float3 d, half rough)
{
    half3 c = lerp(half3(0.02, 0.026, 0.045), half3(0.055, 0.075, 0.13), d.y * 0.5 + 0.5);
    float turn = atan2(d.x, d.z) * (13 / 6.2831853), lamp = abs(frac(turn) - 0.5) * 2, soft = 0.12 + rough * 0.75;
    c += half3(0.75, 0.95, 1.3) * (smoothstep(0.45 + soft, 0.45 - soft, lamp) * smoothstep(0.07 + soft * 0.4, 0.0, abs(d.y - 0.56)) * lerp(3.0, 0.6, saturate(rough * 1.3)));
    half wide = 0.02 + rough * 0.28;
    c += KEYLIGHT * (smoothstep(0.90 - wide, 0.90 + wide, dot(d, KEY)) * lerp(3.4, 0.8, rough));
    c += BACKLIGHT * (smoothstep(0.92 - wide, 0.92 + wide, dot(d, BACK)) * lerp(3.0, 0.7, rough));
    c += half3(0.10, 0.22, 0.42) * smoothstep(0.16, 0.0, abs(d.y - 0.10)) * 0.8;
    return c * _RipTime.z;
}

// A lit surface: base in linear light, smooth and metal 0..1, how open it is to the hall 0..1.
half3 Lit(half3 base, half smooth_, half metal, float3 p, half3 n, half3 view, half open)
{
    half3 light = (KEYLIGHT * saturate(dot(n, KEY)) + BACKLIGHT * saturate(dot(n, BACK) * 0.85 + 0.15)) * _RipTime.z + Around(n) * (0.35 + 0.65 * _RipTime.z);
    half pool = Pool(p);
    light = light * pool + Lamps(p, n);
    half away = 1 - saturate(dot(n, view)), f = away * away; f *= f * away;
    half3 shine = lerp(half3(0.045, 0.045, 0.045), base, metal);
    half3 c = base * (1 - metal * 0.92) * light * open;
    shine += (saturate(smooth_ + 0.1) - shine) * f * 0.6;
    float3 r = reflect(-view, n);
    c += Room(r, 1 - smooth_) * shine * (pool * (0.35 + 0.65 * open));
    // The lamps the fight carries shine back too.
    for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _RipLampAt[i].xyz - p;
        float far = length(to), k = saturate(1 - far * _RipLampAt[i].w);
        half3 h = normalize(to / max(far, 1e-3) + view);
        c += _RipLamp[i].rgb * shine * (k * pow(saturate(dot(n, h)), exp2(2 + smooth_ * 6)) * smooth_ * 3);
    }
    return c;
}

// While a beast wakes, the world steps back.
half3 Stage(half3 c) { return lerp(c, dot(c, half3(0.3, 0.5, 0.2)) * _RipTone.rgb, _RipTime.w); }
#endif
