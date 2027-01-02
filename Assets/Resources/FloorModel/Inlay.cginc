// What the shaders of Floor Model share: noise, the guard's flashlight and its shadows, and sheets of wood.
#ifndef INLAY_INCLUDED
#define INLAY_INCLUDED

#include "UnityCG.cginc"

float4 _TorchAt;    // where the flashlight is, 1 if it shines
float4 _TorchWay;   // where it points, the cosine of half its angle
float4 _TorchRight; // its right, 1 / the tangent of half the angle that _TorchMap covers
float4 _TorchUp;    // its up, how far it reaches
float4 _TorchMore;  // a dot of _TorchMap, 1 if its light is seen in the air, 1 through the guard's eyes, seconds
float4 _Room;       // how many of the lights are on (0 to 1)
float4 _See;        // where whoever plays here is, how wide things in front of them are sawn open (0: not)
sampler2D _TorchMap; // how far away the first thing is that it falls on, 1: as far as it reaches
sampler2D _Grain;    // four sheets of wood without colour
sampler2D _Woods;    // across: what it is made of, up: how it is lit (ShowWoods.cs)

float Hash1(float n) { return frac(sin(n) * 43758.5453); }
float Hash2(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }

/// All of it is worked out as it looks on the screen. alpha: which piece of wood it is, for the joints in between (ShowFilm.shader).
float4 InlayOut(float3 c, float alpha)
{
    #ifndef UNITY_COLORSPACE_GAMMA
    c = GammaToLinearSpace(max(c, 0.0));
    #endif
    return float4(c, alpha);
}

/// Does the flashlight's light reach this place, as far as things in between go? The edge is cut, not soft.
float Reached(float3 p)
{
    float3 d = p - _TorchAt.xyz;
    float z = dot(d, _TorchWay.xyz);
    if (z < 0.05) return 0.0;
    float2 u = 0.5 + 0.5 * _TorchRight.w / z * float2(dot(d, _TorchRight.xyz), dot(d, _TorchUp.xyz));
    float far = length(d) / _TorchUp.w;
    if (far > 0.995) return 0.0;
    float2 at = u / _TorchMore.x - 0.5, f = frac(at), o = (floor(at) + 0.5) * _TorchMore.x;
    float bias = 0.0016 + 0.004 * far;
    float a = step(far - bias, tex2Dlod(_TorchMap, float4(o, 0.0, 0.0)).r), b = step(far - bias, tex2Dlod(_TorchMap, float4(o + float2(_TorchMore.x, 0.0), 0.0, 0.0)).r);
    float c = step(far - bias, tex2Dlod(_TorchMap, float4(o + float2(0.0, _TorchMore.x), 0.0, 0.0)).r), e = step(far - bias, tex2Dlod(_TorchMap, float4(o + _TorchMore.x, 0.0, 0.0)).r);
    return step(0.5, lerp(lerp(a, b, f.x), lerp(c, e, f.x), f.y));
}

float Lit(float3 p, float3 n)
{
    if (_TorchAt.w < 0.5) return 0.0;
    float3 d = p - _TorchAt.xyz;
    if (_TorchMore.z > 0.5 && dot(d, d) < 0.36) return 0.0; // their own hand is behind the light
    if (dot(d, _TorchWay.xyz) < length(d) * _TorchWay.w || dot(d, n) > 0.0) return 0.0;
    return Reached(p + n * 0.012);
}

/// Is there light in the air between the eye and this place? Light is seen where the look enters its cone.
float Air(float3 p)
{
    if (_TorchAt.w * _TorchMore.y < 0.5) return 0.0;
    float3 o = _WorldSpaceCameraPos - _TorchAt.xyz, d = p - _WorldSpaceCameraPos;
    float far = length(d);
    d /= far;
    float k = _TorchWay.w * _TorchWay.w, a = dot(d, _TorchWay.xyz), b = dot(o, _TorchWay.xyz);
    float A = a * a - k, B = a * b - k * dot(d, o), C = b * b - k * dot(o, o), D = B * B - A * C;
    if (D < 0.0 || C > 0.0 && b > 0.0) return 0.0;
    D = sqrt(D);
    float t0 = (-B - D) / A, t1 = (-B + D) / A;
    if (A < 0.0) { float s = t0; t0 = t1; t1 = s; }
    if (t0 > t1) { float s = t0; t0 = t1; t1 = s; }
    // The nearer one that is in front of the flashlight and not behind it
    float t = t0 > 0.05 && b + t0 * a > 0.0 ? t0 : t1;
    if (t < 0.05 || t > far || b + t * a < 0.0) return 0.0;
    float3 at = _WorldSpaceCameraPos + d * t;
    return length(at - _TorchAt.xyz) < _TorchUp.w * 0.8 ? Reached(at) : 0.0;
}

float Sheet(float2 at, float which, float lod)
{
    float4 s = tex2Dlod(_Grain, float4(at, 0.0, max(lod, 0.0)));
    return which < 1.0 ? s.r : which < 2.0 ? s.g : which < 3.0 ? s.b : s.a;
}

/// A piece of wood. role and row: which one (ShowWoods.cs), at: metres on it, turn: which way the grain runs, id: from 0 to 1.
/// The grain is as bold far away as it is near: whoever makes a picture out of wood takes the same wood for all of it.
float3 Veneer(float role, float row, float2 at, float turn, float id, float dist, float foot)
{
    float4 wood = tex2Dlod(_Woods, float4((role + 0.5) / 128.0, (row + 0.5) / 16.0, 0.0, 0.0));
    float s = sin(turn), c = cos(turn), size = log2(max(dist, 0.7) * 0.9), low = floor(size), part = smoothstep(0.3, 0.7, size - low);
    float2 q = float2(c * at.x + s * at.y, c * at.y - s * at.x), off = float2(Hash1(id * 91.7), Hash1(id * 57.3));
    float which = floor(Hash1(id * 33.1) * 3.999), a = exp2(-low), lod = log2(foot * 1024.0 * a);
    float g = lerp(Sheet(q * a + off, which, lod), Sheet(q * a * 0.5 + off.yx, which, lod - 1.0), part) * 2.0;
    return wood.rgb * pow(max(g, 0.02), wood.a * 1.6) * (0.90 + 0.20 * Hash1(id * 17.9));
}

#endif
