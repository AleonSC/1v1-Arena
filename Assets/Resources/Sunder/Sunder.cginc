// Shared by Skysunder's shaders: the void, its light, and the haze. No Unity lights: the stage's own light from one side, and four
// lamps that the fight carries round with it (SunderLook.cs sets them all). All sums here are in linear light.
#ifndef SUNDER_INCLUDED
#define SUNDER_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 4

float4 _SunderSun;                  // which way the light is, and the time
float4 _SunderStar;                 // w 1: there is a star here instead, which lights everything from where it is
float4 _SunderVoid[8];              // the stage's colours, see below. Already linear
float4 _SunderLand;                 // the great thing in its sky: which way, and how big
float4 _SunderStage;                // which thing that is, a number of the stage's own, and whether its stones are glass
float4 _SunderLampAt[LAMPS];        // where, and one over its reach
float4 _SunderLamp[LAMPS];          // its light
float4 _SunderBlast[2];             // where each fighter's energy is, and how strong
float4 _SunderFlare[2];             // its light
float4 _SunderDim;                  // rgb: tint of everything but the fighters while someone has the stage. w: how much

#define DEEP _SunderVoid[0].rgb
#define CLOUD _SunderVoid[1].rgb
#define RIM _SunderVoid[2].rgb
#define KEY _SunderVoid[3].rgb
#define SHADE _SunderVoid[4].rgb
#define HOT _SunderVoid[5].rgb
#define MID _SunderVoid[6].rgb
#define LOW _SunderVoid[7].rgb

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

float Hard(float x, float w) { return smoothstep(-w, w, x); }
float H3(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float N3(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    float2 e = float2(0, 1);
    return lerp(lerp(lerp(H3(i), H3(i + e.yxx), f.x), lerp(H3(i + e.xyx), H3(i + e.yyx), f.x), f.y),
                lerp(lerp(H3(i + e.xxy), H3(i + e.yxy), f.x), lerp(H3(i + e.xyy), H3(i + e.yyy), f.x), f.y), f.z);
}
float F3(float3 p) { return N3(p) * 0.5 + N3(p * 2.1 + 5) * 0.27 + N3(p * 4.3 + 9) * 0.15 + N3(p * 9.1 + 2) * 0.08; }

// Which way the light is from here.
float3 Key(float3 p) { return _SunderStar.w > 0.5 ? normalize(_SunderStar.xyz - p) : _SunderSun.xyz; }

half3 Lamps(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _SunderLampAt[i].xyz - p;
        float far = length(to), k = saturate(1 - far * _SunderLampAt[i].w);
        c += _SunderLamp[i].rgb * (k * k * (0.35 + 0.65 * saturate(dot(n, to / max(far, 1e-3)))));
    }
    return c;
}

half3 Haze(half3 c, float3 p)
{
    return lerp(c, lerp(DEEP, CLOUD, 0.55), 1 - exp(-max(length(p - _WorldSpaceCameraPos) - 25, 0) * 0.0058));
}

// A fighter's outline: moved out by so many times the ink's width, which is the same on the screen however far off it is, but never more than `most` metres.
float4 Grown(float3 world, float3 outward, float wide, float most)
{
    float4 p = mul(UNITY_MATRIX_VP, float4(world, 1));
    float ink = lerp(2.4, 1.4, smoothstep(5, 15, p.w)) * wide * 0.002 / abs(UNITY_MATRIX_P[1][1]) * p.w;
    float far = length(outward);
    return far < 1e-5 ? p : mul(UNITY_MATRIX_VP, float4(world + outward / far * min(ink, most), 1));
}

// While someone goes up a form, the world steps back.
half3 Stage(half3 c) { return lerp(c, dot(c, half3(0.3, 0.5, 0.2)) * _SunderDim.rgb, _SunderDim.w); }
#endif
