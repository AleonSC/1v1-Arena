// Shared by Pushover's shaders: the light inside the machine, and what the game tells them. All sums are in linear light, whichever
// way the project is set. One Unity light only casts the shadows; everything else is worked out here.
#ifndef PUSH_INCLUDED
#define PUSH_INCLUDED
#include "UnityCG.cginc"

sampler2D _PushAround;  // the arcade it stands in: Air Hockey's, seen from over a table
sampler2D _PushSides;   // what is painted on the machine's sides, for the coins to mirror
float4 _PushClock;      // time, the beat of the music, how much of a rush it is, how bright the arcade is
float4 _PushRed, _PushBlue;      // the players' colours
float4 _PushStatue;     // where it stands, and how close it is to an edge
float4 _PushHold;       // the magnets (red, blue), how long each has been on
float4 _PushAim;        // where the chutes point (red, blue), how strongly that is shown
float4 _PushFlashAt[6], _PushFlash[6]; // something flashes: where, how far it reaches; its colour

static const float WIDE = 4, LONG = 8.5, END = 11.4;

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
half3 Calm(half3 c) { return c / (1 + max(c.r, max(c.g, c.b)) * 0.16); }

half4 Out(half3 c, half a)
{
    c = min(c, 6);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return half4(c, a);
}

// The arcade in some direction, the blurrier the higher lod is.
half3 Arcade(float3 r, float lod)
{
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    half3 c = tex2Dlod(_PushAround, float4(uv, 0, lod)).rgb;
    return c * c * 6 * _PushClock.w;
}

// The chain of lamps runs round: each is brightest once in a while. of: 0 to 1 along it.
half Chain(half of)
{
    half on = frac(of - _PushClock.x * lerp(0.7, 1.9, _PushClock.z));
    return 0.30 + 1.0 * smoothstep(0.45, 0.0, on) + 0.5 * _PushClock.y;
}

// A long lamp under the beam on one side, as seen in something smooth.
half Tube(float3 p, float3 r, float side, half rough)
{
    float2 to = float2(side * 5.0 - p.x, 6.3 - p.y), way = r.xy;
    float l = dot(way, way) + 1e-5, t = dot(to, way) / l;
    float off = abs(to.x * way.y - to.y * way.x) / sqrt(l * dot(to, to)), z = p.z + r.z * max(t, 0);
    float wide = 0.035 + rough * 0.40;
    return t > 0 ? exp(-off * off / (wide * wide)) * smoothstep(13.5, 9, abs(z)) * 0.10 / (wide + 0.02) : 0;
}

// What a mirror at p shows in direction r.
half3 Mirrored(float3 p, float3 r, half rough)
{
    half3 c = Arcade(normalize(r + float3(0, 0.12, 0)), 1.5 + rough * 6);
    // Its sides: they lean out a little
    float s = r.x < 0 ? -1 : 1, t = (4.75 - s * p.x) / max(s * r.x, 1e-3);
    float3 at = p + r * t;
    half on = smoothstep(0.3, 1.2, at.y) * smoothstep(6.6, 5.6, at.y) * smoothstep(12.4, 11, abs(at.z));
    half3 side = Lin(tex2Dlod(_PushSides, float4(0.5 - s * at.z / 22.8, (at.y - 0.6) / 5.4, 0, 2.5 + rough * 6)).rgb);
    c = lerp(c, side * 0.62, on);
    // Down there are only more coins, and the table
    c = lerp(c, half3(0.16, 0.075, 0.05), smoothstep(0.05, -0.35, r.y));
    return c + half3(1.0, 0.86, 0.62) * (Tube(p, r, -1, rough) + Tube(p, r, 1, rough)) * (1.5 + 0.5 * _PushClock.y);
}

struct Stuff { half3 paint; half smooth, metal, open; };

// shade: what the shadows leave of the light from above.
half3 Lit(Stuff s, float3 p, half3 n, half3 v, half shade)
{
    half rough = 1 - s.smooth, facing = saturate(dot(n, v));
    half3 spec = lerp(half3(0.04, 0.04, 0.04), s.paint, s.metal), diff = s.paint * (1 - s.metal) * 0.96;
    half open = s.open, up = n.y * 0.5 + 0.5;

    // From above, softly; from the sides what their paint throws back; the ends in the players' colours
    half red = saturate(0.5 - p.z / 17), blue = 1 - red;
    half3 key = normalize(half3(0.30, 1.0, -0.12));
    half3 light = half3(1.0, 0.93, 0.80) * 1.55 * saturate(dot(n, key)) * shade;
    light += (half3(0.24, 0.17, 0.34) + half3(0.34, 0.26, 0.20) * up) * open;
    light += half3(0.55, 0.34, 0.12) * saturate(abs(n.x) * 0.9 - 0.1) * open * 0.6;
    light += (_PushRed.rgb * red * red * saturate(0.4 - n.z * 0.8) + _PushBlue.rgb * blue * blue * saturate(0.4 + n.z * 0.8)) * 0.55 * open;

    half3 shine = 0;
    for (int k = 0; k < 6; k++)
    {
        float3 to = _PushFlashAt[k].xyz - p; float far = dot(to, to), reach = _PushFlashAt[k].w;
        half near = saturate(1 - far / (reach * reach + 1e-3)); near *= near;
        to *= rsqrt(far + 1e-3);
        light += _PushFlash[k].rgb * near * (0.25 + 0.75 * saturate(dot(n, to))) * open;
        shine += _PushFlash[k].rgb * near * pow(saturate(dot(reflect(-v, n), to)), 6 + 60 * s.smooth * s.smooth) * 1.5;
    }

    half3 c = diff * light;
    half3 tint = lerp(spec, saturate(s.smooth + s.metal).xxx, pow(1 - facing, 5) * (1 - rough * 0.8));
    half shut = lerp(open, 1, 0.12) * lerp(0.55, 1, shade);
    c += tint * (Mirrored(p, reflect(-v, n), rough) * shut + shine * open + light * s.metal * 0.22);
    // One lamp from behind you, small and hard
    half3 h = normalize(key + v);
    c += tint * pow(saturate(dot(n, h)), 12 + 700 * s.smooth * s.smooth * s.smooth) * (0.4 + 7 * s.smooth * s.smooth) * shade * open;
    return c;
}

// Where the chutes point: a stripe of light in the player's colour, brightest right in front of them.
half3 Aimed(float3 p)
{
    half a = smoothstep(0.62, 0.50, abs(p.x - _PushAim.x)) * saturate((1.5 - p.z) / 10) * _PushAim.z;
    half b = smoothstep(0.62, 0.50, abs(p.x - _PushAim.y)) * saturate((1.5 + p.z) / 10) * _PushAim.w;
    half run = 0.75 + 0.25 * sin(p.z * 3 - _PushClock.x * 9), back = 0.75 + 0.25 * sin(p.z * 3 + _PushClock.x * 9);
    return _PushRed.rgb * a * run + _PushBlue.rgb * b * back;
}
#endif
