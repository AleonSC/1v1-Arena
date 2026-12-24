// The phase glitch: a car that is out of existence for a moment comes apart into slices and blocks, and most of them go missing.
// Worked out from where things are in the world, so the picture, the shadow and the depth all lose the same pieces.
#ifndef APEX_PHASE_INCLUDED
#define APEX_PHASE_INCLUDED

#include "ApexArt.cginc"

float4 _Phase; // xyz: where the car is, w: how far gone it is, 0 to 1
float4 _Right, _Ahead;

/// Changes this many times a second.
float ApexBeat() { return floor(_ApexTime * 15.0); }

/// Slices of the car jump sideways.
float3 ApexTorn(float3 world)
{
    float beat = ApexBeat(), slice = floor((world.y - _Phase.y) * 6.0 + ApexHash(float2(beat, 5.0)));
    float2 dice = ApexHash2(float2(slice, beat));
    return world + _Right.xyz * ((dice.x - 0.5) * step(0.45, dice.y) * 1.6 * _Phase.w);
}

/// Which block of the car a place is in, as a number from 0 to 1.
float ApexBlock(float3 world)
{
    float3 d = world - _Phase.xyz;
    float2 cell = floor(float2(dot(d, _Ahead.xyz) * 2.6 + dot(d, _Right.xyz) * 0.7, d.y * 11.0));
    return ApexHash(cell + float2(ApexBeat() * 7.0, 40.0));
}

/// Throws away the blocks that are missing: most of them, and now and then all of them.
void ApexMissing(float block) { clip(block - _Phase.w * (ApexHash(float2(ApexBeat(), 9.0)) < 0.3 ? 1.01 : 0.76)); }

#endif
