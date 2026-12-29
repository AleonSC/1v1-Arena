// Shared by Moonshadow's shaders: a village lit by the moon and by paper lanterns, as the first PlayStation would have drawn it.
//
// The picture is made of large dots (_MoonPixel of the screen's own; MoonScreen.shader puts them together and takes away colours).
// Corners jump from dot to dot, textures are dots too and slide about on what they are on, and the night swallows what is far off.
//
// The moon is Unity's own light, with its shadow map. Paper doesn't cast into that, because light does come through paper.
// The lanterns are worked out here, spot by spot: every room is a box, and _MoonWalls says for each metre of its walls what
// comes through there (nothing, paper, an open door). Whoever is in the way is a handful of rods, and throws a shadow of them:
// on the floor, on the wall, and on the paper, where it can be seen from the other side. MoonLight.cs sets the globals.
#ifndef MOON_INCLUDED
#define MOON_INCLUDED
#include "UnityCG.cginc"

#define MOON_LAMPS 28 // the lanterns, and three more for what flares up for a moment
#define MOON_ROOMS 16
#define MOON_BODIES 4
#define MOON_RODS 14

float4 _MoonWay;                  // xyz: towards the moon, w: time
float4 _MoonMood;                 // x: exposure, y: wind, z: how low anything falls, w: 1 where it snows
float _MoonStorey;                // where upstairs begins
float _MoonPixel;                 // how many of the screen's own pixels a dot of the picture is wide
float4 _MoonLampAt[MOON_LAMPS];   // where it hangs, w: how strongly it burns
float4 _MoonLampIn[MOON_LAMPS];   // its room (-1: out in the open), how far it gets
float4 _MoonRoomLo[MOON_ROOMS];   // corner, w: how much light goes round in there
float4 _MoonRoomHi[MOON_ROOMS];   // corner, w: where the roof is the ceiling, 1 if its ridge runs along x, 2 if along z
float4 _MoonRoof[MOON_ROOMS];     // that roof: where its ridge is, how far it goes to either side, how high it starts, how steep it is
float4 _MoonBody[MOON_BODIES];    // a ball round somebody; w: how big, 0 for nobody
float4 _MoonRodA[MOON_BODIES * MOON_RODS]; // one end of a rod, w: how thick
float4 _MoonRodB[MOON_BODIES * MOON_RODS]; // the other
sampler2D _MoonRooms;             // per square metre: which room that is, on the ground (r) and upstairs (g)
sampler2D _MoonWalls;             // per metre of a room's walls: r paper, g open, b where the paper begins, a lattice

static const float3 MoonShineColor = float3(0.54, 0.68, 1.0) * 0.34;
static const float3 MoonLampColor = float3(1.0, 0.52, 0.19);
static const float3 MoonNight = float3(0.009, 0.010, 0.034); // what everything far off turns into

// ---------------------------------------------------------------- corners and textures

/// Corners only ever lie on whole dots of the picture. Not in the moon's shadow map, which nobody looks at.
float4 MoonSnap(float4 pos)
{
    if (UNITY_MATRIX_P[3][3] > 0.5 || pos.w < 0.05) return pos;
    float2 dots = _ScreenParams.xy * 0.5 / max(_MoonPixel, 1.0);
    pos.xy = floor(pos.xy / pos.w * dots + 0.5) / dots * pos.w;
    return pos;
}

/// Textures run nearly straight across the picture, whichever way the wall they are on goes away from it: the machine knew no
/// better. (1 for the power would be as wrong as it really was, 0 is right.) The first half of that; the second is MoonUv.
float3 MoonFlat(float2 uv, float4 pos) { float k = pow(max(pos.w, 0.6), 0.6); return float3(uv * k, k); }
float2 MoonUv(float3 q) { return q.xy / q.z; }

/// A texture, dot by dot, in the size that suits the dots of the picture.
float4 MoonDots(sampler2D from, float2 uv) { float k = max(_MoonPixel, 1.0) * 0.8; return tex2Dgrad(from, uv, ddx(uv) * k, ddy(uv) * k); }

// ---------------------------------------------------------------- noise

float MoonHash(float2 p)
{
    float3 q = frac(float3(p.x, p.y, p.x) * 0.1031);
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}

float MoonNoise(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(MoonHash(i), MoonHash(i + float2(1.0, 0.0)), f.x), lerp(MoonHash(i + float2(0.0, 1.0)), MoonHash(i + float2(1.0, 1.0)), f.x), f.y);
}

float MoonFbm(float2 p)
{
    float s = MoonNoise(p) * 0.5; p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6);
    s += MoonNoise(p) * 0.25; p = float2(p.x * 1.6 - p.y * 1.2, p.x * 1.2 + p.y * 1.6);
    return (s + MoonNoise(p) * 0.125) / 0.875;
}

// ---------------------------------------------------------------- colour

float3 MoonLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

/// A colour from a texture, as light.
float3 MoonTex(float3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return MoonLinear(c);
    #else
    return c;
    #endif
}

/// Light to screen colour, bright things rolled off.
float3 MoonOut(float3 light)
{
    light *= _MoonMood.x;
    float peak = max(light.r, max(light.g, light.b));
    // Each colour by itself would turn a flame white, and all by the brightest one would leave it as flat as paint: a good part of each.
    float top = peak * (2.51 * peak + 0.03) / (peak * (2.43 * peak + 0.59) + 0.14);
    float3 c = light * (2.51 * light + 0.03) / (light * (2.43 * light + 0.59) + 0.14);
    c = saturate(lerp(c, light * (top / max(peak, 1e-4)), 0.75));
    #ifdef UNITY_COLORSPACE_GAMMA
    return pow(max(c, 0.0), 0.4545);
    #else
    return c;
    #endif
}

// ---------------------------------------------------------------- the night

/// The sky without stars; also what comes back from anything that shines.
float3 MoonSky(float3 d)
{
    float up = saturate(d.y);
    float3 c = lerp(MoonNight * 1.35, float3(0.0045, 0.005, 0.020), 1.0 - pow(1.0 - up, 2.2));
    float near = saturate(dot(d, _MoonWay.xyz) * 0.5 + 0.5);
    return c + float3(0.03, 0.036, 0.08) * (pow(near, 9.0) * 0.5 + pow(near, 60.0) * 0.8);
}

/// What is far off goes into the night, evenly from one distance to another.
float3 MoonAir(float3 c, float3 p) { return lerp(c, MoonNight, saturate((length(p - _WorldSpaceCameraPos) - 11.0) / 41.0) * 0.94); }

// ---------------------------------------------------------------- rooms

/// The room at a spot, or -1. Ask a little way off the wall something stands at.
int MoonRoom(float3 p)
{
    float2 at = (floor(p.xz) + float2(28.5, 22.5)) / float2(56.0, 44.0);
    if (any(at < 0.0) || any(at > 1.0)) return -1;
    float2 t = tex2Dlod(_MoonRooms, float4(at, 0.0, 0.0)).rg;
    int r = (int)floor((p.y > _MoonStorey ? t.g : t.r) * 255.0 + 0.5) - 1;
    if (r < 0) return -1;
    // A room without a ceiling ends at the roof.
    float kind = _MoonRoomHi[r].w;
    float4 roof = _MoonRoof[r];
    if (kind > 0.0 && p.y > roof.z + roof.w * (roof.y - abs((kind > 1.5 ? p.x : p.z) - roof.x))) return -1;
    return p.y < _MoonRoomLo[r].y - 0.15 || p.y > _MoonRoomHi[r].y + 0.12 ? -1 : r;
}

/// How much light gets out of a room from p on its way. at: where it goes out.
float MoonThrough(int r, float3 p, float3 way, bool moon, out float3 at)
{
    float3 w = float3(abs(way.x) < 1e-4 ? 1e-4 : way.x, abs(way.y) < 1e-4 ? 1e-4 : way.y, abs(way.z) < 1e-4 ? 1e-4 : way.z);
    float3 lo = _MoonRoomLo[r].xyz, hi = _MoonRoomHi[r].xyz;
    float3 t = max(((w > 0.0 ? hi : lo) - p) / w, 0.0);
    float side = min(t.x, t.z);
    at = p + way * min(side, t.y);
    if (t.y < side) return 0.0;
    bool x = t.x < t.z;
    float u = x ? at.z - lo.z : at.x - lo.x, h = at.y - lo.y;
    float row = r * 4 + (x ? (way.x > 0.0 ? 1.0 : 0.0) : (way.z > 0.0 ? 3.0 : 2.0));
    float4 wall = tex2Dlod(_MoonWalls, float4((floor(u) + 0.5) / 16.0, (row + 0.5) / 64.0, 0.0, 0.0));
    if (h > 1.97 || h < 0.02) return 0.0;
    float paper = wall.r * step(wall.b * 2.0, h);
    // The bars of a lattice throw their own shadow in the moon's map.
    float bars = moon ? 1.0 : 0.25 + 0.75 * smoothstep(0.2, 0.32, abs(frac(u * 8.0) - 0.5));
    float lattice = wall.a * step(0.8, h) * bars;
    return saturate(max(wall.g, max(paper, lattice)));
}

/// How much of a lamp's light in room q gets to p in room r, for the walls in between.
float MoonReach(int q, float3 lamp, int r, float3 p)
{
    if (q == r) return 1.0;
    float3 way = p - lamp, at = lamp, step1 = normalize(way) * 0.15;
    float got = 1.0;
    int now = q;
    for (int i = 0; i < 2; i++)
    {
        if (now < 0 || now == r || got < 0.01) break;
        got *= MoonThrough(now, at, way, false, at);
        at += step1;
        now = MoonRoom(at);
    }
    if (now != r && r >= 0 && got > 0.01) got *= MoonThrough(r, p, -way, false, at);
    return got;
}

/// The same for the moon. Roofs and solid walls are in its shadow map.
float MoonInto(int r, float3 p)
{
    float3 at = p;
    float got = 1.0;
    for (int i = 0; i < 2; i++)
    {
        if (r < 0 || got < 0.01) break;
        got *= MoonThrough(r, at, _MoonWay.xyz, true, at);
        at += _MoonWay.xyz * 0.15;
        r = MoonRoom(at);
    }
    return got;
}

// ---------------------------------------------------------------- shadows

/// How much of a lamp of some size can be seen from p past whoever is about. own: a body that is not in its own light.
float MoonShade(float3 p, float3 lamp, float size, int own)
{
    float3 d = lamp - p;
    float far = length(d), lit = 1.0;
    d /= far;
    for (int b = 0; b < MOON_BODIES; b++)
    {
        float4 ball = _MoonBody[b];
        if (ball.w <= 0.0 || b == own) continue;
        float t = clamp(dot(ball.xyz - p, d), 0.0, far), wide = ball.w + size;
        float3 off = p + d * t - ball.xyz;
        if (dot(off, off) > wide * wide) continue;
        for (int i = b * MOON_RODS; i < b * MOON_RODS + MOON_RODS; i++)
        {
            float4 a = _MoonRodA[i];
            float3 along = _MoonRodB[i].xyz - a.xyz, from = a.xyz - p;
            float aa = dot(along, along) + 1e-5, ad = dot(along, d);
            float s = saturate((ad * dot(from, d) - dot(from, along)) / max(aa - ad * ad, 1e-5));
            float3 x = a.xyz + along * s;
            float k = clamp(dot(x - p, d), 0.0, far), soft = size * k / far + 0.004;
            lit = min(lit, smoothstep(a.w - soft, a.w + soft, length(p + d * k - x)));
        }
    }
    return lit;
}

// ---------------------------------------------------------------- light

struct MoonMatter
{
    float3 paint; // linear
    float3 normal;
    float shine;  // steel: 1
    float ao;     // how open it is to all sides
};

float MoonGloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float nh = saturate(dot(n, h)), lh = saturate(dot(l, h)), a = rough * rough;
    float d = nh * nh * (a * a - 1.0) + 1.00001;
    return min(a * a / (d * d * max(0.1, lh * lh) * (rough * 4.0 + 2.0)), 24.0);
}

/// How brightly a lamp shines at a distance.
float MoonFall(float far, float reach)
{
    float k = far / reach, w = saturate(1.0 - k * k * k * k);
    return w * w / (far * far + 0.7);
}

/// The light that falls on a side of something, without what shines back: all the lamps, the moon, and what goes round.
float3 MoonFalling(float3 p, float3 n, int room, float moon, float ao, int own)
{
    float3 sum = MoonShineColor * (moon * saturate(dot(n, _MoonWay.xyz)));
    for (int i = 0; i < MOON_LAMPS; i++)
    {
        float4 lamp = _MoonLampAt[i], about = _MoonLampIn[i];
        float3 d = lamp.xyz - p;
        float far = dot(d, d);
        if (lamp.w <= 0.0 || far > about.y * about.y) continue;
        far = sqrt(far);
        float face = saturate(dot(n, d) / far * 0.9 + 0.1);
        if (face <= 0.0) continue;
        float got = MoonReach((int)about.x, lamp.xyz, room, p);
        if (got <= 0.01) continue;
        sum += MoonLampColor * (lamp.w * MoonFall(far, about.y) * face * got * MoonShade(p, lamp.xyz, 0.075, own));
    }
    if (room >= 0) sum += (MoonLampColor * float3(1.0, 1.15, 1.35) * _MoonRoomLo[room].w * (0.8 + 0.2 * n.y) + float3(0.013, 0.015, 0.029)) * ao;
    else sum += lerp(float3(0.022, 0.025, 0.050), float3(0.055, 0.066, 0.150), n.y * 0.5 + 0.5) * ao;
    return sum;
}

/// All the light that comes back from a spot. moon: how much of the moon its shadow map lets through. Only steel shines.
float3 MoonLit(MoonMatter m, float3 p, float3 v, float moon, int own)
{
    float3 at = p + m.normal * 0.1;
    int room = MoonRoom(at);
    moon *= room >= 0 ? MoonInto(room, at) : 1.0;
    float3 light = m.paint * MoonFalling(at, m.normal, room, moon, m.ao, own);
    if (m.shine <= 0.0) return light;
    float3 back = MoonShineColor * (moon * MoonGloss(m.normal, v, _MoonWay.xyz, 0.4));
    for (int i = 0; i < MOON_LAMPS; i++)
    {
        float4 lamp = _MoonLampAt[i], about = _MoonLampIn[i];
        float3 d = lamp.xyz - at;
        float far = dot(d, d);
        if (lamp.w <= 0.0 || far > about.y * about.y * 0.5 || (int)about.x != room) continue;
        far = sqrt(far);
        back += MoonLampColor * (lamp.w * MoonFall(far, about.y) * MoonGloss(m.normal, v, d / far, 0.4));
    }
    return light + back * m.paint * m.shine;
}

float4 MoonEnd(float3 light, float3 p, float a) { return float4(MoonOut(MoonAir(light, p)), a); }

// ---------------------------------------------------------------- the ninja's bones

#ifdef MOON_NINJA
float4x4 _Bones[24]; // MoonBody.Count

struct MoonCorner
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    float2 bones : TEXCOORD1;  // which two
    float2 weigh : TEXCOORD2;  // how much of the second, and how much of the player's colour
    float4 color : COLOR;
};

/// Bends a corner to where it is now. The renderer itself stays at the origin.
void MoonBend(inout MoonCorner v)
{
    int a = (int)(v.bones.x + 0.5), b = (int)(v.bones.y + 0.5);
    float4 p = float4(v.vertex.xyz, 1.0);
    v.vertex = float4(lerp(mul(_Bones[a], p).xyz, mul(_Bones[b], p).xyz, v.weigh.x), 1.0);
    v.normal = normalize(lerp(mul((float3x3)_Bones[a], v.normal), mul((float3x3)_Bones[b], v.normal), v.weigh.x));
}
#endif
#endif
