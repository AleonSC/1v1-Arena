// Shared by Thin Ice's shaders: the air on each map (SkateMood.cs says what it's like), and the light worked out in Blender (Art/ThinIce/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef SKATE_INCLUDED
#define SKATE_INCLUDED
#include "UnityCG.cginc"

sampler2D _SkateAir; // the light a metre above the ice, all along the canal: see AirAt
sampler2D _SkateSky; // the sky all round, from straight up to 10 degrees below the horizon
float4 _SkateMood;   // x: how bright the lamps are, y: how fast the viewer goes, 0 to 1
// The rest is SkateMood.cs's, one for each map.
float4 _SkateSun;    // x and z: where it is on the map, y: how high, w: how soon the air hides things
float4 _SkateCold;   // the air away from the sun; w: how much lamps and windows shine
float4 _SkateSide;   // and beside it; w: how fast snow falls
float4 _SkateWarm;   // and towards it
float4 _SkateUnder;  // the snow under the sky; w: how much the northern lights flicker

static const float TOP = 4;                                   // the brightest light the pictures hold
static const float4 ALONG = float4(-64, 1088, 28.8, 72);      // Air.png: from s, over so many metres, how wide, how many texels wide

#define SUN float3(_SkateSun.x, 0, _SkateSun.z)
#define THICK _SkateSun.w

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
    #else
    return c;
    #endif
}

// A colour picked by eye, such as a vertex colour, which Unity never converts.
half3 Pick(half3 c) { return GammaToLinearSpace(c); }

// Softens what would burn out, the way an eye would.
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.30) * 1.12; }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The colour of the air low down, looking that way. haze() in Art/ThinIce/base.py is the same.
half3 Haze(float3 way)
{
    float2 d = way.xz * rsqrt(max(dot(way.xz, way.xz), 1e-6));
    float k = dot(d, SUN.xz) * 0.5 + 0.5, a = smoothstep(0.25, 0.75, k), b = saturate((k - 0.72) / 0.28);
    return lerp(lerp(_SkateCold.rgb, _SkateSide.rgb, a), _SkateWarm.rgb, b * b);
}

// What the air does to a colour on its way from p. Most of it lies low.
half3 Air(half3 c, float3 p)
{
    float3 to = p - _WorldSpaceCameraPos;
    float far = length(to);
    float k = 1 - exp(-pow(far * THICK, 1.5));
    k *= lerp(1, 0.45, saturate((abs(p.y) - 3) / 26));
    return lerp(c, Haze(to) * 0.8, k);
}

half3 Sky(float3 way, float lod)
{
    float2 uv = float2(atan2(way.x, way.z) * 0.15915494 + 0.5, (asin(clamp(way.y, -1, 1)) * 57.29578 + 10) / 100);
    half3 c = tex2Dlod(_SkateSky, float4(uv, 0, lod)).rgb;
    return c * c * TOP;
}

// The light at a place along the canal: s, and x to the right of its middle.
half3 AirAt(float2 sx)
{
    float2 uv = float2((sx.x - ALONG.x) / ALONG.y, clamp(sx.y / ALONG.z + 0.5, 0.5 / ALONG.w, 1 - 0.5 / ALONG.w));
    half3 c = tex2Dlod(_SkateAir, float4(uv, 0, 0)).rgb;
    return c * c * TOP * _SkateMood.x;
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
#endif
