// The light in Say Cheese's hall, shared by everything in it. Art/SayCheese/see.mjs draws with this same file in a browser, so
// it keeps to what both HLSL and GLSL understand: no mul(), no casts, and every number with its point.

float4 _ConSpot;  // the spotlight: x and z on the floor, how wide, how bright
float4 _ConTime;  // x: seconds

// Somebody's legs and arms as they walk. p: a spot on them as they were made, looking to -z. walk: how far they are with a left and a
// right step (0 to 2 pi, or less than 0 for a head, which has no legs), how much they walk (0 to 1), and how they were made: see Venue.Stride. arm: 1 for
// an arm that hangs down, or 0.
float3 Stride(float3 p, float4 walk, float arm)
{
    float side = clamp(p.x * 25.0, -1.0, 1.0) * step(0.0, walk.x), legs = (1.0 - arm) * (1.0 - smoothstep(0.24, 0.30, abs(p.x)));
    float leg = 0.42 * walk.y * sin(walk.x), down = max(0.86 - p.y, 0.0), low = clamp(1.36 - p.y, 0.0, 0.62);
    float lift = max(0.0, -side * cos(walk.x)) * walk.y, shin = max(0.46 - p.y, 0.0); // the foot that's on its way to the front
    p.z += legs * (side * down * (leg - walk.z) + lift * shin * 0.55) - arm * side * low * (leg - walk.z) * 0.75;
    p.y += legs * lift * (0.05 * down + 0.17 * shin);
    return p;
}

// How somebody sways on their feet: h is how high up on them, foot where they stood at first, going how much they walk.
float3 Sway(float3 world, float2 foot, float going)
{
    float each = frac(sin(dot(foot, float2(12.9898, 78.233))) * 43758.5453), h = max(world.y, 0.0), t = _ConTime.x * (0.8 + 0.7 * each) + each * 40.0;
    world.x += sin(t) * h * h * 0.011;
    world.z += sin(t * 0.73 + 1.7) * h * h * 0.009;
    world.y += each > 0.90 ? abs(sin(t * 2.6)) * 0.07 * step(0.0, sin(t * 0.21)) * (1.0 - going) : 0.0; // some are too excited to stand still
    return world;
}

// Colours are given as they'd be picked on a screen, and come back like that.
float3 Bright(float3 c) { return c * c * (c * 0.305 + 0.682) + c * 0.0125; }

float3 Curve(float3 x)
{
    float3 y = x * x, z = y * y;
    return 15.5 * z * y - 40.14 * z * x + 31.96 * z - 6.868 * y * x + 0.4298 * y + 0.1191 * x - 0.00232;
}

// From light to a picture, as the mockup had it: the curve is AgX with some contrast (after Benjamin Wrensch), then a warm print of it.
float3 Film(float3 c)
{
    c = max(c * 0.93, float3(0.0, 0.0, 0.0));
    c = float3(dot(c, float3(0.842479, 0.078434, 0.079224)), dot(c, float3(0.042328, 0.878469, 0.079166)), dot(c, float3(0.042376, 0.078434, 0.879143)));
    c = Curve(saturate((log2(max(c, float3(0.0000001, 0.0000001, 0.0000001))) + 12.47393) / 16.5));
    c = pow(saturate(c), float3(1.12, 1.12, 1.12));
    float grey = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = float3(grey, grey, grey) + (c - float3(grey, grey, grey)) * 1.0;
    c = saturate(float3(dot(c, float3(1.196879, -0.098021, -0.099030)), dot(c, float3(-0.052897, 1.151903, -0.098961)), dot(c, float3(-0.052972, -0.098043, 1.151074))));
    grey = dot(c, float3(0.2126, 0.7152, 0.0722));
    c *= lerp(float3(1.0, 0.985, 0.95), float3(1.0, 0.94, 0.85), grey * grey); // white is the warm white of the lamps
    return lerp(c, c * (c * 1.1 + 0.45), step(c, float3(0.5, 0.5, 0.5)));
}

float3 Warm() { return float3(1.0, 0.76, 0.51) * 0.3183; }

// How much light a number stands for: 1 is BRIGHTEST in build.py
float Lit(float k) { return k * k * 24.0; }

// What the hundreds of small lamps and all the walls add, everywhere
float3 Rest() { return float3(1.0, 0.84, 0.70) * 0.3183; }

float Beam(float3 world) { return _ConSpot.w * (1.0 - smoothstep(_ConSpot.z * 0.80, _ConSpot.z, distance(world.xz, _ConSpot.xy))); }

// The hall: light is what falls on a spot, worked out beforehand with everybody in place.
float3 HallLight(float3 colour, float light, float3 world)
{
    return Film(Bright(colour) * (Warm() * Lit(light) + Rest() * 0.95 + float3(1.0, 0.93, 0.82) * Beam(world) * (0.6 + 2.0 * light)));
}

// People: open is how much of the ceiling a spot on them sees past themselves and whoever stands next to them. lamp: where most of the
// light comes from where they stand, and how much there is above their heads.
float3 PeopleLight(float3 colour, float3 n, float3 toEye, float open, float4 lamp, float3 world)
{
    float free = saturate(open / (0.10 + 0.80 * saturate(n.y * 0.5 + 0.5)));
    float straight = saturate(dot(n, lamp.xyz)) / max(lamp.y, 0.45);
    float soft = 0.55 * open + 0.50 * straight * free * free;
    float shine = pow(1.0 - saturate(dot(n, toEye)), 4.0) * open * 0.12;
    return Film(Bright(colour) * (Warm() * Lit(lamp.w) * soft + Rest() * 2.0 * open + float3(1.0, 0.93, 0.82) * Beam(world) * 2.4 * open) + Warm() * Lit(lamp.w) * shine);
}

// Things that shine by themselves.
float3 Shining(float3 colour, float how) { return Film(Bright(colour) * how); }
