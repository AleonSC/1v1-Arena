// Shared by the shaders of Spray Rush: a town at midnight where paint is the only real light. All sums are in linear light, and
// SprayOut() turns the result into what the screen wants. The textures come from VoxelView and the light in them from SprayGlow.
#ifndef SPRAY_INCLUDED
#define SPRAY_INCLUDED
#include "UnityCG.cginc"

sampler2D _SprayNoise;            // tiles. Red: broad clouds, green: fine grain (see Looks.Grain)
UNITY_DECLARE_TEX3D(_SprayOpen); // red: 1 in the air and 0 in a block, green: how much of the sky can be seen from there
UNITY_DECLARE_TEX3D(_SprayRed);  // what each colour of paint sheds on the air. rgb: which way it is, times how much; a: how much
UNITY_DECLARE_TEX3D(_SprayBlue);
float4 _SpraySize;                // blocks in the town along x, z and y, which is how all its textures lie
float4 _SprayMoon;                // xyz: towards the moon

// What this site looks like, in linear light (see SprayNight.Palette).
float4 _SprayEdge, _SprayLit, _SprayCurtain, _SprayLamp; // neon, windows with the light on or the curtain drawn, lamps
float4 _SprayFloor, _SprayGlow, _SprayLow, _SprayHigh;   // what lies below, what it sheds on the walls; light from below and above
float4 _SprayHaze, _SprayFar;     // the air, and what stands in the distance
float4 _SpraySky[6];              // from straight down to straight up
float4 _SpraySite;                // x: water below, not mist, y: searchlights

// Colours picked by eye, in linear light. These match SprayNight.cs.
static const float3 RED = float3(1.0, 0.0232, 0.0296), BLUE = float3(0.008, 0.1384, 1.0);
static const float3 REDHOT = float3(1.0, 0.3231, 0.107), BLUEHOT = float3(0.159, 0.8714, 1.0); // where it's thick
static const float3 MOONLIGHT = float3(0.074, 0.083, 0.135);
static const float SHINE = 4.7; // how much brighter paint is than what it lights

float Hash1(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float3 Hash3(float3 p) { return float3(Hash1(p), Hash1(p + 17.31), Hash1(p + 41.77)); }

float Smooth(float a, float b, float x) { return smoothstep(a, b, x); }

// The sky from the horizon up, without its stars.
float3 SkyColor(float up)
{
    float3 c = lerp(_SpraySky[0].rgb, _SpraySky[1].rgb, saturate((up + 0.25) / 0.22));
    c = lerp(c, _SpraySky[2].rgb, saturate((up + 0.03) / 0.06));
    c = lerp(c, _SpraySky[3].rgb, saturate((up - 0.03) / 0.09));
    c = lerp(c, _SpraySky[4].rgb, saturate((up - 0.12) / 0.23));
    c = lerp(c, _SpraySky[5].rgb, saturate((up - 0.35) / 0.65));
    return c * 0.55;
}

// The air between here and there.
float3 Hazy(float3 c, float3 world)
{
    float far = length(world - _WorldSpaceCameraPos);
    return lerp(c, _SprayHaze.rgb, 0.85 * (1.0 - exp(-max(far - 6.0, 0.0) * 0.010)));
}

// One colour of paint's light on a surface. shine: towards where a mirror would send the eye.
float2 Shed(float4 light, float3 n, float3 mirror)
{
    float much = max(light.a, 1e-4);
    float3 from = light.rgb / much;
    float even = saturate(1.0 - length(from));
    return light.a * float2(saturate(dot(n, from)) + even * 0.5, pow(saturate(dot(mirror, from)), 6.0));
}

// What all the paint in town throws on a spot. n: how the surface lies, out_: which way is out of the block.
float3 PaintLight(float3 world, float3 n, float3 out_, float3 eye, float gloss)
{
    float3 at = (world + out_ * 0.5).xzy / _SpraySize.xyz;
    float air = max(UNITY_SAMPLE_TEX3D_LOD(_SprayOpen, at, 0).r, 0.05);
    float3 mirror = reflect(-eye, n);
    float2 red = Shed(UNITY_SAMPLE_TEX3D_LOD(_SprayRed, at, 0) / air, n, mirror), blue = Shed(UNITY_SAMPLE_TEX3D_LOD(_SprayBlue, at, 0) / air, n, mirror);
    return RED * (red.x + red.y * gloss) + BLUE * (blue.x + blue.y * gloss);
}

// A colour as it was picked by eye, as the screen wants it.
float3 Picked(float3 c)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
    #endif
    return c;
}

// Bright parts bend off softly, and the very brightest go white, as light does in a lens.
float4 SprayOut(float3 c)
{
    c = max(c, 0.0) * 1.25;
    float peak = max(max(c.r, c.g), max(c.b, 1e-5));
    c *= (1.0 - exp(-peak * 1.15)) / peak;
    c = lerp(c, 1.0, clamp((peak - 1.7) / 14.0, 0.0, 0.5));
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return float4(c, 1.0);
}
#endif
