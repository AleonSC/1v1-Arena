// Shared by Redline's shaders. It's a comic: everything is laid down in flat colours, with dots where light turns to shade.
// Colours here are as picked by eye (sRGB) until Print, which knows how the project keeps them. Alpha isn't how solid something
// is: it's a key that StripPage.shader finds the outlines by. Where it jumps, there's ink. 0 is for what shines: that's never inked over.
#ifndef STRIP_INCLUDED
#define STRIP_INCLUDED
#include "UnityCG.cginc"

sampler2D _StripLight;  // the light on the ground, all along the strip, worked out in Blender (Art/Redline/light.py): see LitAt. Each place has its own
float4 _StripCars[2];   // both cars: x and z of the nose, how bright their headlights are, how bright their tail lights
float4 _StripGlow[2];   // the light under each car (rgb), and the flash of its exhausts
float4 _StripTree;      // what the start lights throw on everything near (rgb)
float4 _StripBeat;      // beats since green, 1 on every beat and less until the next, how many pixels apart the dots are, and seconds

// Where it is: Looks.txt has all of these for each place.
float4 _StripSky0, _StripSky1, _StripSky2, _StripSky3, _StripSky4, _StripSky5; // the sky in six bands, from the ground up; w: how high up each begins
float4 _StripCloud0, _StripCloud1, _StripCloud2, _StripCloud3; // clouds: away from the sun and towards it, then their undersides. Cloud0.w: how many more
float4 _StripBall;      // sun or moon: how far to the right and up, how big; and 0: striped, 1: whole, 2: a crescent
float4 _StripHalo;      // the ring round it; w: how much bigger that is
float4 _StripBall0, _StripBall1, _StripBall2; // the sun low, high, and its stripes
float4 _StripRay;       // what its rays add to the sky; w: how much of them there is
float4 _StripNight;     // how many stars, and how much of a northern light
float4 _StripShade, _StripMiddle, _StripBright; // what dark, middling and bright do to a colour; Bright.w is added
float4 _StripFar0, _StripFar1; // the colour of what is far away: behind, and ahead. w: how much of it at most, and how soon
float4 _StripLand0, _StripLand1; // the ground beside the road; w: how many strokes of the pen on it, and pebbles
float4 _StripTar0, _StripTar1;   // the road. Tar1.w: how many cracks
float4 _StripLine0, _StripLine1; // its lines: at the sides, and down the middle
float4 _StripSea, _StripSea0, _StripSea1; // Sea.x: left of there is water, if Sea.y is 1. And its colours
float4 _StripPetal;     // what lies about; w: how much
float4 _StripDay;       // light on the ground without any lamps, and out where there are none; how much headlights still do; and 1 for a wet street with paving beside it
float4 _StripRim;       // the light along the edges of the cars

static const float TOP = 4;                                   // the brightest light the pictures and vertices hold
static const float3 SUN = float3(0.0349, 0, 0.99939);         // nearly at the end of the road, half gone
static const float4 ALONG = float4(-72, 768, 64, 0);          // Light.png: from z, over so many metres, how wide
static const float2 AGAIN = float2(360, 240);                 // from here on the strip repeats what was so many metres before: see StripLook.cs

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
}
half4 Print(half3 c, half key) { return half4(Lin(saturate(c)), key); }

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

half Grey(half3 c) { return dot(c, half3(0.30, 0.59, 0.11)); }
// The same colour, but louder.
half3 Loud(half3 c, half much) { return max(0, lerp(Grey(c).xxx, c, much)); }

// Printer's dots, slanted. at: the pixel. much: 0 none, 1 solid.
half Dots(float2 at, half much, float wide)
{
    float2 p = float2(at.x + at.y, at.x - at.y) * (4.443 / wide), c = cos(p);
    half ridge = (c.x + c.y) * 0.25 + 0.5;
    return saturate((ridge - 1 + much) * wide * 0.42 + much) * step(0.004, much);
}
half Dots(float2 at, half much) { return Dots(at, much, max(_StripBeat.z, 3)); }

// Three tones of one colour. light: 0 none, 1 plenty.
half3 Cel(half3 own, half light, float2 at)
{
    half a = Dots(at, saturate((light - 0.17) / 0.16)), b = Dots(at, saturate((light - 0.52) / 0.20));
    return lerp(lerp(own * _StripShade.rgb, own * _StripMiddle.rgb, a), own * _StripBright.rgb + _StripBright.w, b);
}

// What the outlines are found by: how far away something is, and near by which way it faces too. The sky is 1.
half Key(float3 p, half3 n)
{
    float far = length(p - _WorldSpaceCameraPos);
    return 0.02 + 0.80 * saturate(log2(1 + far) / 9.6) + 0.15 * (dot(n, half3(0.55, 0.80, -0.25)) * 0.5 + 0.5) * saturate(1.3 - far / 55);
}

// The sky: flat bands with dots between them. d: which way, at: the pixel.
half3 Sky(float3 d, float2 at)
{
    float flat = max(length(d.xz), 1e-4), k = dot(d.xz, SUN.xz) / flat * 0.5 + 0.5, h = d.y + (1 - k) * 0.16;
    half3 c = _StripSky0.rgb;
    c = lerp(c, _StripSky1.rgb, Dots(at, saturate((h - _StripSky1.w) / 0.045)));
    c = lerp(c, _StripSky2.rgb, Dots(at, saturate((h - _StripSky2.w) / 0.055)));
    c = lerp(c, _StripSky3.rgb, Dots(at, saturate((h - _StripSky3.w) / 0.070)));
    c = lerp(c, _StripSky4.rgb, Dots(at, saturate((h - _StripSky4.w) / 0.090)));
    return lerp(c, _StripSky5.rgb, Dots(at, saturate((h - _StripSky5.w) / 0.120)));
}

// What is far away takes the colour of the air.
half3 Air(half3 c, float3 p)
{
    float3 to = p - _WorldSpaceCameraPos; float far = length(to);
    half toward = saturate(to.z / max(far, 1e-3) * 0.5 + 0.5);
    return lerp(c, lerp(_StripFar0.rgb, _StripFar1.rgb, toward * toward), _StripFar0.w * (1 - exp(-pow(far * _StripFar1.w, 1.35))));
}

// The light on the ground there, 0 to 1 and more. blur: 0 for the ground itself, 4 or so for what stands on it.
half LitAt(float2 xz, float blur)
{
    float z = xz.y > AGAIN.x ? xz.y - AGAIN.y : xz.y;
    float2 uv = float2((z - ALONG.x) / ALONG.y, xz.x / ALONG.z + 0.5);
    half3 c = tex2Dlod(_StripLight, float4(uv, 0, blur)).rgb;
    float2 edge = min(uv, 1 - uv) * float2(40, 10);
    return lerp(_StripDay.y, Grey(c) * 1.05, saturate(min(edge.x, edge.y)));
}

// Light that moves: the cars' headlights and tail lights, their exhausts, and the start lights. rgb, and how much of it.
half4 Moving(float3 p, float3 n)
{
    half3 sum = 0;
    for (int i = 0; i < 2; i++)
    {
        float4 car = _StripCars[i];
        float3 d = p - float3(car.x, 0.46, car.y);
        if (d.z > 0.05)
        {
            float far = length(d); float3 w = d / far;
            half cone = smoothstep(0.50, 0.03, abs(w.x)) * smoothstep(0.045, -0.015, w.y);
            sum += half3(1.0, 0.95, 0.68) * (_StripDay.z * car.z * 1.7 * cone * saturate(dot(n, -w) * 7) / (1 + far * far * 0.0035));
        }
        d.z += 4.6; // the back
        float r2 = dot(d, d);
        half behind = saturate(0.35 - d.z * 0.6), lit = saturate(dot(n, -d) / sqrt(r2 + 0.01) + 0.25);
        sum += half3(1.0, 0.16, 0.12) * (_StripDay.z * car.w * 0.9 * behind * lit / (0.6 + r2 * 0.55));
        sum += half3(1.0, 0.62, 0.16) * (_StripGlow[i].w * 5 * saturate(0.6 - d.z * 0.6) * lit / (0.5 + r2 * 0.35));
    }
    float3 t = p - float3(0, 2.4, 8);
    sum += _StripTree.rgb * saturate(dot(n, -t) / length(t) + 0.3) * 9 / (3 + dot(t, t));
    half most = max(sum.r, max(sum.g, sum.b));
    return half4(sum / max(most, 1e-3), most);
}
half3 Throw(half3 c, half3 own, half4 moving, float2 at) { return lerp(c, (own * 0.35 + 0.65) * moving.rgb, 0.8 * Dots(at, saturate(moving.a * 1.3 - 0.12))); }
#endif
