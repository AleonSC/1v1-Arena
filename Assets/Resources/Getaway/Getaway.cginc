// Shared by the shaders of Getaway: a city at night after rain. There are no Unity lights at all. What the street lamps, signs and shop
// windows do is baked into Glow.png (see Art/Getaway/light.py); headlights, sirens, the helicopter's lamp and whatever flashes are the
// _Get... globals that GetawayNight.cs sets. All sums here are in linear light. What the models carry in their vertices: Art/Getaway/bench.py.
#ifndef GETAWAY_INCLUDED
#define GETAWAY_INCLUDED
#include "UnityCG.cginc"

#define FLARES 6

float4 _GetTime;                 // x: seconds, y: how wet the streets are, z: how bright the city is, w: 1 while the mirror picture is drawn
sampler2D _GetGlow;              // the streets from above. rgb: light (squared and doubled), a: how much sky is seen from there
float4 _GetHead[2];              // the headlights of both cars. xyz: between them, w: how bright
float4 _GetHeadWay[2];           // where they point
float4 _GetHeadLook[2];          // their colour
float4 _GetRed, _GetBlue;        // the two halves of the siren. xyz: where, w: how bright right now
float4 _GetSearch;               // the helicopter's lamp: where, and how bright
float4 _GetSearchAt;             // the middle of its spot on the ground, and how wide that is
float4 _GetFlare[FLARES];        // anything else that glows for a while: where, and how far it reaches
float4 _GetFlareLook[FLARES];

static const float3 MOON = float3(-0.42, 0.44, 0.79);

// A colour picked by eye, which Unity never converts: vertex colours, vectors.
float3 Pick(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

float4 GetOut(float3 c, float a)
{
    c = max(c, 0.0) * 1.12;
    c = (c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14);
    #ifdef UNITY_COLORSPACE_GAMMA
    c = pow(max(c, 0.0), 0.4545);
    #endif
    return float4(c, a);
}

float Hash(float3 p) { p = frac(p * 0.1031 + 0.071); p += dot(p, p.zyx + 31.32); return frac((p.x + p.y) * p.z * 5.17); }
float Hash2(float2 p) { return Hash(float3(p, 3.7)); }
float Noise(float3 p)
{
    float3 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
    float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
    return lerp(a, b, f.z);
}
float Flat(float2 p)
{
    float2 i = floor(p), f = p - i;
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash2(i), Hash2(i + float2(1, 0)), f.x), lerp(Hash2(i + float2(0, 1)), Hash2(i + float2(1, 1)), f.x), f.y);
}
float Fbm(float3 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.1) * 0.29 + Noise(p * 4.31 + 3.7) * 0.16; }

// What a line of a pattern covers of this spot, without crawling far away. x runs in steps of 1, and the line is `wide` of that.
float Lines(float x, float wide, float w)
{
    float d = abs(frac(x + 0.5) - 0.5);
    w = max(w, 1e-4);
    return saturate((wide * 0.5 - d) / w + 0.5) * saturate(1.0 - (w - 0.35) * 2.0) + wide * saturate((w - 0.35) * 2.0);
}

// The sky without stars or clouds: also what things mirror, and what the haze takes its colour from.
float3 Heaven(float3 way)
{
    float up = saturate(way.y);
    float3 c = lerp(float3(0.052, 0.040, 0.075), float3(0.004, 0.007, 0.022), 1.0 - pow(1.0 - up, 2.6));
    c += float3(0.150, 0.078, 0.062) * exp(-up * 7.5);                                  // the city's own light on the haze
    c += float3(0.010, 0.055, 0.092) * (exp(-up * 5.0) * (0.5 + 0.5 * way.x));          // colder over the harbour
    float moon = saturate(dot(way, MOON));
    c += float3(0.11, 0.15, 0.22) * (pow(moon, 6.0) * 0.16 + pow(moon, 60.0) * 0.5);
    return c;
}

// What the lamps and signs shed on a spot at the height of a car; a: how much sky is seen.
float4 StreetLight(float2 at)
{
    float2 uv = at / 512.0 + 0.5;
    float4 g = tex2Dlod(_GetGlow, float4(saturate(uv), 0, 0));
    #ifndef UNITY_COLORSPACE_GAMMA
    // The picture is read as it is (its import says: not a colour), so the sum is the same either way.
    #endif
    float2 out_ = max(abs(uv - 0.5) - 0.5, 0.0);
    g.rgb = lerp(g.rgb * g.rgb * 2.0, float3(0.35, 0.27, 0.18), saturate(dot(out_, out_) * 4000.0));
    return float4(g.rgb * (0.62 * _GetTime.z), g.a);
}

// rgb: what the air adds on the way to p, a: how much of what's there gets through.
float4 Air(float3 p)
{
    float3 way = p - _WorldSpaceCameraPos;
    float far = length(way);
    way /= max(far, 1e-3);
    float thick = 1.0 - exp(-max(far - 12.0, 0.0) * 0.0034 * (0.55 + 0.45 * exp(-max(p.y, 0.0) * 0.025)));
    float3 air = Heaven(normalize(float3(way.x, abs(way.y) * 0.5 + 0.03, way.z))) * 0.92;
    // The lamp of the helicopter shows in the air by itself: see GetawayBeam.
    return float4(air * thick, 1.0 - thick);
}

struct Stuff { float3 color; float3 normal; float smooth; float metal; float open; float3 glow; float thin; float coat; };

float Gloss(float3 n, float3 v, float3 l, float rough)
{
    float3 h = normalize(v + l);
    float a = max(rough * rough, 0.004), a2 = a * a, nh = saturate(dot(n, h)), d = nh * nh * (a2 - 1.0) + 1.0, lh = saturate(dot(l, h));
    return min(a2 / (d * d * max(lh * lh, 0.1) * (rough * 4.0 + 2.0)) * 0.3183, 24.0);
}

// What one light sends on to the eye.
float3 Shone(Stuff s, float3 v, float3 l)
{
    float nl = dot(s.normal, l), rough = clamp(1.0 - s.smooth, 0.10, 1.0);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);
    float3 c = s.color * ((1.0 - s.metal) * (saturate(nl) + s.thin * saturate(0.35 - nl * 0.65))) + f0 * (Gloss(s.normal, v, l, rough) * saturate(nl) * 2.2);
    return c + s.coat * (Gloss(s.normal, v, l, 0.12) * saturate(nl) * 0.09);
}

// How bright a pair of headlights is in this direction: a wide low beam with a hot middle.
float Beamed(float3 to, float3 way, float far)
{
    float3 side = normalize(float3(way.z, 0.0, -way.x));
    float ahead = dot(to, way) / max(far, 1e-3), wide = dot(to, side) / max(far, 1e-3), high = to.y / max(far, 1e-3) - way.y;
    float cone = smoothstep(0.52, 0.10, abs(wide)) * smoothstep(0.16, -0.02, high) * step(0.0, ahead);
    return cone * (0.45 + 1.9 * exp(-wide * wide * 55.0)) / (1.0 + far * far * 0.0065) * saturate(1.0 - far / 62.0);
}

// Everything that shines in the city on something at p.
float3 CityLight(Stuff s, float3 p)
{
    float3 v = normalize(_WorldSpaceCameraPos - p), n = s.normal;
    float nv = saturate(dot(n, v)), up = n.y * 0.5 + 0.5, rough = 1.0 - s.smooth;
    float3 body = s.color * (1.0 - s.metal), f0 = lerp(float3(0.04, 0.04, 0.04), s.color, s.metal);

    // The lamps hang at 6 metres: walls get theirs from the street before them, and above the lamps it gets dark.
    float4 street = StreetLight(p.xz + n.xz * 1.6);
    float low = exp(-max(p.y - 4.5, 0.0) * 0.13), high = saturate((p.y - 7.0) * 0.25);
    float3 lamps = street.rgb * low, from = lerp(0.62, 1.0, up) * lerp(1.0, 0.22, saturate(-n.y * 1.5));
    float open = lerp(s.open, 1.0, 0.15);
    float3 c = body * (lamps * from * open);
    // The glow of the whole city from the haze above it, the moon, and a little from the ground.
    float sky = lerp(street.a, 1.0, high);
    c += body * (lerp(float3(0.040, 0.030, 0.040), float3(0.066, 0.076, 0.128), up) * (open * lerp(0.35, 1.0, sky)));
    c += body * float3(0.050, 0.068, 0.105) * (saturate(dot(n, MOON)) * sky * s.open);

    // Mirrors: the sky, and the lamps themselves, which slide over whatever moves under them.
    float3 r = reflect(-v, n), f = f0 + (max(1.0 - rough, f0) - f0) * pow(1.0 - nv, 5.0), seen = Heaven(normalize(float3(r.x, max(r.y, 0.01), r.z))) * 1.3;
    float reach = r.y > 0.04 ? min(max(6.8 - p.y, 0.4) / r.y, 26.0) : 26.0;
    float3 lit = StreetLight(p.xz + r.xz * reach).rgb;
    seen = lerp(seen, lit * 0.55, saturate(0.55 - r.y * 3.0)) + lit * lit * (saturate(r.y * 4.0) * saturate(1.0 - (p.y - 4.0) * 0.4) * 0.35);
    c += seen * (f + s.coat * (0.04 + 0.60 * pow(1.0 - nv, 5.0))) * (lerp(0.12, 1.0, s.smooth) * s.open);

    [unroll] for (int i = 0; i < 2; i++)
    {
        if (_GetHead[i].w <= 0.001) continue;
        float3 to = p - _GetHead[i].xyz;
        float far = length(to), k = Beamed(to, _GetHeadWay[i].xyz, far) * _GetHead[i].w;
        c += (Shone(s, v, -to / max(far, 0.2)) + body * (0.42 * saturate(n.y))) * _GetHeadLook[i].rgb * (k * lerp(0.4, 1.0, s.open));
    }
    [unroll] for (int j = 0; j < 2; j++)
    {
        float4 at = j == 0 ? _GetRed : _GetBlue;
        if (at.w <= 0.001) continue;
        float3 to = at.xyz - p, look = j == 0 ? float3(0.80, 0.022, 0.018) : float3(0.03, 0.12, 1.0);
        float far = dot(to, to), k = saturate(1.0 - far / 1156.0);
        c += (Shone(s, v, to / sqrt(max(far, 0.05))) + body * 0.10) * look * (at.w * k * k * 3.8 / (1.0 + far * 0.022) * lerp(0.4, 1.0, s.open));
    }
    if (_GetSearch.w > 0.001)
    {
        float3 axis = normalize(_GetSearchAt.xyz - _GetSearch.xyz), to = p - _GetSearch.xyz;
        float along = dot(to, axis), off = length(to - axis * along) * length(_GetSearchAt.xyz - _GetSearch.xyz) / max(along, 0.5), wide = _GetSearchAt.w;
        float k = smoothstep(wide * 1.12, wide * 0.90, off) * (0.75 + 0.45 * smoothstep(wide * 0.5, wide, off)) + 0.05 * smoothstep(wide * 2.4, wide, off);
        c += Shone(s, v, -normalize(to)) * float3(0.90, 0.97, 1.10) * (k * _GetSearch.w * 2.0 * step(0.0, along) / (1.0 + 2.4 * dot(s.color, float3(0.3, 0.6, 0.1))));
    }
    [loop] for (int q = 0; q < FLARES; q++)
    {
        float4 at = _GetFlare[q];
        if (at.w <= 0.001) continue;
        float3 to = at.xyz - p;
        float far = dot(to, to), k = saturate(1.0 - far / (at.w * at.w));
        if (k <= 0.0) continue;
        c += (Shone(s, v, to / sqrt(max(far, 0.02))) + body * 0.12) * _GetFlareLook[q].rgb * (k * k / (1.0 + far * 0.10));
    }
    return c + s.glow;
}

// The same for something without a surface: smoke, steam, spray.
float3 HazeLight(float3 p)
{
    float4 street = StreetLight(p.xz);
    float3 c = street.rgb * (exp(-max(p.y - 4.5, 0.0) * 0.13) * 0.62) + float3(0.055, 0.055, 0.085);
    [unroll] for (int i = 0; i < 2; i++)
    {
        float3 to = p - _GetHead[i].xyz;
        c += _GetHeadLook[i].rgb * (Beamed(to, _GetHeadWay[i].xyz, length(to)) * _GetHead[i].w * 0.35);
    }
    float3 a = _GetRed.xyz - p, b = _GetBlue.xyz - p;
    float da = dot(a, a), db = dot(b, b);
    c += float3(1.0, 0.035, 0.03) * (_GetRed.w * 3.2 / (1.0 + da * 0.03) * saturate(1.0 - da / 1156.0)) + float3(0.03, 0.12, 1.0) * (_GetBlue.w * 3.6 / (1.0 + db * 0.03) * saturate(1.0 - db / 1156.0));
    if (_GetSearch.w > 0.001)
    {
        float2 off = p.xz - _GetSearchAt.xz;
        c += float3(0.36, 0.40, 0.46) * (_GetSearch.w * smoothstep(_GetSearchAt.w * 1.1, _GetSearchAt.w * 0.8, length(off)));
    }
    // Thick smoke right in front of a lamp mustn't blind whoever sits behind it.
    return c / (1.0 + max(c.r, max(c.g, c.b)) * 1.1);
}

// Quads that turn to whoever looks at them. at: the middle, size: half as wide and as high as they are, and how far they are turned, q: which corner (-1 to 1).
float3 Facing(float3 at, float3 size, float2 q)
{
    float c = cos(size.z), s = sin(size.z);
    q = float2(q.x * c - q.y * s, q.x * s + q.y * c) * size.xy;
    return at + UNITY_MATRIX_V[0].xyz * q.x + UNITY_MATRIX_V[1].xyz * q.y;
}
// The same for something long and thin: half of it is `along`, and it only turns round itself.
float3 Streak(float3 at, float3 along, float wide, float2 q)
{
    float3 side = cross(along, at - _WorldSpaceCameraPos);
    return at + along * q.y + side * (q.x * wide / max(length(side), 1e-4));
}

// Tilts n the way a surface with bumps `high` metres high would lie.
float3 Bumped(float3 n, float3 p, float high)
{
    float3 dx = ddx(p), dy = ddy(p), a = cross(dy, n), b = cross(n, dx);
    float d = dot(dx, a);
    float3 g = sign(d) * (ddx(high) * a + ddy(high) * b);
    return normalize(max(abs(d), 1e-9) * n - g);
}
#endif
