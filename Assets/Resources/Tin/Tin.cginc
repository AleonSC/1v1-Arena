// What Kick the Can's shaders share. The picture they make is what stands in front of the lens; the tape it ends up on is TinPage.shader.
// rgb: as a screen would have it. a: 1 in the light, less where somebody's shadow falls (TinShade.shader), and the page darkens that.
#include "UnityCG.cginc"

float4 _TinSun;  // where the light comes from; w: seconds
float4 _TinEye;  // which way the lens looks; w: 1 / tan of half the field of view

half3 Lin(half3 c)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return c;
    #else
    return GammaToLinearSpace(c);
    #endif
}

float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
}

float3 Real(float3 c) { return pow(max(c, 0), 2.2); }

// The sky at that height, as light
float3 Heaven(float3 d)
{
    float up = saturate(d.y), round_ = 0.5 + 0.5 * dot(normalize(d.xz + 1e-4), normalize(_TinSun.xz));
    float3 low = lerp(float3(0.62, 0.36, 0.33), float3(1.0, 0.46, 0.17), round_ * round_), mid = float3(0.60, 0.36, 0.33), high = float3(0.105, 0.21, 0.47);
    float3 c = lerp(low, mid, smoothstep(0.0, 0.26, up));
    return lerp(c, high, smoothstep(0.14, 0.62, up));
}

// From light to what a film makes of it
half3 Film(float3 c)
{
    c *= 1.55;
    c = c * (1 + c * 0.10) / (1 + c * 0.62);
    float grey = dot(c, float3(0.3, 0.59, 0.11));
    c = max(lerp(grey.xxx, c, 1.10), 0);
    return pow(saturate(c), 1 / 2.2);
}

// Far away everything has the colour of the evening
float3 Air(float3 c, float3 world)
{
    float3 d = world - _WorldSpaceCameraPos; float far = length(d);
    return lerp(c, Heaven(float3(d.x, 0.04 * far, d.z) / max(far, 0.01)) * 0.8, 1 - exp(-max(far - 9, 0) * 0.011));
}

// Anything that moves: the same evening light the street was baked in
float3 Lit(float3 paint, float3 n, float3 world, float kind)
{
    float3 v = normalize(_WorldSpaceCameraPos - world), sun = _TinSun.xyz;
    float d = dot(n, sun), low = saturate(0.35 + world.y * 0.9);
    float3 warm = float3(1.0, 0.56, 0.27) * 3.3, sky = lerp(float3(0.20, 0.15, 0.12) * low, lerp(float3(0.74, 0.50, 0.42), float3(0.46, 0.52, 0.72), saturate(n.y)), n.y * 0.5 + 0.5);
    // Vinyl lets a little of it through
    float3 c = paint * (warm * (saturate(d) + 0.16 * saturate(d + 0.5) * saturate(0.6 - d)) + sky * 1.05);
    // And something bright stands behind whoever films it, or they'd all be black
    c += paint * float3(1.0, 0.86, 0.72) * 0.50 * saturate(dot(n, normalize(v + float3(0, 0.35, 0)))) * low;
    float rim = pow(1 - saturate(dot(n, v)), 3.0) * saturate(d + 0.75);
    c += float3(1.0, 0.60, 0.32) * rim * 0.55 * (0.4 + paint);
    float3 h = normalize(v + sun); float shine = pow(saturate(dot(n, h)), 34) * 0.30;
    if (kind > 0.5 && kind < 1.5) { float3 r = reflect(-v, n); c = paint * (r.y > 0 ? Heaven(r) : float3(0.10, 0.08, 0.075)) * 1.25 + warm * pow(saturate(dot(r, sun)), 40) * 1.4 + paint * warm * saturate(d) * 0.18; shine = 0; }
    else if (kind > 4.5) { float3 r = reflect(-v, n); shine = 0; c += warm * pow(saturate(dot(r, sun)), 60) * 0.8 + Heaven(abs(r)) * 0.16 * (0.25 + 0.75 * pow(1 - saturate(dot(n, v)), 4)); }
    return c + warm * shine * 0.5;
}

// ---------------------------------------------------------------- somebody made of stiff parts and four hoses (Fair.Pose works out where they are)

float4 _Rig[33]; // seven parts of three rows each, and four hoses: three rows with a point in each, and across them the fourth
float _Shown;    // which parts of a face can be seen, a bit for each (Art/Tin/models.py has the list)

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
