// Shared by the living room's shaders: its light, which was worked out in Blender (Art/Den/light.py), and who's in it.
// All sums here are in linear light, whichever way the project is set.
#ifndef DEN_INCLUDED
#define DEN_INCLUDED
#include "UnityCG.cginc"

sampler2D _DenLamps;  // the two lamps, on everything that never moves, by its second texture coordinates
sampler2D _DenNight;  // the same for what's always on: fairy lights, lava lamp, arcade, the street
sampler2D _DenExtra;  // red: the big TV; green: the porch, through the open door; blue: the small TV
sampler2D _DenAround; // all round, from a bit over the rug: 1024 x 512

half4 _DenPower;      // lamps, night, TVs, porch
half4 _DenTv, _DenTv2; // what light the big and the small TV give, by what's on
half4 _DenMood;       // dimmed lamps: how much faster their light falls off, and how much brighter it is where it's bright; how strong the bulbs look; how much mirrors show
half4 _DenWarm;       // the lamps' colour: turned down, a bulb gets redder
float _DenCount;      // how many of these there are
float4 _DenBalls[28]; // heads, bodies and feet: middle and size. They keep the light off what's under them
#include "DenAir.cginc"
#include "DenStage.cginc"
#include "../Lava/LavaLight.cginc"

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

// How much of the light from above and around the guests leave over.
half Shade(float3 p, half3 n)
{
    half open = 1;
    for (int i = 0; i < (int)_DenCount; i++)
    {
        float3 to = _DenBalls[i].xyz - p;
        float far = dot(to, to), size = _DenBalls[i].w * _DenBalls[i].w;
        open *= 1 - 0.85 * saturate(dot(n, to) * rsqrt(far + 1e-4) + 0.25) * saturate(size / (far + size * 0.15));
    }
    return open;
}

// The eye gets used to what's bright. With the lamps turned down, corners go dark long before what's next to a lamp does.
half3 Eye(half3 c)
{
    half most = max(c.r, max(c.g, c.b));
    c /= 1 + 0.35 * most;
    return c * (_DenMood.y * pow(max(most / (1 + 0.35 * most), 1e-4), _DenMood.x));
}

// The light on something that never moves.
half3 Baked(float2 uv, float3 p, half3 n)
{
    half3 lamps = tex2D(_DenLamps, uv).rgb, night = tex2D(_DenNight, uv).rgb;
    half3 extra = tex2D(_DenExtra, uv).rgb;
    lamps *= lamps * TOP; night *= night * TOP; extra *= extra * TOP;
    half3 c = lamps * _DenPower.x * _DenWarm.rgb + night * _DenPower.y + (extra.r * _DenTv.rgb + extra.b * _DenTv2.rgb) * _DenPower.z + extra.g * _DenPower.w * PORCH;
    return Eye(c) * Shade(p, n);
}

half From(float3 lamp, float3 p, half3 n, float size)
{
    float3 to = lamp - p;
    float far = dot(to, to);
    return saturate(dot(n, to) * rsqrt(far) * 0.8 + 0.2) / (far + size);
}

// How much of a lamp's light gets through the opening of the nook, if it's on the other side of that wall.
half Nook(float3 lamp, float3 p)
{
    float3 way = lamp - p;
    float k = (NOOK.w - p.z) / (abs(way.z) < 1e-3 ? 1e-3 : way.z);
    float2 gap = (p + way * k).xy;
    half open = smoothstep(NOOK.x - 0.05, NOOK.x + 0.1, gap.x) * smoothstep(NOOK.y + 0.05, NOOK.y - 0.1, gap.x) * smoothstep(NOOK.z + 0.05, NOOK.z - 0.1, gap.y);
    return k > 0 && k < 1 ? open : 1;
}

// The light on something that moves. DenAir.cginc holds what light.py measured: how strong each lamp is.
half3 AirLight(float3 p, half3 n)
{
    half up = n.y * 0.5 + 0.5;
    float3 above = NOOK_LAMP_AT - p; // its shade only lets light out below
    half under = smoothstep(0.12, 0.38, above.y / max(length(above.xz), 1e-3));
    half3 c = _DenPower.x * _DenWarm.rgb * (lerp(LAMPS_LOW, LAMPS_HIGH, up) + FLOOR_LAMP * (From(FLOOR_LAMP_AT, p, n, 0.12) * Nook(FLOOR_LAMP_AT, p)) + TABLE_LAMP * (From(TABLE_LAMP_AT, p, n, 0.12) * Nook(TABLE_LAMP_AT, p))
            + NOOK_LAMP * (From(NOOK_LAMP_AT, p, n, 0.12) * Nook(NOOK_LAMP_AT, p) * under))
            + _DenPower.y * (lerp(NIGHT_LOW, NIGHT_HIGH, up) + ARCADE * (From(ARCADE_AT, p, n, 0.1) * Nook(ARCADE_AT, p)) + LAVA * (From(LAVA_AT, p, n, 0.1) * Nook(LAVA_AT, p)));
    float3 to = p - SCREEN_AT;
    c += _DenPower.z * _DenTv.rgb * (SCREEN * From(SCREEN_AT, p, n, 0.15) * saturate(-to.z * rsqrt(dot(to, to)) + 0.1) + SCREEN_AIR);
    to = p - SMALL_AT;
    c += _DenPower.z * _DenTv2.rgb * SMALL * From(SMALL_AT, p, n, 0.05) * saturate(dot(to, SMALL_WAY) * rsqrt(dot(to, to)) + 0.1);
    // The porch only reaches in through the doorway.
    float3 way = PORCH_AT - p;
    float2 gap = p.z < DOOR.z ? (p + way * ((DOOR.z - p.z) / way.z)).xy : DOOR.xy;
    half through = smoothstep(0.62, 0.36, abs(gap.x - DOOR.x)) * smoothstep(2.2, 1.9, gap.y);
    c += _DenPower.w * PORCH * PORCH_LAMP * From(PORCH_AT, p, n, 0.1) * through;
    return Eye(c);
}

// What a mirror at p shows in direction r, blurrier the higher lod is.
half3 Around(float3 p, float3 r, float lod)
{
    float3 lo = float3(-3.1, 0, -2.5), hi = float3(3.1, 2.6, 2.5);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - float3(0.2, 1.1, 0.2));
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    half3 c = tex2Dlod(_DenAround, float4(uv, 0, lod)).rgb;
    return c * c * TOP * (0.25 * _DenPower.y + 0.75 * _DenPower.x) * _DenMood.w;
}
#endif
