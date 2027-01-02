// Shared by the air hockey shaders: the arcade's light, which was worked out in Blender (Art/AirHockey/light.py), and what the
// ice needs to know about the game. All sums here are in linear light, whichever way the project is set.
#ifndef HOCKEY_INCLUDED
#define HOCKEY_INCLUDED
#include "UnityCG.cginc"

sampler2D _HockeyLight;  // the room's own light on everything that never moves, by its second texture coordinates
sampler2D _HockeyStrips; // the same for what the game turns up and down: red end, blue end, the lamps over the table
sampler2D _HockeyAround; // all round from over the middle of the table: 2048 x 1024

float4 _HockeyPower;     // room, red end, blue end, table lamps
half4 _HockeyRed, _HockeyBlue;

static const float2 HALF = float2(0.78, 1.45); // the table's size, as in Rules.cs
static const float CORNER = 0.19;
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

// For light that is added to what's on screen already, without knowing what that is. With gamma, plain adding would
// make faint light far too strong: this adds what it would come to on something as bright as `on`.
half4 Over(half3 c, half a, half on)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half4(Out(c + on, 0).rgb - Out(on, 0).rgb, a);
    #else
    return Out(c, a);
    #endif
}

half3 Ends(half red, half blue) { return red * _HockeyPower.y * _HockeyRed.rgb + blue * _HockeyPower.z * _HockeyBlue.rgb; }

// The light on something that never moves.
half3 Baked(float2 uv)
{
    half3 room = tex2D(_HockeyLight, uv).rgb, strips = tex2D(_HockeyStrips, uv).rgb;
    room *= room * TOP; strips *= strips * TOP;
    room *= _HockeyPower.x;
    room /= 1 + 0.7 * max(room.r, max(room.g, room.b)); // the eye gets used to what's bright
    return room + Ends(strips.r, strips.g) + strips.b * _HockeyPower.w * half3(1, 0.97, 0.92);
}

// The light on something that moves over the table: lamps from above, the glowing rails from the sides, a little from everywhere.
half3 AirLight(float3 p, half3 n)
{
    half red = saturate(0.5 - p.z / HALF.y * 0.69), blue = 1 - red;
    half side = saturate(0.55 - n.y * 0.35);
    // The rails nearby are brighter than those across the table.
    float2 to = p.xz / HALF;
    half near = 0.5 + 0.5 * saturate(dot(n.xz, to) * 0.8 + 0.2) * dot(to, to);
    return half3(0.10, 0.075, 0.15) * _HockeyPower.x + Ends(red, blue) * side * near * 0.75
         + _HockeyPower.w * half3(1, 0.97, 0.92) * (0.12 + 0.95 * saturate(n.y * 0.8 + 0.2));
}

// What a mirror at p shows in direction r, blurrier the higher lod is. The table isn't in it.
half3 Around(float3 p, float3 r, float lod)
{
    float3 lo = float3(-4.0, -0.82, -4.6), hi = float3(4.0, 2.23, 4.6);
    p = clamp(p, lo + 0.02, hi - 0.02);
    float3 d = abs(r) < 1e-4 ? 1e-4 : r;
    float3 t = max((lo - p) / d, (hi - p) / d);
    r = normalize(p + d * min(min(t.x, t.y), t.z) - float3(0, 0.45, 0));
    float2 uv = float2(atan2(r.x, r.z) * 0.15915494 + 0.5, asin(clamp(r.y, -1, 1)) * 0.31830989 + 0.5);
    half3 c = tex2Dlod(_HockeyAround, float4(uv, 0, lod)).rgb;
    return c * c * TOP * _HockeyPower.x;
}

// How far p is from the rail, on the ice.
float ToRail(float2 p)
{
    float2 q = abs(p) - HALF + CORNER;
    return CORNER - length(max(q, 0)) - min(max(q.x, q.y), 0);
}
#endif
