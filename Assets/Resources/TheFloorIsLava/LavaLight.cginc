// The light in the house where the floor is lava, for everything in it: the house itself, what moves, and the kids (through
// Den.shader). It was worked out in Blender (Art/TheFloorIsLava/light.py). All sums here are in linear light.
#ifndef LAVA_LIGHT_INCLUDED
#define LAVA_LIGHT_INCLUDED

sampler2D _LavaLight, _LavaHeat;      // on everything that never moves, by its second texture coordinates: the lamps, and what the lava gives
sampler2D _LavaAirRoom, _LavaAirHeat; // the same in the air, over the floor plan: downstairs in the lower half, upstairs in the upper
sampler2D _LavaMap;                   // how far the nearest thing that stands in the lava is, over 0.8 m: red upstairs, green downstairs
sampler2D _LavaFlow;                  // clouds, cracks, finer clouds: textures.py

float4 _LavaNow;       // seconds played; how bright the bedroom's lava is, everything else's upstairs, and downstairs
half4 _LavaPower;      // the lamps
float4 _LavaFeet[2];   // where each kid would land, and how high up they are
half4 _LavaTeam[2];    // their colours; alpha: 0 if they aren't to be seen
float4 _LavaSpouts[2]; // where it spouts, and: under 0 quiet, to 1 it boils, to 2 it shoots up
float4 _LavaThings[16]; // what moves and stands in it: the middle, and how wide; 0 if there's none

static const float UPPER = 5.2, STAIR_FROM = 24.8, STAIR_TO = 17, STAIR_LEFT = 15.5, STAIR_RIGHT = 18.3;
static const float2 PLAN_FROM = float2(-15.5, -7), PLAN_SPAN = float2(38.4, 36);
static const half3 HOT = half3(1, 0.30, 0.055); // the colour of its light

// How high it is here. Same as House.LavaAt, but for the ceilings downstairs: they are just under it.
float LavaAt(float3 p)
{
    if (p.y > UPPER - 0.35 && (p.x < 13.2 || p.z > STAIR_FROM)) return UPPER;
    if (p.x < STAIR_LEFT || p.x > STAIR_RIGHT || p.z < STAIR_TO || p.z > STAIR_FROM) return 0;
    return UPPER * (p.z - STAIR_TO) / (STAIR_FROM - STAIR_TO);
}

// 1 in the bedroom, where there's still carpet at the start.
float Bedroom(float3 p) { return step(UPPER - 1, p.y) * step(p.z, 22.02) * step(p.x, 6); }

// How long ago this spot melted. Same as House.MeltsAt, with a ragged edge.
float Melted(float3 p, half rough)
{
    float at = p.z < 2.6 ? 3.6 : lerp(1.7, 0.5, saturate((p.z - 2.6) / 12));
    return _LavaNow.x + 9 * (1 - Bedroom(p)) - at + (rough - 0.5) * 0.9;
}

half Glows(float3 p) { return Bedroom(p) > 0.5 ? _LavaNow.y : p.y > 2.6 ? _LavaNow.z : _LavaNow.w; }

// Which half of the pictures from above: the stairwell is one room, and goes from one to the other.
float Upstairs(float3 p) { return p.x > 13.35 && p.z > 14.85 ? smoothstep(1.0, 2.6, p.y) : step(4.9, p.y); }

half3 Kept(sampler2D from, float2 uv) { half3 c = tex2Dlod(from, float4(uv, 0, 0)).rgb; return c * c * 4; }

void Air(float3 p, out half3 room, out half2 hot)
{
    float2 uv = (p.xz - PLAN_FROM) / PLAN_SPAN;
    uv.y = clamp(uv.y, 0.004, 0.996) * 0.5;
    float up = Upstairs(p);
    room = lerp(Kept(_LavaAirRoom, uv), Kept(_LavaAirRoom, uv + float2(0, 0.5)), up) * _LavaPower.rgb;
    half3 heat = lerp(Kept(_LavaAirHeat, uv), Kept(_LavaAirHeat, uv + float2(0, 0.5)), up);
    half most = lerp(_LavaNow.w, _LavaNow.z, up);
    hot = half2(heat.r * _LavaNow.y + heat.g * most, heat.b * lerp(most, _LavaNow.y, Bedroom(p)));
}

// What a geyser throws on things.
half3 Spouting(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < 2; i++)
    {
        float s = _LavaSpouts[i].w;
        if (s <= 0) continue;
        float3 to = _LavaSpouts[i].xyz + float3(0, clamp(p.y - _LavaSpouts[i].y, 0.1, s > 1 ? 2.2 : 0.3), 0) - p;
        float far = dot(to, to) + 0.15;
        c += HOT * (s > 1 ? 2.2 : 0.35 * s) * saturate(dot(n, to) / sqrt(far) * 0.7 + 0.3) / far;
    }
    return c;
}

half3 AirInHouse(float3 p, half3 n, out half3 room, out half2 hot)
{
    Air(p, room, hot);
    return room * (0.66 + 0.34 * n.y) + HOT * (hot.x * (0.5 - 0.5 * n.y) + hot.y * (0.5 + 0.5 * n.y)) + Spouting(p, n);
}

// What something smooth mirrors: the room, and the lava with its cracks.
half3 MirrorInHouse(float3 p, half3 r, half rough, half3 room, half2 hot)
{
    float down = max(0.02, -r.y), low = LavaAt(p);
    float2 at = p.xz + r.xz * min((p.y - low) / down, 8);
    half cracks = tex2Dlod(_LavaFlow, float4(at * 0.23, 0, 1 + rough * 5)).g;
    half3 lava = HOT * (2.6 * Glows(float3(p.x, low + 0.05, p.z))) * lerp(1.7, 0.35, smoothstep(0.05, 0.5, cracks));
    half wide = 0.04 + 0.5 * rough;
    return lerp(room * (0.8 + 0.5 * saturate(r.y)) + HOT * hot.y * 0.5, lava, smoothstep(-wide, wide, -r.y - 0.03));
}

// The air over it glows, more the further one looks through it.
half3 Haze(half3 c, float3 p)
{
    float far = distance(p, _WorldSpaceCameraPos), high = max(0, p.y - LavaAt(p));
    half f = (1 - exp(-far * 0.03)) * exp(-high * 0.6) * 0.42 * Glows(p);
    return lerp(c, HOT * 1.1, saturate(f));
}

// Somebody or something that moves through the house.
half3 InHouse(float3 p, half3 n, half3 view, half3 diff, half3 spec, half smooth)
{
    half3 room; half2 hot;
    half3 light = AirInHouse(p, n, room, hot) + 0.05;
    half rough = 1 - smooth, facing = saturate(dot(n, view)), edge = pow(1 - facing, 3);
    half3 shine = lerp(spec, saturate(smooth + spec), edge * (1 - facing) * (1 - facing)) / (1 + rough * rough * 3);
    half3 c = diff * light + MirrorInHouse(p, reflect(-view, n), rough, room, hot) * shine;
    c += (diff * 0.9 + 0.03) * edge * (room * 0.9 + HOT * hot.x * 0.6 * saturate(0.6 - n.y)); // they stand out from what's behind them
    return Haze(c, p);
}
#endif
