// Shared by Rabbit Hole's shaders: how the hole bends, what is in the way, the mist, and noise. No Unity lights: the lamps are painted.
// Down is +z: whoever falls stays at z = 0, and everything else comes up to meet them. Colours are linear light.
#ifndef RABBIT_INCLUDED
#define RABBIT_INCLUDED
#include "UnityCG.cginc"

static const float R = 10, TAU = 6.2831853;

float4 _RabbitNow;         // the time on the game's clock, how deep the two of them are, how deep the eye is, how large a pixel is from a metre away
float4 _RabbitWalls[2];    // how deep everything in the way is, for the shade it throws on the paper
float4 _RabbitFallers[2];  // where the two are, 0 or 1: are they still falling

// The noise of the cards that fly past, the pictures on the walls, and so on.
float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
float Hash2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y); }
float Cloud(float2 p) { return Noise(p) * 0.5 + Noise(p * 2.03 + 7) * 0.27 + Noise(p * 4.1 + 3) * 0.15 + Noise(p * 8.3) * 0.08; }
float Mod(float x, float n) { return x - n * floor(x / n); } // fmod goes the other way below 0
float Edge(float d, float w) { return saturate(0.5 - d / w); }
float Stripe(float x, float wide, float w) { return Edge(abs(x) - wide, w); }
float2 Turn(float2 p, float by) { float c = cos(by), s = sin(by); return float2(c * p.x + s * p.y, c * p.y - s * p.x); }
float Box(float2 p, float2 b) { float2 d = abs(p) - b; return length(max(d, 0)) + min(max(d.x, d.y), 0); }

// ---- The way down. It winds, but where the two are it always goes straight ahead: the eye turns with it. Also in RabbitLook.cs.
float2 Way(float d) { return float2(sin(d / 71) * 13 + sin(d / 173) * 16, cos(d / 93) * 11 + sin(d / 211) * 14); }
float2 Bend(float d) { return float2(cos(d / 71) * 13 / 71 + cos(d / 173) * 16 / 173, -sin(d / 93) * 11 / 93 + cos(d / 211) * 14 / 211); }
float2 Middle(float d) { return Way(d) - Way(_RabbitNow.y) - Bend(_RabbitNow.y) * (d - _RabbitNow.y); }

// ---- What is in the way: the same shapes as in Sim/Wall.cs, word for word. Below 0 is solid.
float Shape(float kind, float2 p, float a, float b, float c, float t)
{
    float r = length(p);
    if (kind < 0.5) // the hand of a clock
    {
        p = Turn(p, t * b + c);
        return min(min(Box(p - float2(a * 0.5, 0), float2(a * 0.5 + 0.2, 1.25)), Box(p + float2(1.8, 0), float2(2.2, 0.9))), r - 2.2);
    }
    if (kind < 1.5) // a keyhole
    {
        float at = c + t * b * 0.6;
        float2 q = Turn(p - float2(cos(at), sin(at)) * 3.4, sin(t * b) * a);
        float y = q.y + 1.9;
        return -min(length(q - float2(0, 1.5)) - 2.7, max(abs(q.x) - 1.55 + y * 0.25, abs(y) - 2.6));
    }
    if (kind < 2.5) // two sliding cards
    {
        p = Turn(p, c + t * b * 0.25);
        return 2.35 - abs(p.x - sin(t * b) * a);
    }
    if (kind < 3.5) // the wheel of a clock
    {
        p = Turn(p, t * b + c);
        float s = TAU / a, w = Mod(atan2(p.y, p.x) + s * 0.5, s) - s * 0.5;
        return min((abs(w) - s * 0.23) * r * 0.9, r - 1.6);
    }
    if (kind < 4.5) // a row of cards going past
    {
        p = Turn(p, c);
        return abs(Mod(p.x + t * b * 2 + a * 0.5, a) - a * 0.5) - a * 0.23;
    }
    float to = c + t * b * 0.5, size = a * (1 + 0.26 * sin(t * abs(b) * 1.7 + c)); // a heart that beats
    float2 h = Turn(p - float2(cos(to), sin(to)) * 3.6, sin(t * b * 0.8) * 0.35) / size + float2(0, 0.55);
    h.x = abs(h.x);
    if (h.x + h.y > 1) return (sqrt(2.0) * 0.25 - length(h - float2(0.25, 0.75))) * size;
    float2 u = h - float2(0, 1), v = h - 0.5 * max(h.x + h.y, 0);
    return -sqrt(min(dot(u, u), dot(v, v))) * (h.x < h.y ? -1 : 1) * size;
}

// ---- What becomes of a colour on its way to the screen.
static const float3 Mist = float3(0.018, 0.030, 0.036);
float3 Misty(float3 c, float far) { return lerp(Mist, c, exp(-pow(max(far - 6, 0) * 0.0105, 1.7))); }
/// As on film: what is very bright doesn't burn out. The same in RabbitLook.Film.
half4 Film(float3 c, float alpha)
{
    c = max(c, 0) * float3(1.15, 0.98, 0.80) * 0.98;
    c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(c, 1 / 2.2);
    #endif
    return half4(c, alpha);
}
#endif
