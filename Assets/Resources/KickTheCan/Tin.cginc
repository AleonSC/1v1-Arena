// What Kick the Can's shaders share: clay, and the lamps it stands under. What the picture is then made into is in TinPage.shader.
// rgb: as a screen would have it. a: from a half to 1 how sharp it is, and below a half somebody's shadow falls on it (TinShade.shader). The page does both.
#include "UnityCG.cginc"

float4 _TinSun;  // where the light comes from; w: seconds

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Hash3(float3 p) { p = frac(p * 0.1031); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}
float Noise3(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(Hash3(i), Hash3(i + float3(1, 0, 0)), f.x), lerp(Hash3(i + float3(0, 1, 0)), Hash3(i + float3(1, 1, 0)), f.x), f.y),
        lerp(lerp(Hash3(i + float3(0, 0, 1)), Hash3(i + float3(1, 0, 1)), f.x), lerp(Hash3(i + float3(0, 1, 1)), Hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
}

float3 Real(float3 c) { return pow(max(c, 0), 2.2); }

// Twelve pictures a second, and between two of them somebody has touched everything that moves
float3 Touched()
{
    float tick = floor(_TinSun.w * 12); return float3(Hash(float2(tick, 3)), Hash(float2(tick, 17)), Hash(float2(tick, 41)));
}

// ---------------------------------------------------------------- clay

// How high it stands there, in metres: lumps, and now and then the print of a finger. at: in its own axes, so that it goes along with it; size: how big a point of the film is there
float Lumps(float3 at, float size, out float lump)
{
    float a = Noise3(at * 5.5 + 7), b = Noise3(at * 15 + 3), c = Noise3(at * 41 + 11); lump = a * 0.55 + b * 0.30 + c * 0.15;
    float print = sin(Noise3(at * 9 + 19) * 120) * smoothstep(0.56, 0.70, Noise3(at * 8 + 31));
    return (a * 0.020 + b * 0.0100 * saturate(1.6 - size * 22) + c * 0.0026 * saturate(1.6 - size * 60)) * saturate(1.5 - size * 7) + print * 0.00034 * saturate(1.7 - size * 480);
}

// The normal of something with lumps on it. more: how much of them
float3 Dented(float3 n, float3 world, float high, float more)
{
    float3 dx = ddx(world), dy = ddy(world), a = cross(dy, n), b = cross(n, dx); float det = dot(dx, a);
    return normalize(abs(det) * n - (ddx(high) * a + ddy(high) * b) * sign(det) * more);
}

float Grain(float3 world) { return length(ddx(world)) + length(ddy(world)); }

// From light to what a film makes of it
half3 Film(float3 c)
{
    c *= 1.32;
    c = c * (1 + c * 0.12) / (1 + c * 0.66);
    float grey = dot(c, float3(0.3, 0.59, 0.11));
    c = max(lerp(grey.xxx, c, 1.06), 0);
    return pow(saturate(c), 1 / 2.2);
}

// The backdrop at that height, as light: a warm evening, painted
float3 Heaven(float3 d)
{
    float up = saturate(d.y), round_ = 0.5 + 0.5 * dot(normalize(d.xz + 1e-4), normalize(_TinSun.xz));
    float3 low = lerp(float3(1.0, 0.66, 0.46), float3(1.2, 0.70, 0.32), round_), high = float3(0.28, 0.60, 0.76);
    return lerp(lerp(low, float3(1.0, 0.80, 0.60), smoothstep(0.0, 0.22, up)), high, smoothstep(0.12, 0.60, up));
}

float3 Air(float3 c, float3 world)
{
    float3 d = world - _WorldSpaceCameraPos; float far = length(d);
    return lerp(c, Heaven(float3(d.x, 0.10 * far, d.z) / max(far, 0.01)) * 0.85, 1 - exp(-max(far - 12, 0) * 0.008));
}

// Further off it's out of focus, as it is with anything that small
float Sharp(float3 world) { return 1 - 0.5 * smoothstep(5.5, 22, length(world - _WorldSpaceCameraPos)); }

// Anything that moves: a warm lamp, the room, and a white card next to the lens. kind: 1 and 5 have been polished a little
float3 Lit(float3 paint, float3 n, float3 world, float kind, float lump)
{
    float3 v = normalize(_WorldSpaceCameraPos - world), sun = _TinSun.xyz;
    float d = dot(n, sun), low = saturate(0.45 + world.y * 0.8);
    paint *= 0.74 + 0.52 * lump;
    float3 warm = float3(1.0, 0.74, 0.50) * 1.75, room = lerp(float3(0.36, 0.26, 0.22) * low, lerp(float3(0.70, 0.52, 0.46), float3(0.56, 0.60, 0.74), saturate(n.y)), n.y * 0.5 + 0.5);
    // Light goes a little way into it, and comes out redder
    float3 deep = smoothstep(float3(-0.42, -0.22, -0.16), 1.0, d);
    float3 c = paint * (warm * deep + room * 0.80);
    c += paint * float3(1.0, 0.92, 0.84) * 0.52 * saturate(dot(n, normalize(v + float3(0, 0.45, 0)))) * low;
    float shine = kind == 1 || kind == 5 ? 1.0 : 0.45, edge = pow(1 - saturate(dot(n, v)), 4);
    float3 h = normalize(v + sun), card = normalize(v + normalize(v + float3(0.5, 0.9, 0)));
    c += warm * (pow(saturate(dot(n, h)), 26) * 0.17 + pow(saturate(dot(n, card)), 34) * 0.045) * shine * saturate(d + 0.4);
    return c + Heaven(reflect(-v, n)) * edge * 0.22;
}

// ---------------------------------------------------------------- somebody made of stiff parts and four hoses (Fair.Pose works out where they are)

float4 _Rig[33]; // seven parts of three rows each, and four hoses: three rows with a point in each, and across them the fourth
float _Shown;    // which parts of a face can be seen, a bit for each (Art/KickTheCan/models.py has the list)

// Where that is in the clay it's made of: every arm, leg and head is another piece
float3 Piece(float3 at, float2 uv, float2 limb) { return (uv.x > 7.5 ? float3(at.x, limb.x * 0.55, at.z) : at) + floor(uv.x + 0.5) * float3(1.7, 0.9, 2.3); }

void Bend(inout float3 at, inout float3 n, float2 uv, float2 limb)
{
    int bone = (int)(uv.x + 0.5); float part = floor(uv.y + 0.5); float3 from = at, m = n;
    if (bone < 7)
    {
        float4 a = _Rig[bone * 3], b = _Rig[bone * 3 + 1], c = _Rig[bone * 3 + 2], p = float4(from, 1);
        at = float3(dot(a, p), dot(b, p), dot(c, p));
        n = float3(dot(a.xyz, m), dot(b.xyz, m), dot(c.xyz, m));
    }
    else
    {
        float4 a = _Rig[21 + (bone - 8) * 3], b = _Rig[22 + (bone - 8) * 3], c = _Rig[23 + (bone - 8) * 3];
        float3 d = float3(a.w, b.w, c.w); float t = limb.x, u = 1 - t;
        float3 on = a.xyz * (u * u * u) + b.xyz * (3 * u * u * t) + c.xyz * (3 * u * t * t) + d * (t * t * t);
        float3 ahead = normalize((b.xyz - a.xyz) * (u * u) + (c.xyz - b.xyz) * (2 * u * t) + (d - c.xyz) * (t * t) + float3(0, -1e-4, 0));
        float3 side = normalize(cross(ahead, float3(0.21, 0.13, 0.97))), up = cross(side, ahead);
        at = on + side * from.x + up * from.z;
        n = side * m.x + up * m.z + ahead * m.y;
    }
    if (part > 0.5 && fmod(floor(_Shown / exp2(part) + 0.001), 2) < 0.5) at = float3(0, -1e4, 0);
}
