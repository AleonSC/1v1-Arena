// Shared by Ripcord's shaders: how it is drawn. Everything is painted flat and in two tones, as in a cartoon: in the light, or not.
// RipLook.cs says what the tones of a place are. All sums here are done with colours as they look (gamma), not in linear light.
//
// The picture's alpha says what a spot is, for whoever inks it afterwards (RipPage.shader):
//   0 nothing: the sky. 0.06 far off, 0.10 the floor, 0.12 rock, 0.14 dust, 0.18 a blade, 0.22 to 0.46 somebody's clothes: a line where two of those meet
//   0.50 to 0.75 it shines. 0.80 and 0.90 a beast, whose. 1 light drawn over the picture: no lines there
#ifndef RIP_INCLUDED
#define RIP_INCLUDED
#include "UnityCG.cginc"

#define LAMPS 4
#define KFAR 0.06
#define KFLOOR 0.10
#define KROCK 0.12
#define KDUST 0.14
#define KBLADE 0.18
#define KSHINE 0.62

float4 _RipTime;            // the time, the music's beat (0..1), -, which place: 0 the canyon, 1 the volcano
float4 _RipShade;           // rgb: what a colour is multiplied by where no sun gets to. w: how squarely the sun has to fall on something to light it
float4 _RipBright;          // rgb: and where it does
float4 _RipRim, _RipBack;   // light from behind, on whoever plays: its colour, and where it comes from
float4 _RipDark, _RipPale;  // the same two tones for the beasts, who shine a little by themselves
float4 _RipLampAt[LAMPS];   // what else gives light: where, and one over its reach
float4 _RipLamp[LAMPS];     // its colour, and how strong

// A colour or picture as Unity hands it over, back to how it looks.
half3 Eye(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return LinearToGammaSpace(max(c, 0));
    #endif
}

half4 Out(half3 c, half key)
{
    c = saturate(c);
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(c);
    #endif
    return half4(c, key);
}

float Hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 Hash2(float2 p) { float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
float Hash(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }

// Smooth noise, -1 to 1.
float Noise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y) * 2 - 1;
}
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3 - 2 * f);
    float2 o = float2(0, 1);
    float4 x = lerp(float4(Hash(i), Hash(i + o.xyx), Hash(i + o.xxy), Hash(i + o.xyy)), float4(Hash(i + o.yxx), Hash(i + o.yyx), Hash(i + o.yxy), Hash(i + o.yyy)), f.x);
    float2 y = lerp(x.xz, x.yw, f.y);
    return lerp(y.x, y.y, f.z) * 2 - 1;
}

// How far it is to the nearest crack in a floor that is broken into pieces about 1 across.
float Cracks(float2 p)
{
    float2 i = floor(p), f = p - i;
    float a = 9, b = 9;
    [unroll] for (int x = -1; x <= 1; x++)
        [unroll] for (int y = -1; y <= 1; y++)
        {
            float2 c = float2(x, y);
            float d = length(c + Hash2(i + c) - f);
            b = d < a ? a : min(b, d); a = min(a, d);
        }
    return b - a;
}

// 0 below a limit and 1 above it, the edge between them one pixel wide. slope: by how much x changes from one pixel to the next.
float Over(float x, float limit, float slope) { return saturate((x - limit) / max(slope, 1e-5) + 0.5); }
float Over(float x, float limit) { return Over(x, limit, fwidth(x)); }

half3 Screen(half3 a, half3 b) { return 1 - (1 - a) * (1 - saturate(b)); }

// sun: how squarely the sun falls on it, 0 where something is in the way.
half Lit(half sun) { return smoothstep(_RipShade.w, _RipShade.w + 0.05, sun); }

// open: how much of the sky it sees; what is tucked away is darker still.
half3 Toned(half3 base, half lit, half open) { return lerp(base * _RipShade.rgb * (0.80 + 0.20 * smoothstep(0.30, 0.42, open)), base * _RipBright.rgb, lit); }

// The lamps, in bands.
half3 Lamps(half3 c, half3 base, float3 p, half3 n)
{
    [unroll] for (int i = 0; i < LAMPS; i++)
    {
        float3 to = _RipLampAt[i].xyz - p;
        float far = length(to), k = saturate(1 - far * _RipLampAt[i].w), q = k * k * (0.35 + 0.65 * saturate(dot(n, to / max(far, 1e-3)))) * _RipLamp[i].w;
        c = Screen(c, _RipLamp[i].rgb * (0.35 + base * 0.9) * (0.20 * smoothstep(0.10, 0.115, q) + 0.22 * smoothstep(0.34, 0.36, q) + 0.25 * smoothstep(0.9, 0.93, q)));
    }
    return c;
}

// Light from behind, on whoever plays.
half3 Rim(half3 c, half3 n, half3 view)
{
    half k = smoothstep(0.62, 0.70, 1 - saturate(dot(n, view))) * smoothstep(0.10, 0.25, dot(n, _RipBack.xyz));
    return lerp(c, Screen(c, _RipRim.rgb), k * 0.75);
}
#endif
