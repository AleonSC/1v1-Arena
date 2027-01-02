// Shared by Last Train's shaders. The game looks like a printed show bill, and it's made in two steps. TrainSolid doesn't work out
// colours but writes down, for every point of a picture up to twice as large as the screen (see TrainReel.cs):
//     r   how light it is there, 0 to 1
//     g   which ink it takes: a row of TrainInk.cs, and 32 more on the two people. 0 is the sky
//     b   how far away it is, as a power of two in metres
//     a   which way it faces: x and y as the camera sees them, in 32 steps each
// TrainPage then prints that: three flat tones for every ink, lines round things, the sky, and the paper it's all on.
#ifndef TRAIN_INCLUDED
#define TRAIN_INCLUDED
#include "UnityCG.cginc"

float4 _TrainSun;       // which way the sun is, and the time
float4 _TrainRide;      // how far they have ridden; whether rock is cut open for the camera beside the train, and at which x
float4 _TrainTunnel;    // where it begins and ends along the train
float4 _TrainFlash;     // where a shot goes off, and how bright it still is
float4 _TrainBody[24];  // twelve rounded sticks for the bodies: where each starts and how thick it is, and where it ends

// The rows of TrainInk.cs that the shaders know by name.
#define ROCK 1
#define SAND 2
#define WOOD 4
#define PAINT 5
#define CLOTH 8
#define LEATHER 9
#define HAIR 11
#define GREEN 13
#define MURK 14
#define SMOKE 15
#define FLASH 20
#define CAVE 22
#define STREAK 25
#define PERSON 32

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
