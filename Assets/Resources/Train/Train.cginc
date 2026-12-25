// Shared by Last Train's shaders: a low sun over a desert, its sky, the dust in the air, the tunnel, and the shadows of the two on
// the roof. No Unity lights: TrainLook.cs hands over the few numbers below. All sums here are in linear light.
#ifndef TRAIN_INCLUDED
#define TRAIN_INCLUDED
#include "UnityCG.cginc"

float4 _TrainSun;       // which way the sun is, and the time
float4 _TrainRide;      // how far they have ridden; whether rock is cut open for the camera beside the train, and at which x
float4 _TrainTunnel;    // where it begins and ends along the train
float4 _TrainFlash;     // where a shot goes off, and how bright it still is
float4 _TrainBody[24];  // twelve rounded sticks for the bodies: where each starts and how thick it is, and where it ends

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

// Without clouds: what the dust takes its colour from. Fire round the sun, rose and violet across from it.
half3 Evening(float3 way)
{
    float up = max(way.y, 0), sun = saturate(dot(normalize(float3(way.x, 0.03, way.z)), normalize(float3(_TrainSun.x, 0.03, _TrainSun.z))) * 0.5 + 0.5);
    half3 low = lerp(half3(0.86, 0.47, 0.36), half3(1.75, 0.86, 0.33), pow(sun, 2.4));
    half3 mid = lerp(half3(0.46, 0.34, 0.45), half3(0.95, 0.60, 0.42), pow(sun, 2.6));
    half3 top = lerp(half3(0.085, 0.125, 0.31), half3(0.15, 0.20, 0.36), sun);
    half3 c = lerp(low, mid, smoothstep(0.0, 0.20, up));
    c = lerp(c, top, smoothstep(0.10, 0.72, up));
    float close = saturate(dot(way, _TrainSun.xyz));
    return c + half3(1.5, 0.80, 0.30) * (pow(close, 5) * 0.12 + pow(close, 34) * 0.35);
}

static const half3 SUNLIGHT = half3(2.75, 1.72, 0.98);

// Light from everywhere: violet from above, warm from the sand.
half3 Around(half3 n) { return lerp(half3(0.30, 0.19, 0.15), half3(0.30, 0.32, 0.52), n.y * 0.5 + 0.5); }

// Dust in the air, most of it low.
half3 Dust(half3 c, float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float low = exp(-max(p.y + 5, 0) / 22);
    half thick = 1 - exp(-max(far - 4, 0) * (0.00075 + 0.0011 * low));
    return lerp(c, Evening(float3(way.x, abs(way.y) * 0.5 + 0.015, way.z)), thick);
}

// How deep in the tunnel something is: 0 outside, 1 inside.
half Under(float3 p)
{
    half along = smoothstep(_TrainTunnel.x - 0.6, _TrainTunnel.x + 1.8, p.z) * (1 - smoothstep(_TrainTunnel.y - 1.8, _TrainTunnel.y + 0.6, p.z));
    return along * step(abs(p.x), 2.7) * step(p.y, 1.6);
}

// How much sun gets past the two of them (x), and how close they are (y).
half2 Shadows(float3 p)
{
    half sun = 1, near = 1;
    float3 s = _TrainSun.xyz;
    for (int i = 0; i < 24; i += 2)
    {
        float3 a = _TrainBody[i].xyz, u = _TrainBody[i + 1].xyz - a, w = p - a;
        float thick = _TrainBody[i].w, c = max(dot(u, u), 1e-5), b = dot(s, u), d = dot(s, w), e = dot(u, w);
        float t = saturate((e - b * d) / max(c - b * b, 1e-5)); // where on the stick the line to the sun comes closest
        float3 on = a + u * t - p;
        float along = dot(on, s), soft = 0.012 + 0.030 * max(along, 0);
        sun = min(sun, lerp(1, smoothstep(thick - soft, thick + soft, length(on - s * along)), step(0, along)));
        near = min(near, saturate((length(a + u * saturate(e / c) - p) - thick) / 0.22));
    }
    return half2(sun, near);
}
#endif
