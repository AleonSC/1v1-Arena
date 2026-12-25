// The light of two sabers. Needs ArenaArt.cginc.
#ifndef SABER_LIT_INCLUDED
#define SABER_LIT_INCLUDED

#define SABER_LIMBS 6           // in half a duelist, as in SaberLight.cs

sampler2D _MapA;                // rgb: colour (0.5 leaves the paint alone), a: roughness
sampler2D _MapB;                // rg: slopes, b: dirt in the hollows
float4 _Skin;                   // x: tiles per metre, y: how strong the bumps are, z: metal, w: how much light passes through
float4 _Look;                   // x: kind (1 lamp), y: roughness added, z: patchiness

float4 _Burn;                   // rgb: what a duelist flares up in when struck, w: how strongly (Duelist.Flare)

float4 _SaberLow[2];            // xyz: where each blade starts
float4 _SaberHigh[2];           // xyz: and ends
float4 _SaberLight[2];          // rgb: the light of one metre of it
float4 _SaberFlash;             // xyz: where the blades last met
float4 _SaberFlashLight;        // rgb
float4 _SaberLimbA[24];         // xyz: one end of a limb, w: how thick it is there
float4 _SaberLimbB[24];         // xyz, w: the other end
float4 _SaberBody[4];           // a ball round each half of a duelist, to skip what the light misses anyway

/// How much of a lamp is left at p with the duelists in between. wide: how big the lamp is, for softer edges further away.
float SaberShade(float3 p, float3 lamp, float wide)
{
    float3 d = lamp - p;
    float dd = max(dot(d, d), 0.0001), far = sqrt(dd), left = 1.0;
    for (int k = 0; k < 4; k++)
    {
        float3 m = _SaberBody[k].xyz - p;
        float3 off = m - d * saturate(dot(m, d) / dd);
        if (dot(off, off) > _SaberBody[k].w * _SaberBody[k].w) continue;
        for (int j = 0; j < SABER_LIMBS; j++)
        {
            // Nearest points of the ray and the limb.
            float4 a = _SaberLimbA[k * SABER_LIMBS + j], b = _SaberLimbB[k * SABER_LIMBS + j];
            float3 e = b.xyz - a.xyz, r = p - a.xyz;
            float ee = max(dot(e, e), 0.0001), f = dot(e, r), c = dot(d, r), g = dot(d, e);
            float s = saturate((g * f - c * ee) / max(dd * ee - g * g, 0.00001));
            float t = saturate((g * s + f) / ee);
            s = saturate((g * t - c) / dd);
            float clear = length(r + d * s - e * t) - lerp(a.w, b.w, t);
            float soft = 0.012 + wide * s;
            float here = smoothstep(-soft, soft, clear);
            // Neither what p is on itself nor what holds the lamp counts.
            here = lerp(1.0, here, smoothstep(0.03, 0.16, s * far) * smoothstep(0.02, 0.22, (1.0 - s) * far));
            left = min(left, here);
        }
    }
    return left;
}

/// One blade.
float3 SaberBlade(int i, ArtMatter m, float3 p, float3 v, float3 f0, float3 body)
{
    float3 low = _SaberLow[i].xyz - p, high = _SaberHigh[i].xyz - p, n = m.normal, light = _SaberLight[i].rgb;
    float3 whole = high - low;
    float size = length(whole);
    if (size < 0.01) return float3(0.0, 0.0, 0.0);

    // What reaches the surface from the part of the line it can see.
    float na = dot(n, low), nb = dot(n, high);
    float3 a = low, b = high;
    if (na < 0.0 && nb > 0.0) a = lerp(low, high, na / (na - nb));
    else if (nb < 0.0 && na > 0.0) b = lerp(low, high, na / (na - nb));
    float la = length(a), lb = length(b), near = 2.0 / (la * lb + dot(a, b) + 0.22); // the last bit keeps what is right next to it from burning out
    float reach = size * near;
    if (reach * max(light.r, max(light.g, light.b)) < 0.0015) return float3(0.0, 0.0, 0.0);
    float facing = max(0.0, 0.5 * (dot(n, a) / max(la, 0.001) + dot(n, b) / max(lb, 0.001)));
    facing *= length(b - a) / size;
    float behind = m.thin * 0.3 * saturate(-0.5 * (na / max(length(low), 0.001) + nb / max(length(high), 0.001)));

    // Its shine: from the spot on the line nearest to where the mirrored eye looks.
    float3 r = reflect(-v, n);
    float along = dot(r, whole);
    float t = saturate((dot(r, low) * along - dot(low, whole)) / max(size * size - along * along, 0.0001));
    float3 spot = low + whole * t;
    float away = max(length(spot), 0.03);
    spot /= away;
    float rough = max(m.rough, 0.2), spread = rough * rough;
    float gloss = ArtGloss(n, v, spot, rough) * saturate(dot(n, spot)) * spread / saturate(spread + 0.5 * size / away) / (away * away + 0.02) * size;

    float3 from = p + n * 0.012;
    float shade = 0.5 * (SaberShade(from, p + lerp(low, high, 0.22), 0.3) + SaberShade(from, p + lerp(low, high, 0.76), 0.3));
    return light * shade * (body * (facing + behind) * reach * m.ao + f0 * gloss);
}

/// What it is made of, before any light falls on it. n: the way it faces, before the bumps.
ArtMatter SaberMatter(float3 n, float4 along, float2 uv, float4 paint)
{
    float3 t = normalize(along.xyz - n * dot(along.xyz, n) + float3(0.00001, 0.0, 0.0)), b = cross(n, t) * along.w;
    float2 at = uv * _Skin.x;
    float4 a = tex2D(_MapA, at), k = tex2D(_MapB, at);
    float2 slope = (k.rg * 2.0 - 1.0) * _Skin.y;

    ArtMatter m;
    m.normal = normalize(n + t * slope.x + b * slope.y);
    m.albedo = ArtLinear(paint.rgb) * a.rgb * 2.0;
    m.rough = clamp(a.a + _Look.y + (0.5 - paint.a) * 1.2, 0.08, 1.0);
    m.metal = _Skin.z;
    m.ao = k.b;
    m.glow = float3(0.0, 0.0, 0.0);
    m.thin = _Skin.w;
    if (_Look.z > 0.0)
    {
        float worn = ArtFbm3(uv * 0.9 + 3.0) - 0.5;
        m.albedo *= 1.0 + worn * _Look.z * 1.6;
        m.rough = saturate(m.rough + worn * _Look.z * 0.5);
    }
    return m;
}

/// The light one point sends to the eye. n: the way it faces, before the bumps.
float3 SaberShine(ArtMatter m, float3 p, float3 v, float3 n, float front)
{
    float nv = max(dot(m.normal, v), 0.02);
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), m.albedo, m.metal), body = m.albedo * (1.0 - m.metal * 0.6); // metal has next to nothing to mirror here, so it stays a bit of a solid
    f0 += (max(float3(1.0 - m.rough, 1.0 - m.rough, 1.0 - m.rough), f0) - f0) * pow(1.0 - nv, 5.0) * 0.6;

    // A trace of night sky, so that nobody disappears altogether.
    float3 light = body * lerp(_ArtGround.rgb, _ArtZenith.rgb, m.normal.y * 0.5 + 0.5) * m.ao;
    light += _ArtSun.rgb * (body * saturate(dot(m.normal, _ArtSunDir.xyz)) + float3(0.12, 0.12, 0.12) * pow(1.0 - nv, 3.0) * saturate(dot(m.normal, _ArtSunDir.xyz) + 0.5)) * m.ao;

    light += SaberBlade(0, m, p, v, f0, body) + SaberBlade(1, m, p, v, f0, body);

    float3 to = _SaberFlash.xyz - p;
    float d2 = dot(to, to);
    to *= rsqrt(max(d2, 0.0001));
    light += _SaberFlashLight.rgb / (d2 + 0.2) * (body * saturate(dot(m.normal, to) * 0.8 + 0.2) * m.ao + f0 * saturate(dot(m.normal, to)) * ArtGloss(m.normal, v, to, max(m.rough, 0.3)));
    light += ArtLinear(_Burn.rgb) * _Burn.w * (0.3 + 1.7 * (1.0 - nv) * (1.0 - nv)) * m.ao;
    light += m.glow;
    // The inside of a robe seen edge-on, or its outline would sparkle.
    return front > 0.0 ? light : light * smoothstep(0.05, 0.4, dot(n, v));
}

float3 SaberSurface(float3 p, float3 eye, float3 normal, float4 along, float2 uv, float4 paint, float front)
{
    if (_Look.x > 0.5) return ArtLinear(paint.rgb) * 2.6;
    float3 n = normalize(normal * front);
    return SaberShine(SaberMatter(n, along, uv, paint), p, normalize(eye - p), n, front);
}

#endif
