// Shared by the living room's shaders: its light, which was worked out in Blender (Art/Den/light.py), and who's in it.
// All sums here are in linear light, whichever way the project is set.
#ifndef DEN_INCLUDED
#define DEN_INCLUDED
#include "UnityCG.cginc"

// Direct3D has room for 16 ways to look at a texture in a shader, and there are more textures than that. Everything baked is looked at the same way: the lamps' way, or what's all round the way Around is.
UNITY_DECLARE_TEX2D(_DenLamps); // all the lamps together, on everything that never moves, by its second texture coordinates
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenLamps1); // whose share of that is how large, as its square root: the floor lamp's, the one on the long table, the nook's, and the ceiling fan's in its alpha
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenLamps2); // the kitchen's, the hallway's, the bedroom's
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenNight);  // the same for what's always on: the lights on the games' shelf, lava lamp, the fire, the yard
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenExtra);  // red: the big TV; green: the porch, through the open door; blue: the small TV
UNITY_DECLARE_TEX2D(_DenAround); // all round, from over the coffee table: 1024 x 512

// Every lamp is switched by itself (DenLook.Light, which has room for as many: DenLook.Room), and how well the eye sees in the dark depends on how light it is in the room that something is in.
half4 _DenLampOf[16];    // the floor lamp, the one on the long table, the nook's, the kitchen's, the hallway's, the bedroom's, the garage's, the ceiling fan's, the basement's: how strong and what colour (turned down, a bulb gets redder), and how strong the bulb looks
half4 _DenRoomOf[16];    // the living room, the nook, the kitchen, the hallway, the bedroom, the garage, the basement: how strong what's always on is there, and the TVs, how much faster light falls off, and how much brighter it is where it's bright
half4 _DenRoomLampOf[16]; // the lamps in there, taken together, and how much mirrors show
half _DenPorch;       // how much of the porch's light there is
half4 _DenTv, _DenTv2; // what light the big and the small TV give, by what's on
float4 _DenFlash;     // the instant camera's flash: where, and how bright
half4 _DenBox;        // the light that falls out of the fridge, and the microwave's
float _DenCount;      // how many of these there are
float4 _DenBalls[28]; // heads, bodies and feet: middle and size. They keep the light off what's under them
#include "DenAir.cginc"
#include "DenDoor.cginc"
half _DenHearth;        // how high the fire burns, about 1
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenYardLight); // the light on everything that never moves out in the yard, by its second texture coordinates (Art/Den/yard.py)
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenGarageLamp); UNITY_DECLARE_TEX2D_NOSAMPLER(_DenGarageNight); // and in the garage (Art/Den/garage.py): the lamps over the pool table's, and what's always on there
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenAtticLight); UNITY_DECLARE_TEX2D_NOSAMPLER(_DenAtticAround); // the attic's, where the lamps are always on, and what it looks like all round (Art/Den/attic.py)
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenBasementLamp); UNITY_DECLARE_TEX2D_NOSAMPLER(_DenBasementNight); // and the basement's (Art/Den/basement.py)
float _DenStowed;    // how many of the things that are kept down there stand on its floor, and as with _DenStandAt where, and how large they are
float4 _DenStowAt[16], _DenStowHalf[16];
float4 _DenPool[24];  // what lies on that table: x and z are where it touches it, y how far its shade reaches, and w how much it's there
// The bedroom, whose walls can be moved, and what stands in it (DenLook.Bedroom): its left wall, its near one, and where its lamp hangs.
float4 _DenBed;
float _DenStands;     // how many of these there are
float4 _DenStandAt[32], _DenStandHalf[32]; // the middle of a piece and which way it's turned (radians), and half its size
float4 _DenGlowAt[8]; // the little lights they've put in it
half4 _DenGlows[8];
// What has been moved in the dev mode (DenLook.Moved), if anything: how many boxes things have left, and how many they're in now. The middle and which way it's turned, and half its size.
float4 _DenMoved;
float4 _DenLeftAt[24], _DenLeftHalf[24], _DenPutAt[24], _DenPutHalf[24];
UNITY_DECLARE_TEX2D_NOSAMPLER(_DenBare); // the light behind them and in their shadows without them, by the second texture coordinates: the lamps in red, what's always on in green, the big TV in blue (decor.light in Art/Den)
#undef BED_LAMP_AT
#define BED_LAMP_AT float3(_DenBed.z, 1.93, _DenBed.w)
#define BED_TOP 2.4
#define BARE_LAMPS half3(1.56, 0.96, 0.48) // what colour the lamps are in there, and the rest
#define BARE_NIGHT half3(1.20, 0.78, 1.02)
#define BED_END -3.69 // its far wall, and its right one
#define BED_SIDE -2.02
#include "DenStage.cginc"
#include "../TheFloorIsLava/LavaLight.cginc"

static const float TOP = 6; // the brightest light the pictures hold
#define GARAGE_LOUD half2(2.5, 2.2) // how much brighter the garage's lamps, and what's always on in there, are than they were baked: see Homely
#define ATTIC_LOUD 2.1 // and the attic's

#define CELLAR_LOUD half2(2.5, 2.2) // and the basement's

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

// The house in other colours (DenLook.Paint): its wallpaper, its trim and the boards below the wallpaper, as picked by eye, and w: 1 if it isn't as it was built.
// All its wood is one material, so trim and boards go by the colours that they have in the models: TIMBER in base.py (Shell.cs has it too), and wall() in room.py. The garage is as it is.
float4 _DenDye[3];
half3 Dyed(float3 c, float dye, float still)
{
    if (dye < 0.5 || still < 0.1 || still > 1.5) return Pick(c);
    // What the wallpaper's own picture comes to is taken out, so that it looks the way it was picked. Its pattern stays.
    if (dye < 1.5) return _DenDye[0].w > 0.5 ? Pick(_DenDye[0].rgb) / float3(0.637, 0.540, 0.322) : Pick(c);
    const float tight = 0.003;
    if (_DenDye[1].w > 0.5 && (all(abs(c - float3(90, 55, 31) / 255) < tight) || all(abs(c - float3(107, 67, 38) / 255) < tight))) return Pick(_DenDye[1].rgb);
    // Every board is a little lighter or darker than the next, in steps.
    float3 board = float3(143, 95, 56) / 255;
    float tone = clamp(round(c.r / board.r * 20) / 20, 0.9, 1.1);
    if (_DenDye[2].w > 0.5 && all(abs(c - board * tone) < tight)) return Pick(saturate(_DenDye[2].rgb * tone));
    return Pick(c);
}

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
half3 Eye(half3 c, half fall, half gain)
{
    half most = max(c.r, max(c.g, c.b));
    c /= 1 + 0.35 * most;
    return c * (gain * pow(max(most / (1 + 0.35 * most), 1e-4), fall));
}

half From(float3 lamp, float3 p, half3 n, float size)
{
    float3 to = lamp - p;
    float far = dot(to, to);
    return saturate(dot(n, to) * rsqrt(far) * 0.8 + 0.2) / (far + size);
}

// How much of a lamp's light gets through the openings in the wall between, if there's one: into the nook and the hallway, into the kitchen, and from the hallway into the bedroom.
half Gap(float2 at, float4 hole)
{
    return smoothstep(hole.x - 0.05, hole.x + 0.1, at.x) * smoothstep(hole.y + 0.05, hole.y - 0.1, at.x) * smoothstep(hole.z - 0.05, hole.z + 0.1, at.y) * smoothstep(hole.w + 0.05, hole.w - 0.1, at.y);
}

// How it is in the room that p is in. On either side of an opening it goes over from one into the other.
struct Mood { half night, tv, fall, gain, glass, apart; half3 lamps; }; // apart: 1 in the kitchen and the nook, which mirror the living room though there's a wall between

half Past(float far, half open) { half wide = lerp(0.03, 0.4, open); return smoothstep(-wide, wide, far); }

Mood Here(float3 p)
{
    half back = Past(NOOK.w - p.z, max(Gap(p.xy, float4(NOOK.xy, -1, NOOK.z)), Gap(p.xy, HALL)));
    half cook = Past(BETWEEN - p.x, max(Gap(p.zy, HATCH), Gap(p.zy, WAY))) * (1 - back);
    half bed = back * Past(BESIDE.x - p.x, Gap(p.zy, BED_WAY)), nook = back * (p.x > BESIDE.y && p.z > BATH_WALL ? 1 : 0);
    half part[5] = { 1 - back - cook, nook, cook, back - bed - nook, bed };
    half4 air = 0, lamps = 0;
    for (int i = 0; i < 5; i++) { air += part[i] * _DenRoomOf[i]; lamps += part[i] * _DenRoomLampOf[i]; }
    Mood m;
    m.night = air.x; m.tv = air.y; m.fall = air.z; m.gain = air.w; m.lamps = lamps.rgb; m.glass = lamps.a; m.apart = nook + cook;
    return m;
}

half Nook(float3 lamp, float3 p)
{
    float3 way = lamp - p;
    half open = 1;
    if ((p.z < NOOK.w) != (lamp.z < NOOK.w))
    {
        float2 at = (p + way * ((NOOK.w - p.z) / way.z)).xy;
        open = max(Gap(at, float4(NOOK.xy, -1, NOOK.z)), Gap(at, HALL));
    }
    if ((p.x < BETWEEN) != (lamp.x < BETWEEN))
    {
        float2 at = (p + way * ((BETWEEN - p.x) / way.x)).zy;
        if (at.x > NOOK.w) open *= max(Gap(at, HATCH), Gap(at, WAY));
    }
    if ((p.x < BESIDE.x) != (lamp.x < BESIDE.x))
    {
        float2 at = (p + way * ((BESIDE.x - p.x) / way.x)).zy;
        if (at.x < NOOK.w) open *= Gap(at, BED_WAY);
    }
    if ((p.x < BESIDE.y) != (lamp.x < BESIDE.y) && p.z + way.z * ((BESIDE.y - p.x) / way.x) < NOOK.w) open = 0;
    return open;
}

// ---- The bedroom. Nothing in there is baked: anything can stand anywhere, so what it does to the light is worked out as it goes.

bool InBed(float3 p) { return p.x < BESIDE.x && p.z < BED_END + 0.06; }

// p, as a piece sees it: from its middle, along its own sides.
float3 Beside(float3 p, int i)
{
    float s = sin(_DenStandAt[i].w), c = cos(_DenStandAt[i].w);
    float3 d = p - _DenStandAt[i].xyz;
    return float3(d.x * c - d.z * s, d.y, d.x * s + d.z * c);
}

// How much of the light from all round is left. It gets darker towards a corner, and round what stands on the floor or up against a wall. shell: 1 on the room itself, 0 on
// what stands in it, which only gets the shadow of what has been put on top of it.
half Corners(float3 p, half3 n, half shell)
{
    half open = 1;
    if (shell > 0.5)
    {
        float3 wall = float3(min(abs(p.x - _DenBed.x), abs(p.x - BED_SIDE)), min(p.y, abs(BED_TOP - p.y)), min(abs(p.z - _DenBed.y), abs(p.z - BED_END)));
        half3 near = saturate(1 - wall / float3(0.55, 0.45, 0.55)), side = 1 - abs(n);
        near *= near * side;
        open = (1 - 0.34 * near.x) * (1 - 0.34 * near.y) * (1 - 0.34 * near.z);
        if (p.x < _DenBed.x - 0.02) open *= 0.72; // in a nook, or the closet
    }
    for (int i = 0; i < (int)_DenStands; i++)
    {
        float3 half_ = _DenStandHalf[i].xyz, off = Beside(p, i), out_ = max(abs(off) - half_, 0);
        if (shell < 0.5 && (off.y > -half_.y + 0.02 || n.y < 0.5)) continue;
        float far = length(out_), reach = 0.10 + 0.24 * saturate(half_.y);
        half k = saturate(1 - far / reach);
        open *= 1 - 0.62 * k * k;
    }
    return open;
}

// What's left of a lamp's light behind the furniture. The longer its way through something, the darker: that's what makes the edges soft.
half Behind(float3 p, float3 lamp)
{
    half open = 1;
    for (int i = 0; i < (int)_DenStands; i++)
    {
        float3 a = Beside(p, i), b = Beside(lamp, i), way = b - a, half_ = _DenStandHalf[i].xyz * 0.94;
        way = abs(way) < 1e-4 ? 1e-4 : way;
        float3 t0 = (-half_ - a) / way, t1 = (half_ - a) / way, lo = min(t0, t1), hi = max(t0, t1);
        float in_ = max(max(lo.x, max(lo.y, lo.z)), 0), out_ = min(min(hi.x, min(hi.y, hi.z)), 1);
        open *= 1 - 0.72 * smoothstep(0, 0.30, (out_ - in_) * length(way)) * smoothstep(2.6, 0.4, in_ * length(way));
    }
    return open;
}

static half BedOpen = 1; // set before AirLight, by whatever knows that something is in the way

// The lamps they've bought. Those don't care about the dimmer.
half3 Glows(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < 8; i++) c += _DenGlows[i].rgb * From(_DenGlowAt[i].xyz, p, n, 0.05);
    return c;
}

// A light in a box that's open in front. within: what it does to whatever is in there too.
half Boxed(float3 lamp, float3 p, half3 n, float4 hole, half within)
{
    float3 way = lamp - p;
    float2 gap = (p + way * ((hole.w - p.x) / min(way.x, -1e-3))).zy;
    half open = smoothstep(hole.y + 0.06, hole.y - 0.06, abs(gap.x - hole.x)) * smoothstep(hole.z + 0.05, hole.z - 0.05, gap.y);
    return From(lamp, p, n, 0.12) * (p.x > hole.w ? open * Nook(lamp, p) : abs(p.z - hole.x) < hole.y + 0.06 && p.y < hole.z + 0.06 ? within : 0);
}

// The two in the kitchen. Most of the light inside the fridge is baked, since nobody has ever seen it go out, but that doesn't get past the top shelf.
half3 Boxes(float3 p, half3 n, half still)
{
    if (p.x > -1) return 0;
    half cold = Boxed(FRIDGE_AT, p, n, FRIDGE_HOLE, 0.4);
    cold = p.x > FRIDGE_HOLE.w ? cold * _DenBox.x : still > 0.5 ? min(cold, 0.35) : cold;
    return (half3(0.42, 0.40, 0.34) * cold + half3(0.22, 0.14, 0.055) * Boxed(MICRO_AT, p, n, MICRO_HOLE, 1) * _DenBox.y) * smoothstep(-1, -2, p.x);
}

// How much of a light at one spot gets to another past the wall between the house and the yard.
half Door(float3 lamp, float3 p)
{
    if ((p.x > YARD_DOOR.x) == (lamp.x > YARD_DOOR.x)) return 1;
    return Gap((p + (lamp - p) * ((YARD_DOOR.x - p.x) / (lamp.x - p.x))).zy, float4(YARD_DOOR.yz, -1, YARD_DOOR.w));
}

// And past the one between the kitchen and the garage.
half Way(float3 lamp, float3 p)
{
    if (Lofted(p) != Lofted(lamp)) return 0; // the hatch lets hardly any of it through
    if (Garaged(p) == Garaged(lamp)) return 1;
    if ((p.x < GARAGE_DOOR.x) == (lamp.x < GARAGE_DOOR.x)) return 0; // it's in the bedroom
    return Gap((p + (lamp - p) * ((GARAGE_DOOR.x - p.x) / (lamp.x - p.x))).zy, float4(GARAGE_DOOR.yz, -1, GARAGE_DOOR.w));
}

// Past the wall between the basement and the stairs: it only goes as far as the landing.
half Beam(float3 lamp, float3 p)
{
    if ((p.z < CELLAR_STAIRS.w) == (lamp.z < CELLAR_STAIRS.w)) return 1;
    float x = p.x + (lamp.x - p.x) * ((CELLAR_STAIRS.w - p.z) / (lamp.z - p.z));
    return smoothstep(CELLAR_STAIRS.x - 0.05, CELLAR_STAIRS.x + 0.1, x) * smoothstep(CELLAR_OPEN + 0.05, CELLAR_OPEN - 0.1, x);
}

// And past the one between the kitchen and the stairs.
half Down(float3 lamp, float3 p)
{
    bool low = Cellared(p);
    if (low == Cellared(lamp)) return low ? Beam(lamp, p) : 1;
    if ((p.z < CELLAR_STAIRS.w) == (lamp.z < CELLAR_STAIRS.w)) return 0;
    return Gap((p + (lamp - p) * ((CELLAR_STAIRS.w - p.z) / (lamp.z - p.z))).xy, CELLAR_DOOR);
}

// The instant camera's flash, for as long as it's there.
half3 Camera(float3 p, half3 n)
{
    if (_DenFlash.w <= 0) return 0;
    return half3(1, 0.98, 0.93) * (_DenFlash.w * From(_DenFlash.xyz, p, n, 1.5) * Nook(_DenFlash.xyz, p) * Door(_DenFlash.xyz, p) * Way(_DenFlash.xyz, p) * Down(_DenFlash.xyz, p));
}

// That, and what comes out of the wormhole. Nobody's eyes have the time to get used to either, so they come on top of everything.
#include "Worm.cginc"
half3 Flash(float3 p, half3 n) { return Camera(p, n) + Worm(p, n); }

// What a shade leaves of a lamp's light: all of it goes down.
half Under(float3 lamp, float3 p)
{
    float3 above = lamp - p;
    return smoothstep(0.12, 0.38, above.y / max(length(above.xz), 1e-3));
}

// The big TV's.
half Screen(float3 p, half3 n)
{
    float3 to = p - SCREEN_AT;
    return SCREEN * From(SCREEN_AT, p, n, 0.15) * Nook(SCREEN_AT, p) * saturate(dot(to, SCREEN_WAY) * rsqrt(dot(to, to)) + 0.1) + SCREEN_AIR;
}

// How much brighter the living room's lamps, and its fire and night lights, are than they were baked: it's a large room, and half of it is far from any lamp.
half2 Homely(float3 p)
{
    half k = smoothstep(BETWEEN, BETWEEN + 0.4, p.x) * smoothstep(NOOK.w, NOOK.w + 0.4, p.z);
    return 1 + half2(0.45, 0.70) * k;
}

// The light on something that moves. DenAir.cginc holds what light.py measured: how strong each lamp is.
half3 AirLight(float3 p, half3 n, Mood m)
{
    half up = n.y * 0.5 + 0.5;
    half2 most = Homely(p);
    half3 c = most.x * (m.lamps * lerp(LAMPS_LOW, LAMPS_HIGH, up) + _DenLampOf[0].rgb * FLOOR_LAMP * (From(FLOOR_LAMP_AT, p, n, 0.12) * Nook(FLOOR_LAMP_AT, p)) + _DenLampOf[1].rgb * TABLE_LAMP * (From(TABLE_LAMP_AT, p, n, 0.12) * Nook(TABLE_LAMP_AT, p))
            + _DenLampOf[7].rgb * FAN_LAMP * (From(FAN_LAMP_AT, p, n, 0.12) * Nook(FAN_LAMP_AT, p))
            + _DenLampOf[2].rgb * NOOK_LAMP * (From(NOOK_LAMP_AT, p, n, 0.12) * Nook(NOOK_LAMP_AT, p) * Under(NOOK_LAMP_AT, p)) + _DenLampOf[3].rgb * KITCHEN_LAMP * (From(KITCHEN_LAMP_AT, p, n, 0.12) * Nook(KITCHEN_LAMP_AT, p))
            + _DenLampOf[4].rgb * HALL_LAMP * (From(HALL_LAMP_AT, p, n, 0.12) * Nook(HALL_LAMP_AT, p)) + _DenLampOf[5].rgb * BED_LAMP * (From(BED_LAMP_AT, p, n, 0.12) * Nook(BED_LAMP_AT, p) * BedOpen))
            + most.y * m.night * (lerp(NIGHT_LOW, NIGHT_HIGH, up) + FIRE * (_DenHearth * From(FIRE_AT, p, n, 0.1) * Nook(FIRE_AT, p)) + LAVA * (From(LAVA_AT, p, n, 0.1) * Nook(LAVA_AT, p))
            + HOOD * (From(HOOD_AT, p, n, 0.1) * Nook(HOOD_AT, p) * Under(HOOD_AT, p))) + Boxes(p, n, 0);
    if (InBed(p)) c += Glows(p, n);
    c += m.tv * _DenTv.rgb * Screen(p, n);
    float3 to = p - SMALL_AT;
    c += m.tv * _DenTv2.rgb * SMALL * From(SMALL_AT, p, n, 0.05) * Nook(SMALL_AT, p) * saturate(dot(to, SMALL_WAY) * rsqrt(dot(to, to)) + 0.1);
    // The porch only reaches in through the doorway.
    float3 way = PORCH_AT - p;
    float2 gap = p.z < DOOR.z ? (p + way * ((DOOR.z - p.z) / way.z)).xy : DOOR.xy;
    half through = smoothstep(0.62, 0.36, abs(gap.x - DOOR.x)) * smoothstep(2.2, 1.9, gap.y);
    c += _DenPorch * PORCH * PORCH_LAMP * From(PORCH_AT, p, n, 0.1) * through * Nook(PORCH_AT, p);
    return Eye(c, m.fall, m.gain) + Flash(p, n);
}
half3 AirLight(float3 p, half3 n) { return AirLight(p, n, Here(p)); }

// How close p is to a box, 1 to 0: right at it, or further away from it than its shadow gets.
half Close(float3 p, float4 at, float4 size)
{
    float s = sin(at.w), c = cos(at.w);
    float3 d = p - at.xyz, off = max(abs(float3(d.x * c - d.z * s, d.y, d.x * s + d.z * c)) - size.xyz, 0);
    half k = saturate(1 - length(off) / (0.10 + 0.24 * saturate(size.y)));
    return k * k;
}

// How much of a lamp out there still reaches p in the hallway. The edge of the way in throws a sharp shadow across its walls, and with the lamp in there off, Eye makes that look like
// the end of the light. So it fades out on its way there, and is gone where the shadow starts.
half Fades(float3 lamp, float3 p)
{
    if (p.z > NOOK.w || p.x < BESIDE.x || p.x > BESIDE.y) return 1;
    float2 at = (p + (lamp - p) * ((NOOK.w - p.z) / (lamp.z - p.z))).xy;
    half far = smoothstep(0, 0.8, lamp.x < HALL.x ? at.x - HALL.x : HALL.y - at.x) * smoothstep(0, 0.4, HALL.w - at.y);
    return lerp(1, far, smoothstep(NOOK.w, NOOK.w - 0.5, p.z));
}

// c without what doesn't reach it. What comes off the walls does: about this much.
half Faded(half c, half open) { return lerp(min(c, 0.012), c, open); }

// The light on something that never moves. hid: it was behind something, so nothing is baked, and uv says how light it would be.
half3 Baked(float2 uv, float3 p, half3 n, half hid, Mood m)
{
    half3 lamps = UNITY_SAMPLE_TEX2D(_DenLamps, uv).rgb, night = UNITY_SAMPLE_TEX2D_SAMPLER(_DenNight, _DenLamps, uv).rgb;
    // Whose light it is. The shares add up to 1, or nearly: with all the lamps at the same setting nothing depends on them.
    half4 one = UNITY_SAMPLE_TEX2D_SAMPLER(_DenLamps1, _DenLamps, uv);
    half3 two = UNITY_SAMPLE_TEX2D_SAMPLER(_DenLamps2, _DenLamps, uv).rgb;
    one *= one; two *= two;
    half all = dot(one, 1) + dot(two, 1);
    half3 power = all < 0.05 ? m.lamps : (one.r * _DenLampOf[0].rgb + one.g * _DenLampOf[1].rgb + one.b * _DenLampOf[2].rgb + one.a * _DenLampOf[7].rgb + two.r * _DenLampOf[3].rgb + two.g * _DenLampOf[4].rgb + two.b * _DenLampOf[5].rgb) / all;
    half3 extra = UNITY_SAMPLE_TEX2D_SAMPLER(_DenExtra, _DenLamps, uv).rgb;
    if (hid > 0.5) lamps = night = extra = 0;
    lamps *= lamps * TOP; night *= night * TOP; extra *= extra * TOP;
    extra.r = Faded(extra.r, Fades(SCREEN_AT, p)); extra.b = Faded(extra.b, Fades(SMALL_AT, p));
    half2 most = Homely(p);
    lamps *= most.x; night *= most.y;
    half fire = FIRE.r * From(FIRE_AT, p, n, 0.1);
    night *= 1 + (_DenHearth - 1) * fire / (fire + 0.12); // it flickers on whatever it lights up
    half3 c = lamps * power + night * m.night + (extra.r * _DenTv.rgb + extra.b * _DenTv2.rgb) * m.tv + extra.g * _DenPorch * PORCH + Boxes(p, n, 1);
    if (_DenMoved.x > 0)
    {
        // The shadow of something that isn't there any more: next to that it's as light as it is round there.
        half bare = hid;
        for (int i = 0; i < (int)_DenMoved.x; i++) bare = max(bare, Close(p, _DenLeftAt[i], _DenLeftHalf[i]));
        half3 open = UNITY_SAMPLE_TEX2D_SAMPLER(_DenBare, _DenLamps, uv).rgb;
        open *= open * TOP;
        if (hid > 0.5) open = half3(uv, Screen(p, n));
        c = lerp(c, max(c, open.r * BARE_LAMPS * (hid > 0.5 ? m.lamps : power) + open.g * BARE_NIGHT * m.night + open.b * _DenTv.rgb * m.tv), bare);
    }
    c = Eye(c, m.fall, m.gain);
    // And where it is now, it gets a soft one.
    for (int k = 0; k < (int)_DenMoved.y; k++) c *= 1 - 0.55 * Close(p, _DenPutAt[k], _DenPutHalf[k]);
    return c * Shade(p, n) + Flash(p, n);
}

// What a mirror at p shows in direction r, blurrier the higher lod is.
half3 Around(float3 p, float3 r, float lod, half glass)
{
    float3 lo = float3(-3.1, 0, -2.5), hi = float3(4.6, TALL, 2.5);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - float3(1.9, 1.1, 0));
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    half3 c = UNITY_SAMPLE_TEX2D_LOD(_DenAround, uv, lod).rgb;
    return c * c * TOP * glass;
}
// That picture is of the living room with its lamps on. Where there's less light than in the picture, a room behind a wall would shine in the dark: how much of it is left there, 0 to 1.
#define AROUND_LIGHT 1.7 // how light the picture is, all in all
half Dull(half3 light, Mood m) { return lerp(1, saturate(max(light.r, max(light.g, light.b)) / (AROUND_LIGHT * m.glass + 1e-4)), m.apart); }
half3 Around(float3 p, float3 r, float lod) { return Around(p, r, lod, Here(p).glass); }

// ---- What's outside: the street, as a camera of its own has just seen it (DenStreet.cs)

sampler2D _StreetView;
float4x4 _StreetSees; // from where something is to where that is in the picture
float4 _StreetEye;    // where that camera stands: where this one does, or lower, if this one hangs up in the living room
float4 _StreetEdge;   // how much of the picture there is: from left and below to right and above
static const float DOORWAY = 2.5; // how far away the front door is

// The street through p. What you look out on is only a wall some way behind the door, so it goes by where in the doorway you look through.
half3 Yonder(float3 p, float still)
{
    float3 eye = _WorldSpaceCameraPos, ray = p - eye;
    if (still > 1.5 && still < 2.5) p = _StreetEye.xyz + ray; // over the yard's fence, all the way round
    else if (still > 1.5 || !InBed(p)) p = eye + ray * (((still > 3.5 ? ATTIC_WINDOW.z : still > 2.5 ? GARAGE_STREET.z : DOORWAY) - eye.z) / max(ray.z, 1e-3)); // and the bedroom's windows are right where the glass is
    float4 at = mul(_StreetSees, float4(p, 1));
    return tex2Dlod(_StreetView, float4(clamp(at.xy / max(at.w, 1e-3), _StreetEdge.xy, _StreetEdge.zw), 0, 0)).rgb;
}

// ---- The yard: what's baked, and the light on whoever walks about in it

half Reaches(float4 lamp, float3 p) { return lamp.w > 0 ? step(lamp.w, p.y) * step(p.y, lamp.w + 2.3) : step(p.y, -lamp.w); } // the floor of the treehouse is in between: see DenYard.cginc

half3 YardAir(float3 p, half3 n)
{
    half3 c = lerp(YARD_DARK, YARD_SKY, n.y * 0.5 + 0.5);
    for (int i = 0; i < YARD_LAMPS; i++) c += YARD_LAMP[i].rgb * (From(YARD_LAMP_AT[i].xyz, p, n, 0.15) * Reaches(YARD_LAMP_AT[i], p));
    return c;
}

half3 OutBack(float3 p, half3 plain, half3 n, half3 view, half3 diff, half3 spec, half smooth, float2 uv, half baked, half walks)
{
    half3 light = UNITY_SAMPLE_TEX2D_SAMPLER(_DenYardLight, _DenLamps, uv).rgb;
    light = baked > 0.5 ? light * light * (TOP * YARD_GAIN) * clamp(1 + dot(n - plain, half3(0, 0.9, 0)) * 1.4, 0.2, 2) : YardAir(p, n);
    light = light * Shade(p, plain) + Flash(p, n);
    half facing = saturate(dot(n, view)), rough = 1 - smooth;
    half3 r = reflect(-view, n), c = diff * light;
    c += lerp(spec, saturate(smooth), pow(1 - facing, 5)) * lerp(half3(0.05, 0.05, 0.03), half3(0.10, 0.08, 0.20), saturate(r.y * 2 + 0.5)) / (1 + rough * rough * 3);
    for (int i = 0; i < YARD_LAMPS; i++)
    {
        float3 to = YARD_LAMP_AT[i].xyz - p;
        float far = length(to);
        to /= far;
        c += spec * YARD_LAMP[i].rgb * (Reaches(YARD_LAMP_AT[i], p) * pow(saturate(dot(n, normalize(to + view))), 8 + 500 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(plain, to) * 4) / (0.5 + far));
    }
    return c + walks * diff * light * pow(1 - facing, 3) * 0.55; // guests stand out a little
}

// ---- The garage, in the same way

half3 GarageAir(float3 p, half3 n)
{
    half up = n.y * 0.5 + 0.5;
    half3 lamp = lerp(GARAGE_LAMP_LOW, GARAGE_LAMP_HIGH, up) + GARAGE_CEILING * From(GARAGE_CEILING_AT, p, n, 1.5);
    for (int i = 0; i < 3; i++) lamp += GARAGE_BULB * (From(GARAGE_BULB_AT[i], p, n, 0.12) * Under(GARAGE_BULB_AT[i], p));
    return lamp * _DenLampOf[6].rgb * GARAGE_LOUD.x + (lerp(GARAGE_NIGHT_LOW, GARAGE_NIGHT_HIGH, up) + GARAGE_SIGN * From(GARAGE_SIGN_AT, p, n, 0.15) + GARAGE_EVENING * From(GARAGE_EVENING_AT, p, n, 0.8)) * (_DenRoomOf[5].x * GARAGE_LOUD.y);
}

// What the balls on the pool table, the puck and the mallets, or the men on their rods leave of the light right under them.
half Balls(float3 p, half3 n)
{
    float2 off = abs(p.xz - GARAGE_TABLE.xy) - GARAGE_TABLE.zw;
    if (max(off.x, off.y) > 0 || n.y < 0.7 || abs(p.y - 0.705) > 0.08) return 1;
    half open = 1;
    for (int i = 0; i < 24; i++) { float2 d = p.xz - _DenPool[i].xz; open *= 1 - 0.72 * _DenPool[i].w * smoothstep(_DenPool[i].y, _DenPool[i].y * 0.14, length(d)); }
    return open;
}

// The table that flips over was baked with either side up. On its way round, every side of it gets as much light as the way it now looks would.
half Lit(half up) { return 0.30 + 0.70 * saturate(up * 1.2 + 0.15); }

half3 Parked(float3 p, half3 plain, half3 n, half3 view, half3 diff, half3 spec, half smooth, float2 uv, half baked, half walks, float turned)
{
    half4 air = _DenRoomOf[5];
    half3 lamp = UNITY_SAMPLE_TEX2D_SAMPLER(_DenGarageLamp, _DenLamps, uv).rgb, night = UNITY_SAMPLE_TEX2D_SAMPLER(_DenGarageNight, _DenLamps, uv).rgb;
    half3 light = baked > 0.5 ? (lamp * lamp * _DenLampOf[6].rgb * GARAGE_LOUD.x + night * night * (air.x * GARAGE_LOUD.y)) * TOP : GarageAir(p, n) + half3(0.085, 0.07, 0.06) * air.z;
    light = Eye(light, air.z, air.w);
    if (baked > 0.5) light *= clamp(1 + dot(n - plain, normalize(GARAGE_CEILING_AT - p)) * 1.4, 0.2, 2) * Balls(p, plain) * clamp(Lit(plain.y) / Lit(plain.y * cos(turned) + plain.z * sin(turned)), 0.22, 1.35);
    light = light * Shade(p, plain) + Flash(p, n);
    half facing = saturate(dot(n, view)), rough = 1 - smooth;
    half3 r = reflect(-view, n), c = diff * light, bulb = half3(1, 0.7, 0.4) * _DenLampOf[6].w;
    // Its mirrors only know what's above and below: the ceiling with the lamps under it, and the floor.
    c += lerp(spec, saturate(smooth), pow(1 - facing, 5)) * (lerp(half3(0.10, 0.08, 0.07), half3(0.42, 0.33, 0.22), saturate(r.y * 1.5 + 0.3)) * bulb + lerp(half3(0.03, 0.02, 0.03), half3(0.12, 0.05, 0.07), saturate(r.y + 0.5)) * air.x) / (1 + rough * rough * 3);
    float3 at[5] = { GARAGE_BULB_AT[0], GARAGE_BULB_AT[1], GARAGE_BULB_AT[2], GARAGE_SIGN_AT, GARAGE_EVENING_AT };
    half3 burn[5] = { bulb, bulb, bulb, half3(1, 0.35, 0.28) * air.x, half3(0.8, 0.5, 0.72) * air.x };
    for (int i = 0; i < 5; i++)
    {
        float3 to = at[i] - p;
        float far = length(to);
        to /= far;
        c += spec * burn[i] * (pow(saturate(dot(n, normalize(to + view))), 8 + 700 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(plain, to) * 4) * 2 / (0.5 + far));
    }
    return c + walks * diff * light * pow(1 - facing, 3) * 0.55;
}

// ---- The attic over it. Everything that's won stands under a lamp of its own

half Lamp(float3 lamp, float3 way, float3 p, half3 n, float wide)
{
    float3 to = p - lamp;
    half in_ = saturate((dot(to, way) * rsqrt(dot(to, to)) - wide) / (1 - wide) * 1.8);
    return From(lamp, p, n, 0.05) * in_ * in_ * (3 - 2 * in_);
}

half3 AtticAir(float3 p, half3 n)
{
    half3 c = lerp(ATTIC_LOW, ATTIC_HIGH, n.y * 0.5 + 0.5) + ATTIC_BIG * Lamp(ATTIC_BIG_AT, ATTIC_BIG_TO, p, n, 0.9135) + ATTIC_SIGN * From(ATTIC_SIGN_AT, p, n, 0.2) + ATTIC_MOON * From(ATTIC_MOON_AT, p, n, 0.4);
    for (int i = 0; i < 2; i++) c += ATTIC_LINE * From(ATTIC_LINE_AT[i], p, n, 0.6);
    for (int k = 0; k < 8; k++) c += ATTIC_SPOT * Lamp(ATTIC_SPOT_AT[k], ATTIC_SPOT_TO[k], p, n, 0.8572);
    return c;
}

// What a mirror up there shows: as Around, further up.
half3 AtticAround(float3 p, float3 r, float lod)
{
    p = clamp(p, ATTIC_LO + 0.05, ATTIC_HI - 0.05);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r, t = max((ATTIC_LO - p) / d, (ATTIC_HI - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - ATTIC_MIDDLE);
    half3 c = UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_DenAtticAround, _DenAround, float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5), lod).rgb;
    return c * c * TOP;
}

half3 InAttic(float3 p, half3 plain, half3 n, half3 view, half3 diff, half3 spec, half smooth, half metal, float2 uv, half baked, half walks)
{
    half3 light = UNITY_SAMPLE_TEX2D_SAMPLER(_DenAtticLight, _DenLamps, uv).rgb;
    light = Eye(baked > 0.5 ? light * light * TOP : AtticAir(p, n), 0, ATTIC_LOUD);
    if (baked > 0.5) light *= clamp(1 + dot(n - plain, normalize(float3(ATTIC_MIDDLE.x, ATTIC_FLOOR + 2.3, p.z) - p)) * 1.4, 0.2, 2);
    light /= 1 + 0.6 * max(max(light.r, max(light.g, light.b)) - 0.55, 0); // right under the lamps a white sheet would be nothing but white
    light = light * Shade(p, plain) + Flash(p, n);
    half3 bend = fwidth(plain);
    smooth *= saturate(1.1 - dot(bend, bend) * 2);
    half facing = saturate(dot(n, view)), rough = 1 - smooth;
    half3 c = diff * light + AtticAround(p, reflect(-view, n), 0.5 + rough * 5) * ATTIC_LOUD * lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
    float3 at[4] = { ATTIC_BIG_AT, ATTIC_LINE_AT[0], ATTIC_LINE_AT[1], ATTIC_MOON_AT };
    half3 burn[4] = { half3(1, 0.8, 0.55) * 1.4, half3(1, 0.66, 0.34), half3(1, 0.66, 0.34), half3(0.5, 0.4, 0.8) };
    for (int i = 0; i < 4; i++)
    {
        float3 to = at[i] - p;
        float far = length(to);
        to /= far;
        c += spec * burn[i] * (pow(saturate(dot(n, normalize(to + view))), 8 + 700 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(plain, to) * 4) * 2 / (0.5 + far));
    }
    return c + walks * diff * light * pow(1 - facing, 3) * 0.55;
}

// ---- The basement and the stairs down to it, in the same way. What's kept down there comes and goes, so none of it is baked.

half3 CellarAir(float3 p, half3 n)
{
    half up = n.y * 0.5 + 0.5, well = smoothstep(CELLAR_STAIRS.w + 0.3, CELLAR_STAIRS.w - 0.3, p.z);
    half3 lamp = lerp(lerp(CELLAR_LAMP_LOW, CELLAR_LAMP_HIGH, up), max(lerp(CELLAR_STAIRS_LOW, CELLAR_STAIRS_HIGH, up), lerp(CELLAR_LAMP_LOW, CELLAR_LAMP_HIGH, up) * 1.6), well);
    for (int i = 0; i < 4; i++) lamp += (i < 2 ? CELLAR_BULB : CELLAR_STAIRS_BULB) * (CELLAR_BULB_AT[i].w * From(CELLAR_BULB_AT[i].xyz, p, n, 0.12) * Beam(CELLAR_BULB_AT[i].xyz, p));
    return lamp * _DenLampOf[8].rgb * CELLAR_LOUD.x + (lerp(CELLAR_NIGHT_LOW, CELLAR_NIGHT_HIGH, up) + CELLAR_MOON * From(CELLAR_MOON_AT, p, n, 0.2) + CELLAR_FIRE * From(CELLAR_FIRE_AT, p, n, 0.1)) * (_DenRoomOf[6].x * CELLAR_LOUD.y);
}

// The light on a box: less of it the further back it is on a shelf that has another one above it, and at the foot of a pile.
half Stowed(float3 p)
{
    half deep = max((p.z - CELLAR_RACKS.y + 0.50) * (abs(p.x - CELLAR_RACKS.x) < 1.12 ? 2 : 0), (p.x - CELLAR_RACKS.z + 0.50) * (abs(p.z - CELLAR_RACKS.w) < 1.12 ? 2 : 0));
    return (1 - 0.6 * saturate(deep) * smoothstep(1.95, 1.75, p.y - CELLAR_FLOOR)) * lerp(0.55, 1, saturate((p.y - CELLAR_FLOOR) / 0.3));
}

half3 Stored(float3 p, half3 plain, half3 n, half3 view, half3 diff, half3 spec, half smooth, float2 uv, half baked, half walks)
{
    half4 air = _DenRoomOf[6];
    half3 lamp = UNITY_SAMPLE_TEX2D_SAMPLER(_DenBasementLamp, _DenLamps, uv).rgb, night = UNITY_SAMPLE_TEX2D_SAMPLER(_DenBasementNight, _DenLamps, uv).rgb;
    half3 light = baked > 0.5 ? (lamp * lamp * _DenLampOf[8].rgb * CELLAR_LOUD.x + night * night * (air.x * CELLAR_LOUD.y)) * TOP : CellarAir(p, n) + half3(0.085, 0.07, 0.06) * air.z;
    // The near side of the stairs, and what's under them: only the picture that their near wall is missing from shows it, and no light got in there.
    if (baked > 0.5 && plain.z < -0.5 && p.z < CELLAR_STAIRS.w) light = max(light, (CELLAR_LAMP_HIGH * _DenLampOf[8].rgb * CELLAR_LOUD.x + CELLAR_NIGHT_HIGH * (0.25 * air.x * CELLAR_LOUD.y)) * lerp(2.5, 6, saturate((p.y - CELLAR_FLOOR) / 2.4)) * smoothstep(0.5, -0.1, p.y));
    light = Eye(light, air.z, air.w);
    if (baked > 0.5)
    {
        light *= clamp(1 + dot(n - plain, normalize(half3(0.2, 0.9, -0.2))) * 1.4, 0.2, 2);
        if (p.z > CELLAR_STAIRS.w) for (int k = 0; k < (int)_DenStowed; k++) light *= 1 - 0.6 * Close(p, _DenStowAt[k], _DenStowHalf[k]);
    }
    else if (walks < 0.5 && p.z > CELLAR_STAIRS.w) light *= Stowed(p);
    light = light * Shade(p, plain) + Flash(p, n);
    half facing = saturate(dot(n, view)), rough = 1 - smooth;
    half3 r = reflect(-view, n), c = diff * light, bulb = half3(1, 0.7, 0.4) * _DenLampOf[8].w;
    c += lerp(spec, saturate(smooth), pow(1 - facing, 5)) * (lerp(half3(0.05, 0.04, 0.035), half3(0.20, 0.15, 0.10), saturate(r.y * 1.5 + 0.3)) * bulb + half3(0.04, 0.03, 0.04) * air.x) / (1 + rough * rough * 3);
    float3 at[6] = { CELLAR_BULB_AT[0].xyz, CELLAR_BULB_AT[1].xyz, CELLAR_BULB_AT[2].xyz, CELLAR_BULB_AT[3].xyz, CELLAR_FIRE_AT, CELLAR_MOON_AT };
    half3 burn[6] = { bulb, bulb, bulb * CELLAR_BULB_AT[2].w, bulb * CELLAR_BULB_AT[3].w, half3(1, 0.35, 0.1) * air.x, half3(0.3, 0.4, 0.9) * air.x };
    for (int i = 0; i < 6; i++)
    {
        float3 to = at[i] - p;
        float far = length(to);
        to /= far;
        c += spec * burn[i] * (pow(saturate(dot(n, normalize(to + view))), 8 + 700 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(plain, to) * 4) * 2 / (0.5 + far) * Beam(at[i], p));
    }
    return c + walks * diff * light * pow(1 - facing, 3) * 0.55;
}

// How much something at p is down there: past the door one light goes over into the other.
half Sunk(float3 p, half3 plain)
{
    if (!Cellared(float3(p.x, p.y, min(p.z, p.y < CELLAR_ROOF ? p.z : CELLAR_STAIRS.w - 0.01)))) return 0;
    return p.y < CELLAR_ROOF ? 1 : smoothstep(CELLAR_STAIRS.w + 0.2, CELLAR_STAIRS.w - 0.2, p.z + plain.z * 0.1);
}

// tint.a: 1 behind glass, 0 in the open air. tint.rgb: what the door's panes look like once it's open and there's a wall behind them.
half3 Outside(float3 p, half3 n, half4 tint, float still)
{
    half3 c = Yonder(p, still);
    if (tint.a < 0.5) return c;
    half3 view = normalize(_WorldSpaceCameraPos - p);
    bool bed = InBed(p);
    if (!bed) c = lerp(tint.rgb * 0.05, c, saturate(abs(n.z) * 8 - 7));
    half away = 1 - saturate(dot(n, view));
    return c * 0.92 + (still > 3.5 ? AtticAround(p, reflect(-view, n), 1) : Around(p, reflect(-view, n), bed ? 7 : 1.5)) * (0.04 + 0.6 * away * away * away * away * away); // the room, in the glass
}
#endif
