// What the shaders of Last Two Standing share: the sun, the sky, lamps and fires, fog, and how light goes onto film.
#ifndef STANDING_INCLUDED
#define STANDING_INCLUDED

#include "UnityCG.cginc"

sampler2D _Grime;
float4 _StandingNow;      // seconds, and how much brighter it is than in a fight: 0, but for the intro
float4 _StandingLamps[6]; // where, and 1 / how far each goes
float4 _StandingGlows[6]; // their colours

static const float3 Fog = float3(0.254, 0.216, 0.171), Sun = float3(1.0, 0.597, 0.314) * 4.2;

float3 Tone(float3 c)
{
    float l = dot(c, float3(0.3, 0.56, 0.14));
    c = lerp(l.xxx, c, 0.62) * float3(1.02, 1.0, 0.95) * (1.75 / 0.6 * (1.0 + _StandingNow.y));
    float3 v = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
    v = (v * (v + 0.0245786) - 0.000090537) / (v * (0.983729 * v + 0.4329510) + 0.238081);
    return saturate(float3(dot(v, float3(1.60475, -0.53108, -0.07367)), dot(v, float3(-0.10208, 1.10813, -0.00605)), dot(v, float3(-0.00327, -0.07276, 1.07602))));
}

/// Light in, what goes on the screen out.
float4 Film(float3 c, float alpha)
{
    c = Tone(max(c, 0.0));
    #ifdef UNITY_COLORSPACE_GAMMA
    c = LinearToGammaSpace(c);
    #endif
    return float4(c, alpha);
}

/// A colour from a picture. Pictures are read as they are, whatever the project does with colours.
float3 Paint(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

/// The same through the haze that lies between. It comes last, on top of the film: like that it stays as grey as it is meant to be.
float4 Hazy(float3 c, float far, float alpha)
{
    c = lerp(LinearToGammaSpace(Fog), LinearToGammaSpace(Tone(max(c, 0.0))), exp(-far * far * 0.00042));
    #ifndef UNITY_COLORSPACE_GAMMA
    c = Paint(c);
    #endif
    return float4(c, alpha);
}

float3 SkyLight(float3 n)
{
    float h = max(n.y, 0.0);
    float2 p = float2(n.x, -n.z) / (h + 0.22);
    float a = tex2Dlod(_Grime, float4(p * 0.07 + _StandingNow.x * 0.0011, 0.0, 1.0)).r * 0.6 + tex2Dlod(_Grime, float4(p * 0.17 - _StandingNow.x * 0.0017, 0.0, 1.0)).r * 0.4;
    float3 c = lerp(Fog, lerp(float3(0.105, 0.105, 0.108), float3(0.3, 0.28, 0.255), smoothstep(0.25, 0.8, a)), smoothstep(0.0, 0.38, h));
    float s = max(dot(n, normalize(float3(-0.62, 0.3, 0.52))), 0.0);
    return c + float3(1.0, 0.6, 0.32) * (pow(s, 7.0) * 0.34 + pow(s, 90.0) * 0.55) * (1.2 - a);
}

/// The normal with what a picture adds to it. No tangents are needed: which way the picture lies follows from how it runs over the screen.
float3 Bumped(float3 n, float3 world, float2 uv, float3 bump)
{
    float3 px = ddx(world), py = ddy(world);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(py, n), b = cross(n, px), t = a * ux.x + b * uy.x, s = a * ux.y + b * uy.y;
    float big = max(dot(t, t), dot(s, s));
    if (big < 1e-20) return n;
    float side = dot(cross(px, py), n) < 0.0 ? -1.0 : 1.0;
    bump = bump * 2.0 - 1.0;
    return normalize((t * bump.x + s * bump.y) * (side / sqrt(big)) + n * bump.z);
}

/// All the light that comes off a surface towards v.
float3 Lit(float3 paint, float3 n, float3 v, float3 world, float shade, float rough, float metal)
{
    float3 l = _WorldSpaceLightPos0.xyz, sun = Sun * saturate(dot(n, l)) * shade;
    float3 all = sun + lerp(float3(0.045, 0.031, 0.02), float3(0.912, 0.958, 1.018), n.y * 0.5 + 0.5);
    for (int i = 0; i < 6; i++)
    {
        float3 to = _StandingLamps[i].xyz - world;
        float far = length(to), k = saturate(1.0 - pow(far * _StandingLamps[i].w, 4.0));
        all += _StandingGlows[i].rgb * (saturate(dot(n, to / max(far, 0.01)) * 0.62 + 0.38) * k * k / pow(max(far, 0.35), 1.65));
    }
    float3 c = paint * (1.0 - metal) * all / 3.14159;
    // what shines: the sun, and the sky all around
    float3 f0 = lerp(0.04, paint, metal), h = normalize(l + v);
    float a = rough * rough, d = saturate(dot(n, h)), nv = saturate(dot(n, v)), q = d * d * (a * a - 1.0) + 1.0;
    c += (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(v, h)), 5.0)) * sun * min(a * a / (3.14159 * q * q * max(0.12, 4.0 * lerp(0.5 * a, 1.0, nv))), 12.0);
    float4 k = rough * float4(-1.0, -0.0275, -0.572, 0.022) + float4(1.0, 0.0425, 1.04, -0.04);
    float2 b = float2(-1.04, 1.04) * (min(k.x * k.x, exp2(-9.28 * nv)) * k.x + k.y) + k.zw;
    float3 r = reflect(-v, n);
    c += (f0 * b.x + b.y) * lerp(SkyLight(float3(r.x, abs(r.y), r.z)), Fog, rough) * 0.9;
    return c;
}

#endif
