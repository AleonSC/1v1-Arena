// Shared by Hush's shaders: the light of the station and the carriage, which was worked out in Blender (Art/Hush/light.py).
// All sums here are in linear light, whichever way the project is set.
#ifndef HUSHED_INCLUDED
#define HUSHED_INCLUDED
#include "UnityCG.cginc"

sampler2D _HushLight, _HushTrainLight;    // the light on what never moves, by its second texture coordinates
sampler2D _HushAir;                       // the light at chest height: 20.8 x 45 m of platform
sampler2D _HushAround, _HushTrainAround;  // all round from (4.6, 1.7, 0), and from the middle of the carriage

float4 _HushLamps[16];   // the globes: where, and how bright each still is, 0 to 1
float4 _HushMood;        // x: how bright the station is; y: 1 = everybody is on the train; z: how bright the carriage is; w: seconds
float4 _HushTrain;       // a train beside the platform: x: its side, y: the middle of it, z: half its length, w: how much its windows light up
float4 _HushAboard;      // where the carriage of the ride is
float4 _HushFlash;       // sparks and muzzles: where, and how bright
float _HushMine;         // whose eyes are being drawn: 1 or 2

// The opening film's own (HushFilmView). All 0 while the game is played.
float4 _HushCut;         // x: nothing of the station above this height, y: nor of the lamps (0: all of it)
float _HushCloser;       // so many metres less haze
float _HushCalm, _HushMatte; // that much less rim light on people; that much less shine on the station and on glass
float _HushBoth;         // both scarves stand out
float4 _HushKeyAt, _HushKey; // a light of its own on whoever is filmed
float _Cuttable;         // said by each renderer: 1 the station, 2 a lamp

// Seen from above, what is in the way is left out.
void Cut(float3 p)
{
    float top = _Cuttable > 1.5 ? _HushCut.y : _Cuttable > 0.5 ? _HushCut.x : 0;
    if (top > 0) clip(top - p.y);
}

// How far off something counts as, for the haze.
float Far(float3 p) { return max(distance(_WorldSpaceCameraPos, p) - _HushCloser, 0); }

static const float TOP = 6; // the brightest light the pictures hold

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

// How bright a colour or a light looks.
half Bright(half3 c) { return dot(c, half3(0.2126, 0.7152, 0.0722)); }

// Last train at night: the dark goes blue-green, what the lamps reach goes amber, and the distance is lost in haze. The numbers
// were picked on screen, so the sums are done in screen colours; c comes and goes linear. lit: the light that falls there;
// far: metres from the eye; how: how much of all this (less in a carriage that has lost its lights); people: they keep a bit
// more of their own colour, so that a red scarf and a blue one stay about as easy to see.
half3 Night(half3 c, half lit, float far, half how, half people)
{
    half3 g = LinearToGammaSpace(c);
    half3 tint = lerp(half3(0.22, 0.42, 0.62), half3(1.28, 0.98, 0.62), saturate((lit - 0.42) * 1.5));
    half grey = Bright(tint);
    tint = lerp(tint, half3(grey, grey, grey), 0.35 * people);
    grey = Bright(g);
    half3 n = pow(max(lerp(g, half3(grey, grey, grey), 0.25) * tint - 0.02, 0.0), half3(1.18, 1.18, 1.18));
    n = lerp(g, max(n, g * 0.3), how);
    // What is right under a lamp levels off instead of burning out, and keeps its colour: only the lamps themselves are white.
    half peak = max(n.r, max(n.g, n.b));
    n *= peak > 0.6 ? (0.6 + 0.32 * (1.0 - exp((0.6 - peak) / 0.32))) / peak : 1.0;
    n = lerp(n, half3(0.07, 0.13, 0.17), clamp((far - 8.0) / 28.0, 0.0, 0.55) * how);
    return GammaToLinearSpace(saturate(n));
}

// How much of it there is on the train: much less once the lights are out, or nobody would see a thing.
half Gloom() { return _HushMood.y > 0.5 ? lerp(0.35, 1.0, saturate(_HushMood.z)) : 1.0; }

half3 Flash(float3 p, half3 n)
{
    float3 to = _HushFlash.xyz - p;
    float d = dot(to, to);
    return half3(1, 0.75, 0.45) * _HushFlash.w * saturate(dot(n, to * rsqrt(max(d, 0.01))) * 0.7 + 0.3) / (0.3 + d);
}

// Which way the globes' light comes from at p; w: how much of it is left once some have been shot.
float4 Globes(float3 p)
{
    float3 way = float3(0, 0.02, 0);
    float on = 0, all = 0;
    for (int i = 0; i < 16; i++)
    {
        float3 to = _HushLamps[i].xyz - p;
        float k = rsqrt(dot(to, to) + 0.5), w = k * k * k;
        way += to * (k * w * _HushLamps[i].w);
        on += w * _HushLamps[i].w; all += w;
    }
    return float4(normalize(way), on / all);
}

// What a passing train's windows throw on the platform: stripes that run along with it.
half3 Windows(float3 p, half3 n)
{
    float in_ = saturate((p.x * _HushTrain.x - 0.5) / 6.1), along = p.z - _HushTrain.y;
    float far = smoothstep(_HushTrain.z + 2, _HushTrain.z - 2, abs(along));
    float bars = lerp(0.75, 0.45 + 0.55 * smoothstep(-0.3, 0.5, sin(along * 1.5708)), _HushTrain.w > 1.01 ? 1 : 0);
    return half3(0.75, 0.86, 1) * (0.62 * min(_HushTrain.w, 1.4) * in_ * in_ * far * bars * (0.45 + 0.55 * saturate(n.x * _HushTrain.x * 0.8 + n.y * 0.4)));
}

half3 Station(half3 baked, float3 p, half3 n, float left)
{
    return baked * (half3(1.02, 1.1, 1.26) * (1.25 * _HushMood.x * lerp(0.13, 1, left))) + Windows(p, n) + Flash(p, n); // the eye gets used to yellow light
}

half3 Read(sampler2D map, float2 uv) { half3 c = tex2D(map, uv).rgb; return c * c * TOP; }

// The light on somebody in the carriage, under its one long lamp.
half3 Aboard(float3 p, half3 n)
{
    half up = n.y * 0.5 + 0.5;
    half low = lerp(0.3, 1.0, smoothstep(0.15, 1.55, p.y)); // it's packed: little of it gets down between them
    return half3(0.9, 0.97, 1.05) * (_HushMood.z * low * (0.34 + 0.95 * up * up)) + half3(1.0, 0.62, 0.3) * (0.05 * (1.0 - _HushMood.z)) + Flash(p, n);
}

// The light on whoever and whatever moves.
half3 AirLight(float3 p, half3 n, float4 from)
{
    if (_HushMood.y > 0.5) return Aboard(p, n);
    half3 c = tex2Dlod(_HushAir, float4(p.x / 20.8 + 0.5, p.z / 45 + 0.5, 0, 0)).rgb;
    c *= c * TOP;
    half lamp = saturate(dot(n, from.xyz) * 0.72 + 0.28) / (from.y * 0.72 + 0.28);
    half3 light = c * (0.5 + 0.85 * lamp) + c * half3(0.2, 0.17, 0.12) * saturate(0.5 - n.y * 0.5); // and what the floor throws back
    return Station(light, p, n, from.w);
}

// What a mirror at p shows in direction r, blurrier the higher lod is. Nobody is in it.
half3 Around(float3 p, float3 r, float lod, bool inside)
{
    float3 lo = inside ? float3(-1.22, 0, -5.95) : float3(-10.2, -1.1, -22.3), hi = inside ? float3(1.22, 2.33, 5.95) : float3(10.2, 3.9, 22.3);
    float3 eye = inside ? float3(0, 1.5, 0) : float3(4.6, 1.7, 0);
    if (inside) p -= _HushAboard.xyz;
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - eye);
    float4 uv = float4(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5, 0, lod);
    half3 c = inside ? tex2Dlod(_HushTrainAround, uv).rgb : tex2Dlod(_HushAround, uv).rgb;
    return c * c * TOP * (inside ? _HushMood.z : _HushMood.x * 1.2);
}
#endif
