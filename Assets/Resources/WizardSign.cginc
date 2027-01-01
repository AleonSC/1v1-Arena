// The writing of Wizard Duel: signs, and a magic circle for every spell. Needs ArenaArt.cginc.
// Everything is drawn from a place p, with the edge of the sign or circle at 1, and is as sharp as the screen allows.
#ifndef WIZARD_SIGN_INCLUDED
#define WIZARD_SIGN_INCLUDED

/// How far p is from the line from a to b.
float SignBar(float2 p, float4 ab)
{
    float2 e = ab.zw - ab.xy, r = p - ab.xy;
    return length(r - e * saturate(dot(r, e) / max(dot(e, e), 0.0001)));
}

// Sixteen signs out of an alphabet of nobody's: four strokes each (x y to x y), and a ring (how high, how big; 0 is none).
static const float4 SignStrokes[64] =
{
    float4(0, .85, -.62, -.7), float4(0, .85, .62, -.7), float4(-.62, -.7, .62, -.7), float4(0, -.1, 0, -.7),          // fire
    float4(0, -.85, -.62, .7), float4(0, -.85, .62, .7), float4(-.62, .7, .62, .7), float4(-.3, .1, .3, .1),           // water
    float4(0, -.15, 0, -.95), float4(-.35, -.6, .35, -.6), float4(0, -.15, 0, -.95), float4(0, -.15, 0, -.95),         // copper
    float4(0, .95, 0, -.95), float4(0, .95, 0, -.95), float4(0, .95, 0, -.95), float4(0, .95, 0, -.95),                // pierced moon
    float4(-.5, .1, 0, .7), float4(0, .7, .5, .1), float4(-.5, -.5, 0, .1), float4(0, .1, .5, -.5),                    // rising
    float4(-.5, .8, .5, .8), float4(-.5, .8, .5, -.8), float4(.5, .8, -.5, -.8), float4(-.5, -.8, .5, -.8),            // hourglass
    float4(0, .9, .5, 0), float4(.5, 0, 0, -.9), float4(0, -.9, -.5, 0), float4(-.5, 0, 0, .9),                        // diamond
    float4(-.55, 0, .55, 0), float4(-.55, 0, .55, 0), float4(-.55, 0, .55, 0), float4(-.55, 0, .55, 0),                // salt
    float4(0, .9, 0, -.9), float4(-.45, .5, .45, .5), float4(-.3, 0, .3, 0), float4(-.45, -.5, .45, -.5),              // ladder
    float4(-.4, .9, -.4, -.3), float4(-.4, -.3, .1, -.8), float4(.1, -.8, .45, -.35), float4(-.4, .4, .3, .75),        // hook
    float4(-.5, .85, -.18, .45), float4(.5, .85, .18, .45), float4(0, -.25, 0, -.95), float4(-.3, -.65, .3, -.65),     // quicksilver
    float4(-.5, -.8, .5, -.8), float4(-.35, -.45, .35, -.45), float4(0, -.45, 0, .0), float4(0, -.45, 0, .0),          // lamp
    float4(0, .9, 0, .5), float4(0, -.9, 0, -.5), float4(.9, 0, .5, 0), float4(-.9, 0, -.5, 0),                        // sun
    float4(0, .9, 0, -.9), float4(0, .1, .5, -.5), float4(0, .1, -.5, -.5), float4(0, .9, 0, -.9),                     // root
    float4(-.4, .8, .4, .3), float4(.4, .3, -.4, -.2), float4(-.4, -.2, -.4, -.8), float4(.4, .3, .4, -.8),            // gate
    float4(-.5, -.8, -.5, .2), float4(.5, -.8, .5, .2), float4(-.5, .2, 0, .8), float4(0, .8, .5, .2)                  // house
};
static const float2 SignRings[16] =
{
    float2(0, 0), float2(0, 0), float2(.35, .46), float2(0, .48), float2(0, 0), float2(0, 0), float2(0, .2), float2(0, .6),
    float2(0, 0), float2(0, 0), float2(.1, .36), float2(.4, .36), float2(0, .34), float2(.62, .2), float2(0, 0), float2(-.3, .2)
};

/// One sign. px: how big a pixel is there.
float Sign(float2 p, float which, float px)
{
    int k = (int)fmod(abs(which) + 0.01, 16.0);
    float d = SignBar(p, SignStrokes[k * 4]);
    d = min(d, SignBar(p, SignStrokes[k * 4 + 1]));
    d = min(d, SignBar(p, SignStrokes[k * 4 + 2]));
    d = min(d, SignBar(p, SignStrokes[k * 4 + 3]));
    float2 ring = SignRings[k];
    if (ring.y > 0.0) d = min(d, abs(length(p - float2(0.0, ring.x)) - ring.y));
    return smoothstep(0.105 + px, 0.105 - px * 0.6, d) * saturate(1.3 - px * 1.2);
}

/// A line d away. Where it's thinner than a pixel it gets fainter instead.
float SignLine(float d, float wide, float px) { return smoothstep(wide + px, wide - px * 0.5, abs(d)) * saturate(wide / px * 1.2 + 0.25); }

/// A star with n points that skips k of them for each line, its points at radius big. Only inside its circle.
float SignStar(float2 p, int n, float k, float big, float turn)
{
    float away = cos(3.14159265 * k / n) * big, d = 9.0;
    for (int i = 0; i < n; i++)
    {
        float a = turn + i * 6.2831853 / n;
        d = min(d, abs(dot(p, float2(sin(a), cos(a))) - away));
    }
    return d + max(length(p) - big, 0.0) * 4.0;
}

/// n places round the middle at radius far: where p is as seen from the nearest. z: which one.
float3 SignRound(float2 p, float n, float far, float turn)
{
    float a = (atan2(p.x, p.y) - turn) / 6.2831853 * n, which = floor(a + 0.5), b = (a - which) / n * 6.2831853, r = length(p);
    return float3(sin(b) * r, cos(b) * r - far, which - n * floor(which / n));
}

/// A band of n signs between two radii.
float SignBand(float2 p, float r, float n, float far, float wide, float turn, float tag, float px)
{
    if (abs(r - far) > wide) return 0.0;
    float3 q = SignRound(p, n, far, turn);
    return Sign(q.xy / wide * 1.15, ArtHash(float2(q.z, tag)) * 16.0, px / wide * 1.15);
}

/// The magic circle of a spell (numbered as in Spells.cs; 8: the one in the middle of the hall). x: its lines, y: the glow around
/// them. drawn: 0 to 1, how much of it is there yet. t: seconds. px: how big a pixel is.
float2 MagicCircle(float2 p, float spell, float drawn, float t, float px)
{
    float r = length(p), a = atan2(p.x, p.y);
    if (r > 1.0) return float2(0.0, 0.0);
    int s = (int)(spell + 0.5);
    // It writes itself: round and round, from the outside in.
    float pen = saturate((drawn * 1.5 - frac(a / 6.2831853 + 0.5 + r * 0.35) * 0.6 - (1.0 - r) * 0.55) * 6.0);
    if (pen <= 0.0) return float2(0.0, 0.0);

    float l = SignLine(r - 0.965, 0.010, px) + SignLine(r - 0.925, 0.004, px) + SignLine(r - 0.755, 0.007, px);
    l += SignBand(p, r, s == 0 ? 12.0 : 20.0, 0.84, 0.072, t * 0.12, spell * 7.0 + 1.0, px);
    float star = 9.0, more = 0.0;
    if (s == 1)                                 // fire: three triangles, and tongues round the outside
    {
        star = SignStar(p, 9, 3.0, 0.74, t * 0.25);
        float3 q = SignRound(p, 9.0, 0.36, -t * 0.5);
        more = SignLine(abs(q.x) * 1.6 + q.y - 0.07, 0.008, px) * step(-0.05, q.y) + SignLine(r - 0.30, 0.007, px);
        more += Sign(p / 0.19, 0.0, px / 0.19);
    }
    else if (s == 2)                            // ice: a snowflake in a hexagon
    {
        star = SignStar(p, 6, 1.0, 0.75, 0.5235988 + t * 0.1);
        float3 q = SignRound(p, 6.0, 0.0, t * 0.1); q.x = abs(q.x);
        float flake = q.x + step(0.70, q.y) * 9.0;
        for (int k = 0; k < 3; k++) flake = min(flake, SignBar(q.xy, float4(0.0, 0.2 + k * 0.16, 0.15 - k * 0.025, 0.33 + k * 0.145)));
        more = SignLine(flake, 0.010, px) + 0.7 * SignLine(r - 0.16, 0.006, px);
    }
    else if (s == 3)                            // barrier: hexagon in hexagon
    {
        star = min(SignStar(p, 6, 1.0, 0.75, t * 0.15), SignStar(p, 6, 1.0, 0.60, -t * 0.22));
        star = min(star, SignStar(p, 6, 1.0, 0.44, t * 0.3));
        more = SignLine(r - 0.27, 0.007, px) + Sign(p / 0.2, 6.0, px / 0.2);
    }
    else if (s == 4)                            // lightning: a sharp star with seven points
    {
        star = SignStar(p, 7, 3.0, 0.75, -t * 0.5);
        float jag = abs(frac(a / 6.2831853 * 14.0 + t * 0.4) - 0.5);
        more = SignLine(r - 0.42 - jag * 0.16, 0.009, px) * 0.9 + SignLine(r - 0.13, 0.006, px);
    }
    else if (s == 5)                            // levitation: a wheel with eight points, arrows going up, small moons
    {
        star = SignStar(p, 8, 3.0, 0.75, t * 0.12);
        float3 q = SignRound(p, 8.0, 0.44 + 0.05 * sin(t * 2.0), -t * 0.2);
        more = SignLine(abs(q.x) + q.y, 0.011, px) * step(abs(q.x), 0.075) + SignLine(r - 0.235, 0.007, px) + SignLine(r - 0.20, 0.004, px);
        more += Sign(p / 0.15, 4.0, px / 0.15);
    }
    else if (s == 6)                            // vortex: arms that wind inward
    {
        float arm = frac((a + 3.2 * log(max(r, 0.02)) + t * 1.3) / 6.2831853 * 5.0) - 0.5;
        star = abs(arm) * r * 1.05 + step(0.75, r) * 9.0;
        float3 q = SignRound(p, 5.0, 0.60, -t * 0.6);
        more = SignLine(length(q.xy) - 0.085, 0.006, px) + SignLine(length(q.xy - float2(0.03, 0.0)) - 0.06, 0.005, px) + SignLine(r - 0.2, 0.009, px);
    }
    else if (s == 7)                            // blink: a clock that has lost its way
    {
        float3 q = SignRound(p, 12.0, 0.66, 0.0);
        star = max(abs(q.x), abs(q.y) - (fmod(q.z, 3.0) < 0.5 ? 0.075 : 0.035));
        float2 m = p - float2(sin(t * 2.0), cos(t * 2.0)) * 0.13;
        more = SignLine(r - 0.5, 0.006, px) + SignLine(length(p) - 0.36, 0.008, px) + SignLine(length(m) - 0.23, 0.007, px);
        more += SignLine(SignBar(p, float4(0.0, 0.0, sin(-t * 5.0) * 0.44, cos(-t * 5.0) * 0.44)), 0.008, px);
    }
    else if (s == 8)                            // the hall's own
    {
        star = SignStar(p, 7, 2.0, 0.75, t * 0.05);
        float3 q = SignRound(p, 7.0, 0.53, -t * 0.08);
        more = SignLine(length(q.xy) - 0.085, 0.005, px) + Sign(q.xy / 0.075, q.z + 3.0, px / 0.075) * 0.9 + SignLine(r - 0.32, 0.005, px) + SignLine(r - 0.29, 0.003, px);
        more += SignBand(p, r, 9.0, 0.22, 0.05, t * 0.1, 5.0, px);
    }
    else                                        // spark: a compass
    {
        float2 q = abs(mul(float2x2(cos(t), sin(t), -sin(t), cos(t)), p));
        star = abs(q.x + q.y + 1.9 * sqrt(q.x * q.y) - 0.72) * 0.6;
        more = SignLine(r - 0.3, 0.009, px);
    }
    if (r < 0.755) l += SignLine(star, 0.008, px) + more;
    float glow = exp(-abs(r - 0.965) * 30.0) + 0.6 * exp(-abs(r - 0.755) * 24.0) + (r < 0.755 ? 0.55 * exp(-star * 22.0) : 0.0);
    float beat = 0.85 + 0.15 * sin(r * 14.0 - t * 5.0);
    float wet = 1.0 + 2.0 * saturate(1.0 - pen) * step(0.001, pen);     // bright where the pen just was
    return float2(min(l, 1.3) * wet, glow) * pen * beat * saturate((1.0 - r) * 30.0);
}

#endif
