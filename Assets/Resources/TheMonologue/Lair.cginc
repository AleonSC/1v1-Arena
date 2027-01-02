// Shared by the lair's shaders. The light was worked out in Blender (Art/TheMonologue/light.py): Light is what falls on
// everything that never moves, Gloss is what it mirrors, Air is what there is in between, for whoever walks through it.
// All sums here are in linear light, whichever way the project is set.
#ifndef LAIR_INCLUDED
#define LAIR_INCLUDED
#include "UnityCG.cginc"

sampler2D _LairLight, _LairGloss; // by the second texture coordinates
sampler2D _LairAir;               // seen from the front: x from -22 to 16, height from -4 to 30

float4 _LairPower;     // all lamps, everything on fire or the great laser (rgb)
float _LairAlarm[5];   // how loud the alarm is on each floor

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.22); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// For light that is added to what's on screen already, without knowing what that is. With gamma, plain adding would
// make faint light far too strong: this adds what it would come to on something as bright as `on`.
half4 Over(half3 c, half on)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half4(Out(c + on, 0).rgb - Out(on, 0).rgb, 0);
    #else
    return Out(c, 0);
    #endif
}

half3 Stored(half3 s) { return s * s * 6 * _LairPower.x; }

half3 AirLight(float3 p) { return Stored(tex2Dlod(_LairAir, float4((p.xy - float2(-22, -4)) / float2(38, 34), 0, 0)).rgb); }

// Two red lamps under every ceiling, going round while a trap is on its way.
half3 Alarm(float3 p, half3 n)
{
    float f = floor((p.y + 0.4) / 5);
    if (f < 0 || f > 4.5) return 0;
    float on = _LairAlarm[(int)f];
    if (on <= 0.001) return 0;
    float side = p.x < 0 ? -1 : 1;
    float3 to = float3(3.5 * side, f * 5 + 4.05, 1.2) - p;
    float far = length(to);
    float a = _Time.y * 7 * side;
    float sweep = pow(saturate(dot(normalize(to.xz + 1e-3), float2(cos(a), sin(a))) * 0.5 + 0.5), 5);
    return half3(1, 0.09, 0.05) * on * (0.14 + 2.6 * sweep * saturate(dot(n, to / far) * 0.7 + 0.3) / (1 + far * far * 0.09));
}
#endif
