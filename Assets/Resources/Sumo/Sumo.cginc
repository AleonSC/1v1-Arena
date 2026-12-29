// What the three shaders of Sumo Ring share.
#ifndef SUMO_ART
#define SUMO_ART

float4 _SumoEye;       // where it is
float4 _SumoAhead;     // which way it looks
float4 _SumoSize;      // the picture's width and height, how big a pixel of a picture 720 high is, how much bigger the first pass draws
float4 _SumoRing;      // how large it is, how red its edge glows (0 to 1), how much of the round is over (0 to 1)
float4 _SumoMoon;      // towards it
float4x4 _SumoLook;    // from the world to how the eye sees it
float4x4 _SumoMap;     // from the world to the picture of what the moon reaches
float4 _SumoLamps[18]; // all that shines: where, and how bright
float _SumoTime;
sampler2D _SumoNoise;  // from PostsNoise.cs
sampler2D_float _SumoShade;

static const float Water = -5.9;
static const float3 Ink = float3(0.075, 0.075, 0.12), Cream = float3(0.965, 0.93, 0.845);

/// Clouds: about 0.48 on average, a cell is 1 wide.
float Fbm(float2 p) { return tex2Dlod(_SumoNoise, float4(p / 8, 0, 0)).r; }
/// One size only, softly from 0 to 1.
float Soft(float2 p) { return tex2Dlod(_SumoNoise, float4(p / 8, 0, 0)).g; }
/// Different in every pixel.
float Grain(float2 p) { return tex2Dlod(_SumoNoise, float4((floor(p) + 0.5) / 512, 0, 0)).b; }

/// How far away, for the outlines and for whatever flies about.
float Far(float3 w) { return dot(w - _SumoEye.xyz, _SumoAhead.xyz); }

#endif
