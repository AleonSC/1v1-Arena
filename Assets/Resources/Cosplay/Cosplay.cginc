// The light in Say Cheese's hall, shared by everything in it. Art/Cosplay/see.mjs draws with this same file in a browser, so
// it keeps to what both HLSL and GLSL understand: no mul(), no casts, and every number with its point.

float4 _ConSpot;  // the spotlight: x and z on the floor, how wide, how bright
float4 _ConTime;  // x: seconds

// How somebody sways on their feet: h is how high up on them, foot where they stand.
float3 Sway(float3 world, float2 foot)
{
    float each = frac(sin(dot(foot, float2(12.9898, 78.233))) * 43758.5453), h = max(world.y, 0.0), t = _ConTime.x * (0.8 + 0.7 * each) + each * 40.0;
    world.x += sin(t) * h * h * 0.011;
    world.z += sin(t * 0.73 + 1.7) * h * h * 0.009;
    world.y += each > 0.90 ? abs(sin(t * 2.6)) * 0.07 * step(0.0, sin(t * 0.21)) : 0.0; // some are too excited to stand still
    return world;
}

// Colours are given as they'd be picked on a screen, and come back like that.
float3 Bright(float3 c) { return c * c * (c * 0.305 + 0.682) + c * 0.0125; }
float3 Film(float3 c)
{
    c = max(c, float3(0.0, 0.0, 0.0));
    float grey = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = lerp(float3(grey, grey, grey), c, 0.80) * 0.80; // a phone's camera doesn't see colours as loud as they are painted
    c = saturate(c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14));
    return pow(c, float3(0.4545, 0.4545, 0.4545));
}

float3 Warm() { return float3(1.0, 0.875, 0.755); }

// What reaches the eye from this far away: a bit of dust in the air, lit by the lamps.
float3 Air(float3 c, float far) { return lerp(c, float3(0.115, 0.088, 0.062), 1.0 - exp(-far * 0.0030)); }

float Beam(float3 world) { return _ConSpot.w * (1.0 - smoothstep(_ConSpot.z * 0.86, _ConSpot.z, distance(world.xz, _ConSpot.xy))); }

// The hall: open is how much of the ceiling a spot can see, worked out beforehand.
float3 HallLight(float3 colour, float open, float3 n, float3 world, float far)
{
    if (world.y < 0.05 && n.y > 0.5) open *= 0.62; // so many people take most of the light from the floor
    float3 c = Bright(colour) * Warm() * (0.04 + 1.50 * open * open + 0.22 * open) * 0.80;
    c += Bright(colour) * float3(1.0, 0.96, 0.9) * Beam(world) * 0.9;
    return Film(Air(c, far));
}

// People: light comes from above, and in a crowd little of it gets down to their feet.
float3 PeopleLight(float3 colour, float3 n, float3 toEye, float3 world, float far)
{
    float up = n.y * 0.5 + 0.5, deep = smoothstep(-0.1, 1.45, world.y);
    float open = (0.13 + 0.87 * up * up) * (0.14 + 0.86 * deep);
    float front = saturate(dot(n, normalize(float3(-0.35, 0.55, -0.75))));  // the balcony has lamps of its own
    float rim = pow(1.0 - saturate(dot(n, toEye)), 3.0) * up * 0.22 * deep;
    float3 c = Bright(colour) * (Warm() * (open * 1.30 + rim) + float3(1.0, 0.94, 0.86) * front * 0.46 * (0.35 + 0.65 * deep));
    c += Bright(colour) * float3(1.0, 0.96, 0.9) * Beam(world) * (0.4 + 0.75 * up);
    return Film(Air(c, far));
}

// Things that shine by themselves.
float3 Shining(float3 colour, float how) { return lerp(colour, float3(1.0, 1.0, 1.0), how - 1.0) * how; }
