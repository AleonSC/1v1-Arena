// What everything on the pitch of Loose Ball has in common: the night, the floodlights behind the far stand, the rain in the air, and the
// lines on the ground that show where a kick is going. GiantsView.cs sets the numbers.
#ifndef GIANTS_AIR
#define GIANTS_AIR

float4 _GiantsSun;      // where the floodlights are; seconds
float4 _GiantsBall;     // the ball, and how hard it has just been hit
float4 _GiantsHue;      // the colour of whoever is the ball, and how loud the stand is
float4 _GiantsLane[3];  // a kick that is coming: where it starts (x, z), and which way it goes
float4 _GiantsReach[3]; // how far, how clear, how sure, and since when
float4 _GiantsCrowd;    // whose the stand is (0 to 1), the last seconds (0 to 1)

float Any(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Any(i), Any(i + float2(1, 0)), f.x), lerp(Any(i + float2(0, 1)), Any(i + float2(1, 1)), f.x), f.y);
}
float Clouds(float2 p) { return Noise(p) * 0.55 + Noise(p * 2.13 + 7.7) * 0.28 + Noise(p * 4.41 + 3.1) * 0.17; }

/// The sky, which is also what wet things show: night on top, and the light of the ground hangs in the rain above the stand.
float3 Sky(float3 d)
{
    float up = d.y;
    float3 c = lerp(float3(0.115, 0.155, 0.160), float3(0.026, 0.056, 0.080), smoothstep(0.02, 0.36, up));
    c = lerp(c, float3(0.006, 0.013, 0.026), smoothstep(0.28, 0.85, up));
    c += float3(0.24, 0.18, 0.10) * exp(-abs(up - 0.10) * 11.0) * (0.35 + 0.65 * saturate(d.z));
    c *= 0.82 + 0.36 * Clouds(d.xy / max(0.2, d.z + 1.2) * 5.0 + _GiantsSun.w * 0.012);
    return c * lerp(1.0, 0.35, saturate(-up * 3.0));
}

/// The rain between here and there, lit from behind.
float3 Fog(float3 c, float3 p)
{
    float3 v = p - _WorldSpaceCameraPos;
    float far = length(v), much = 1.0 - exp(-far * far * 0.000125);
    v /= max(far, 0.01);
    float3 air = lerp(float3(0.032, 0.072, 0.088), float3(0.110, 0.125, 0.115), saturate(0.25 + 0.75 * v.z) * smoothstep(0.02, 0.30, v.y + 0.12));
    return lerp(c, air, much);
}

/// How much of a kick's line is here (x), and how far along it (y).
float2 Lane(float2 p, float soft)
{
    float2 o = 0.0;
    for (int k = 0; k < 3; k++)
    {
        float2 r = p - _GiantsLane[k].xy, d = _GiantsLane[k].zw;
        float along = dot(r, d), off = abs(r.x * d.y - r.y * d.x), far = _GiantsReach[k].x;
        float bar = max(off - 1.25, max(-along, along - far)), tip = max(max(far - along, 0.0) - 0.01 * off, (off * 1.25 + (along - far) - 3.4) * 0.62);
        float here = smoothstep(soft, -soft, min(bar, tip)) * _GiantsReach[k].y;
        if (here > o.x) o = float2(here, along - _GiantsReach[k].w * 30.0 + 100.0 * _GiantsReach[k].z);
    }
    return o;
}

struct Stuff { float3 colour; float gloss, wet, sheen; }; // gloss: 0 cloth to 1 lacquer; wet: how much it mirrors; sheen: cloth against the light

/// The whole of the light. open: how much of the sky it sees; shade: how much of the floodlights.
float3 Lit(Stuff s, float3 p, float3 n, float shade, float open)
{
    float3 eye = normalize(_WorldSpaceCameraPos - p), sun = _GiantsSun.xyz, c = s.colour;
    float faces = dot(n, sun), front = saturate(faces), edge = pow(1.0 - saturate(dot(n, eye)), 4.0);
    float3 lamp = float3(1.0, 0.78, 0.50) * 1.75, o;
    o = c * lamp * front * shade;
    o += c * lerp(float3(0.030, 0.045, 0.030), float3(0.140, 0.205, 0.235), 0.5 + 0.5 * n.y) * open;
    o += c * float3(0.26, 0.55, 0.82) * 0.46 * saturate(dot(n, normalize(float3(30, 14, -10)))) * open;
    o += c * float3(1.0, 0.70, 0.45) * 0.30 * saturate(dot(n, normalize(float3(-6, 10, -30)))) * open;
    // Close to the ball it is a little brighter: it's white
    float3 to = _GiantsBall.xyz + float3(0.0, 2.5, -2.0) - p;
    float d2 = dot(to, to);
    o += c * float3(1.0, 0.88, 0.70) * 2.6 / (6.0 + d2) * saturate(0.35 + 0.65 * dot(n, to / sqrt(d2 + 0.01)));
    // A kick's line glows on what stands next to it
    o += c * float3(1.0, 0.26, 0.03) * 1.5 * Lane(p.xz, 1.6).x * exp(-max(p.y, 0.0) * 0.55);
    float3 h = normalize(eye + sun), r = reflect(-eye, n);
    float hard = lerp(14.0, 380.0, s.gloss * s.gloss);
    o += lamp * shade * front * pow(saturate(dot(n, h)), hard) * 3.0 * s.gloss * s.gloss;
    o += lamp * shade * s.sheen * edge * saturate(faces + 0.45) * 0.55 * (0.4 + c);
    o += Sky(r) * (s.wet * lerp(0.07, 1.0, edge)) * open;
    return o;
}

/// On film, and out.
float4 Film(float3 o, float a)
{
    o = max(0.0, o * 1.12);
    o = saturate((o * (2.51 * o + 0.03)) / (o * (2.43 * o + 0.59) + 0.14));
    #ifdef UNITY_COLORSPACE_GAMMA
    o = LinearToGammaSpace(o);
    #endif
    return float4(o * a, a);
}
#endif
