// Shared by the space station's shaders: its light, which was worked out in Blender (Art/LooseEnds/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef ENDS_INCLUDED
#define ENDS_INCLUDED
#include "UnityCG.cginc"

sampler2D _EndsLight;  // the light on what never moves, by its second texture coordinates. Alpha: the alarm's
sampler2D _MartAir;    // the light all through the station: on whatever faces up in its left half, down in its right. Shared with Express Lane, for the players' sake: see DenStage.cginc
sampler2D _EndsAround; // all round from the middle of the node
half4 _EndsAlarm;      // how bright the lamps are, how bright the alarm is right now

static const float TOP = 6; // the brightest light the pictures hold
static const half3 AMBER = half3(1.5, 0.46, 0.10);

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.18); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The lamps' light, and the alarm's in alpha, as they are at this moment. In the alarm the lamps themselves glow a bit red, too.
half3 Now(half4 c)
{
    c *= c * TOP;
    return c.rgb * _EndsAlarm.x + AMBER * ((c.a + c.g * 0.30) * _EndsAlarm.y);
}

// The light on whoever and whatever moves. x runs from -3.5 to 8.5, z from -8.5 to 8.5.
half3 AirLight(float3 p, half3 n)
{
    float2 at = float2(clamp((p.x + 3.5) / 12, 0.006, 0.994) * 0.5, (p.z + 8.5) / 17);
    half4 up = tex2Dlod(_MartAir, float4(at, 0, 0)), down = tex2Dlod(_MartAir, float4(at.x + 0.5, at.y, 0, 0));
    return lerp(Now(down), Now(up), n.y * 0.5 + 0.5) * (1 + 0.12 * n.y);
}

// What a mirror shows in direction r, blurrier the higher lod is.
half3 Around(float3 r, float lod)
{
    half3 c = tex2Dlod(_EndsAround, float4(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5, 0, lod)).rgb;
    return c * c * TOP * _EndsAlarm.x;
}
#endif
