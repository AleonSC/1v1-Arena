// What all of Again's shaders share: light counted as light (the pictures are sRGB), broken into a few tones with strokes for
// edges, and lines of ink.
#ifndef LOOPS_INCLUDED
#define LOOPS_INCLUDED
#include "UnityCG.cginc"

sampler2D _LoopsBrush; // Brush.png: strokes, paper, blotches
float4 _LoopsClock;    // seconds, a number that jumps 8 times a second (0 to 63), the alarm (0 to 1), how far the light has gone (0 to 1)

#define INK float3(0.052, 0.045, 0.10)
#define CREAM float3(0.95, 0.91, 0.80)

float Hash(float n) { return frac(sin(n * 127.1 + 3.7) * 43758.5453); }
float3 Hash3(float n) { return float3(Hash(n), Hash(n + 17.3), Hash(n + 41.9)); }
float3 Linear(float3 c) { return c * c * (c * 0.305 + 0.695); }
float Grey(float3 c) { return dot(c, float3(0.30, 0.56, 0.14)); }

// From light to paint
float3 Paint(float3 light)
{
    float3 c = 1.0 - exp(-max(light, 0.0) * 1.95);
    c = pow(c, 1.0 / 2.2);
    return lerp(Grey(c).xxx, c, 1.16);
}

// Where on Brush.png a spot of a wall lies: strokes go along with whatever way it faces
float2 Along(float3 at, float3 n)
{
    float3 a = abs(n);
    return a.y > a.x && a.y > a.z ? at.xz : a.x > a.z ? at.zy : at.xy;
}

// The same light in steps of k to a doubling, with a stroke's edge between two
float3 Steps(float3 light, float brush, float k)
{
    float l = log2(Grey(light) + 0.0006) * k, s = l + (brush - 0.5) * 0.85, f = s - floor(s);
    return light * exp2((floor(s) + smoothstep(0.42, 0.58, f) - l) / k);
}

// What light there is for whatever moves: from all round, and from where it comes, for each stretch of the ship. The baked light
// (Light.png) says the same about the walls. See Art/Loops/ship.py.
void Zone(float z, out float3 round, out float3 key, out float3 rim)
{
    float b = smoothstep(14.5, 19.0, z), g = smoothstep(26.5, 30.0, z), c = smoothstep(33.0, 37.0, z), d = smoothstep(44.0, 48.5, z);
    round = lerp(lerp(lerp(lerp(float3(0.150, 0.160, 0.300), float3(0.135, 0.215, 0.230), b), float3(0.125, 0.170, 0.420), g), float3(0.230, 0.085, 0.190), c), float3(0.400, 0.260, 0.165), d);
    key = lerp(lerp(lerp(lerp(float3(0.660, 0.610, 0.560), float3(0.600, 0.700, 0.460), b), float3(0.480, 0.600, 1.150), g), float3(0.980, 0.430, 0.360), c), float3(1.250, 0.880, 0.560), d);
    rim = lerp(lerp(lerp(lerp(float3(1.00, 0.70, 0.36), float3(0.95, 0.74, 0.40), b), float3(1.05, 0.50, 0.40), g), float3(1.30, 0.55, 0.28), c), float3(1.70, 1.15, 0.52), d);
    key.r *= 1.0 + 0.45 * c * (1.0 - d) * _LoopsClock.z;
    round.r *= 1.0 + 0.90 * c * (1.0 - d) * _LoopsClock.z;
}

static const float3 KEY = float3(-0.43, 0.76, -0.49);

// How many pixels something is wide that far away
float Wide(float metres, float w) { return metres * UNITY_MATRIX_P._m11 / max(w, 0.05) * 0.5 * _ScreenParams.y; }

// Pushes a corner sideways, along the screen
float4 Beside(float4 clip, float4 ahead, float side, float pixels)
{
    float2 way = (ahead.xy / max(ahead.w, 0.02) - clip.xy / max(clip.w, 0.02)) * _ScreenParams.xy;
    way = dot(way, way) > 1e-9 ? normalize(way) : float2(0, 1);
    clip.xy += float2(-way.y, way.x) * side * pixels / _ScreenParams.xy * 2.0 * clip.w;
    return clip;
}

// A body bent by its bones. See Loops/Figure.cs.
float4x4 _Bones[15];
void Bend(inout float3 p, inout float3 n, float2 two, float share)
{
    int a = (int)(two.x * 32.0), b = (int)(two.y * 32.0);
    float4 q = float4(p, 1);
    p = lerp(mul(_Bones[a], q).xyz, mul(_Bones[b], q).xyz, share);
    n = normalize(lerp(mul((float3x3)_Bones[a], n), mul((float3x3)_Bones[b], n), share));
}

// Whoever is right in front of the camera makes way for it, 0 to 1: those from earlier already where they'd be between it and
// the one who is played
float InTheWay(float age)
{
    float2 from = lerp(float2(0.95, 1.35), float2(1.70, 2.70), saturate(age * 4.0));
    return 1.0 - smoothstep(from.x, from.y, distance(_WorldSpaceCameraPos, mul(_Bones[0], float4(0, 1.1, 0, 1)).xyz));
}
#endif
