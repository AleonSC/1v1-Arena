// Shared by the shaders of Taken: a farm by night, as an old science fiction comic would print it. Every colour is so many quarters of cyan,
// magenta and yellow, light and shade are flat patches with an edge, and what no light reaches is black, by way of pen strokes. The
// lines and the dots come last, in TakenPage.shader; it finds the lines by the depth and by what's here called the key: the picture's alpha.
//
// The moon, the ship's beam and the torch are Unity lights, for their shadows; everything else comes from the _Taken... globals that
// TakenNight.cs sets. Colours here are as picked by eye, until TakenOut. What the models carry in their vertices: see Art/Taken/yard.py.
#ifndef TAKEN_INCLUDED
#define TAKEN_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 12

float4 _TakenMoon;               // xyz: where the light from the sky comes from, w: the time
float4 _TakenMoonLook;           // how strong it is; w: 1 once it's the sun
float4 _TakenSky;                // x: how near morning is, 0 to 1; y: whether the television is on
float4 _TakenEyes;               // for each camera anew. x: sees in the dark, y: sees heat
float4 _TakenLamp[LAMPS];        // xyz: where, w: how far it reaches
float4 _TakenLampLook[LAMPS];    // rgb: its light, w: 1 outdoors, where it doesn't get into the houses
float4 _TakenLampRoom[LAMPS];    // the room it is in: low x and z, high x and z
float4 _TakenShip;               // xyz: the middle of its belly, w: how bright it is
float4 _TakenShipLook;           // rgb: the colour of its lamps
float4 _TakenFlash;              // something bright for a moment
float4 _TakenFlashLook;
float4 _TakenPulse;              // xy: where a heat pulse started (x, z), z: how far it has got, w: how strong it is
float4 _TakenWalk[4];            // whoever bends the corn: x, z, how far, how much it shakes
sampler2D _TakenRoofs;           // the farm from above. r: there's a roof, g: it's inside a house

static const float2 FARM = float2(36.0, 30.0);
static const float3 MOON_AT = float3(-0.5174, 0.5736, -0.6350); // the disc itself; the same as in TakenNight.cs

// ---------------------------------------------------------------- paper and ink

// So many quarters of cyan, magenta and yellow.
float3 Ink(float c, float m, float y) { return 1.0 - 0.25 * float3(c, m, y); }

// The same thing in the shade: more of every ink, blue most of all, in whole quarters again.
float3 Shade(float3 c) { return 1.0 - saturate(floor((1.0 - c) * float3(4.0, 4.0, 3.4) + float3(2.0, 1.6, 0.65)) * 0.25); }

// A light's colour, as strong as ink gets. Lights are given as they are, not as picked by eye.
float3 Hue(float3 light) { light = pow(max(light, 0.0) / max(max(light.r, max(light.g, light.b)), 1e-3), 0.4545); return saturate(1.0 - (1.0 - light) * 1.45); }

// What something is printed in under a coloured light.
float3 Lit(float3 c, float3 hue) { return c * lerp(1.0, hue, 0.72) * 0.5 + hue * 0.5; }

float4 TakenOut(float3 c, float key)
{
    c = saturate(c);
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
    #endif
    return float4(c, key);
}

// 1 above the edge, 0 below, and nothing in between but one pixel.
float Crisp(float x, float edge) { return saturate((x - edge) / max(fwidth(x), 1e-4) + 0.5); }

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}

float Fbm2(float2 q) { return Noise(float3(q * 1.7, 2.0)) * 0.6 + Noise(float3(q * 4.1, 7.0)) * 0.4; }

// Pen strokes across `run`, which grows by a metre for every metre. They're on the thing itself, not on the screen, so that they stay
// where they are when somebody looks round; every other one goes away as they'd get too close together. much: 0 none, 1 solid.
float Strokes(float run, float much, float pixels)
{
    float w = max(fwidth(run), 1e-6), size = log2(w * pixels * _ScreenParams.y / 1080.0), whole = floor(size), part = size - whole, gap = exp2(whole + 1.0);
    float a = abs(frac(run / gap) - 0.5) * 2.0, b = abs(frac(run / gap + 0.5) - 0.5) * 2.0; // 0 in the middle of a stroke
    float soft = max(w / gap * 2.0, 1e-4), thick = saturate(much) * 0.5;
    float one = saturate((thick * (1.0 + part) - a) / soft + 0.5), two = saturate((thick * (1.0 - part) - b) / soft + 0.5);
    return max(one, two) * step(0.02, much);
}

// ---------------------------------------------------------------- light

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float glows; float thin; float heat; float cover; float key; };

// How much of each light gets there, 0 to about 1.
struct Light { float sky; float moon; float lamp; float3 hue; float ship; float flash; };

Light TakenLight(Stuff s, float3 p, float shadow)
{
    Light l; float3 n = s.normal;
    // Under a roof there's next to no sky. Walls belong to the side they face.
    float2 plan = tex2Dlod(_TakenRoofs, float4((p.xz + n.xz * 0.55 + FARM) / (2.0 * FARM), 0, 0)).rg;
    float cover = plan.r * (1.0 - saturate(n.y * 3.0) * saturate((p.y - 2.75) * 4.0));
    l.sky = lerp(1.0, 0.34, cover) * (0.80 + 0.20 * n.y);
    float nl = dot(n, _TakenMoon.xyz);
    l.moon = min(max(nl, 0.0) * 1.25 + s.thin * saturate(0.35 - nl * 0.5), shadow * 1.4) * smoothstep(0.0, 0.35, s.open) * _TakenMoonLook.x;

    float3 sum = 0.0; l.lamp = 0.0;
    [loop] for (int i = 0; i < LAMPS; i++)
    {
        float4 lamp = _TakenLamp[i], room = _TakenLampRoom[i];
        float3 to = lamp.xyz - p;
        float far = dot(to, to), near = saturate(1.0 - far / max(lamp.w * lamp.w, 1e-4));
        if (near <= 0.0) continue;
        float2 in0 = smoothstep(room.xy - 0.08, room.xy + 0.10, p.xz), in1 = smoothstep(room.zw + 0.08, room.zw - 0.10, p.xz);
        float gets = in0.x * in0.y * in1.x * in1.y * (1.0 - _TakenLampLook[i].w * plan.g) * near * near / (1.0 + far * 0.55);
        if (gets <= 0.0) continue;
        float d = dot(n, to / sqrt(max(far, 1e-3)));
        sum += _TakenLampLook[i].rgb * (gets * (saturate(d) * 0.85 + 0.15 + s.thin * saturate(-d) * 0.5) * lerp(0.4, 1.0, s.open));
    }
    float most = max(sum.r, max(sum.g, sum.b));
    l.lamp = sqrt(most) * 1.1; l.hue = Hue(sum + 1e-4);

    // The lamps all round the ship. Its own hull is lit by the paint, not by this.
    float3 up = _TakenShip.xyz - p; float off = dot(up, up), wide = saturate(1.0 - off / 324.0); up /= sqrt(max(off, 1e-3));
    l.ship = _TakenShip.w * wide * wide * (saturate(dot(n, up)) * 0.85 + 0.15) * 2.1 / (1.0 + off * 0.05) * (1.0 - 0.96 * cover) * s.open;
    up = _TakenFlash.xyz - p; off = dot(up, up);
    l.flash = _TakenFlash.w * saturate(dot(n, up / sqrt(max(off, 1e-3))) * 0.8 + 0.2) / (1.0 + off * 0.22);
    return l;
}

// How far down in the dark a spot is: 1 is black. Eyes made for it see further down.
float TakenDark(Stuff s, Light l, float3 p)
{
    float lit = l.sky * 0.62 + l.moon * 0.8 + l.lamp * 1.1 + l.ship + l.flash + _TakenSky.x * 0.5 + _TakenEyes.x * 0.20;
    return saturate(1.0 - lit) * s.cover + (1.0 - s.open) * (0.62 - 0.22 * saturate(l.lamp + l.moon)) + 0.05 * (Noise(p * 3.1) - 0.5);
}

// How warm something is, 0 to 1, as seen from the ship: cold blue, violet, red, orange, yellow, white. In flat steps, too.
float3 Thermal(float v)
{
    float3 c = lerp(Ink(4, 4, 1), Ink(4, 3, 0), Crisp(v, 0.10));
    c = lerp(c, Ink(3, 4, 0), Crisp(v, 0.19));
    c = lerp(c, Ink(0, 4, 2), Crisp(v, 0.36));
    c = lerp(c, Ink(0, 2, 4), Crisp(v, 0.52));
    c = lerp(c, Ink(0, 0, 3), Crisp(v, 0.70));
    return lerp(c, Ink(0, 0, 0), Crisp(v, 0.88));
}

// Far off everything goes the blue of the sky.
float3 TakenFar(float3 c, float3 p)
{
    float far = length(p - _WorldSpaceCameraPos), k = saturate((far - 26.0) / 90.0);
    return lerp(c, lerp(Ink(3, 2, 0), Ink(1, 2, 2), _TakenSky.x * 0.7), k * 0.62);
}

// Turns what a surface would look like into what this camera makes of it.
float3 TakenSeen(float3 c, Stuff s, float3 p)
{
    // The ring of a heat pulse runs over everything.
    if (_TakenPulse.w > 0.001)
    {
        float gap = length(p.xz - _TakenPulse.xy) - _TakenPulse.z + 0.25 * (Noise(p * 1.9) - 0.5);
        float ring = Crisp(-abs(gap), -0.42), edge = Crisp(-abs(gap), -0.58), wake = Strokes(gap, saturate(1.0 + gap / 3.0) * 0.8, 9.0) * step(gap, 0.0) * step(-3.0, gap);
        c = lerp(c, Ink(0, 4, 1), wake * step(0.05, _TakenPulse.w) * 0.8);
        c = lerp(c, 0.0, edge * step(0.05, _TakenPulse.w));
        c = lerp(c, lerp(Ink(0, 3, 0), Ink(0, 0, 1), Crisp(-abs(gap), -0.16)), ring * step(0.05, _TakenPulse.w));
    }
    if (_TakenEyes.y < 0.001) return c;
    float facing = saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - p))), lum = dot(c, float3(0.3, 0.5, 0.2));
    float cold = 0.02 + 0.20 * lum + 0.05 * facing, hot = s.heat * (0.60 + 0.42 * facing);
    return lerp(c, Thermal(max(cold, hot)), step(0.5, _TakenEyes.y));
}

// Leaves move with the wind, and out of the way of whoever comes through. All in the world's metres.
float3 Swayed(float3 p)
{
    float t = _TakenMoon.w, high = saturate(p.y / 2.3);
    float gust = Noise(float3(p.xz * 0.11 - t * float2(0.50, 0.22), t * 0.1)), k = high * high * (0.05 + 0.22 * gust * gust);
    float3 off = float3(sin(t * 1.7 + p.x * 0.9 + p.z * 0.6) * 0.6 + gust, 0.0, sin(t * 1.3 + p.z * 1.1) * 0.5 + gust * 0.4) * k;
    if (p.y < 3.2)
        [unroll] for (int i = 0; i < 4; i++)
        {
            float2 to = p.xz - _TakenWalk[i].xy;
            float far = length(to), wide = max(_TakenWalk[i].z, 1e-3), near = saturate(1.0 - far / wide);
            near *= near;
            float2 push = to / max(far, 0.05) * (near * high * min(wide, 1.6) * 0.62);
            float shake = _TakenWalk[i].w * near * high;
            off += float3(push.x + sin(t * 23.0 + p.z * 5.0) * 0.07 * shake, -near * high * 0.28 * min(wide, 1.6), push.y + cos(t * 19.0 + p.x * 5.0) * 0.07 * shake);
        }
    return p + off;
}
#endif
