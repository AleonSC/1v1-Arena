// The light that the wormhole at the front door throws into the room, for Den.cginc. film.py puts it in there: Flash() returns this as well.
// The mouth is a large lamp: four spots on it, each with its own shadows (looked at from the door, once for what never moves and once for who does), so shadows are sharp at a heel and soft far off.
float4 _WormAt;        // its middle, and how strong it is
half4 _WormIn, _WormOut; // the colours of what swirls: at its edge and in its middle
float4 _WormTurn;      // how far it has turned; how much the swirl shows on the walls
float4 _WormSpots[4];
float4x4 _WormSees[4];
sampler2D _WormStill, _WormMoves; // how far it is to the first thing in the way: four pictures in one

// Where the door isn't there any more. Its edge is torn, and never still. film.py draws what's in there, with the same edge.
float4 _WormHole; // how far it's open, both ways, and what time it is
float WormHash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
float WormNoise(float2 p, float wrap)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    float a = i.x - wrap * floor(i.x / wrap), b = i.x + 1 - wrap * floor((i.x + 1) / wrap);
    return lerp(lerp(WormHash(float2(a, i.y)), WormHash(float2(b, i.y)), f.x), lerp(WormHash(float2(a, i.y + 1)), WormHash(float2(b, i.y + 1)), f.x), f.y);
}
bool Torn(float3 p)
{
    if (_WormHole.x < 0.004 || p.z < _WormAt.z - 0.09) return false;
    float3 eye = _WorldSpaceCameraPos;
    if (p.z > _WormAt.z) p = eye + (p - eye) * ((_WormAt.z - eye.z) / (p.z - eye.z)); // whatever is behind it isn't there either
    float2 q = (p.xy - _WormAt.xy) / _WormHole.yz;
    float r = length(q);
    if (r > _WormHole.x * 1.3) return false;
    float round_ = atan2(q.y, q.x), x = (round_ + _WormTurn.x * 0.7) / 6.2831853, s = 0, w = 0.5, y = _WormHole.w * 1.7, n = 5;
    for (int i = 0; i < 4; i++) { s += w * WormNoise(float2(x * n, y), n); n *= 2; y *= 2.03; w *= 0.5; }
    return r < _WormHole.x * (1 + 0.10 * (s - 0.47) + 0.035 * sin(round_ * 9 - _WormHole.w * 11));
}

// The arms of the swirl travel over the walls, floor and ceiling. 0 to 1.
half Swirl(float3 way)
{
    float out_ = length(way.xy) / max(-way.z, 0.08), round_ = atan2(way.y, way.x);
    float a = sin(3 * round_ + 5.5 * log(out_ + 0.25) + _WormTurn.x * 2.2), b = sin(5 * round_ - 3.0 * log(out_ + 0.4) + _WormTurn.x * 1.3 + 1.7);
    return saturate(0.5 + 0.34 * a + 0.20 * b);
}

half Unhidden(float3 p, int i, float far)
{
    float4 at = mul(_WormSees[i], float4(p, 1));
    if (at.w < 0.02) return 1;
    float2 uv = at.xy / at.w * 0.5 + 0.5;
    if (any(uv < 0.004) || any(uv > 0.996)) return 1;
    float2 cell = float2(i % 2, i / 2);
    half open = 0;
    for (int k = 0; k < 4; k++)
    {
        float2 q = (clamp(uv + float2(k % 2 - 0.5, k / 2 - 0.5) * 0.0032, 0.003, 0.997) + cell) * 0.5;
        float first = min(tex2Dlod(_WormStill, float4(q, 0, 0)).r, tex2Dlod(_WormMoves, float4(q, 0, 0)).r);
        open += smoothstep(-0.075, -0.030, first - far);
    }
    return open * 0.25;
}

half3 Worm(float3 p, half3 n)
{
    if (_WormAt.w <= 0) return 0;
    float3 way = p - _WormAt.xyz;
    half3 colour = lerp(_WormIn.rgb, _WormOut.rgb, Swirl(way));
    half k = lerp(1, 0.35 + 1.3 * Swirl(way), _WormTurn.y), sum = 0;
    for (int i = 0; i < 4; i++)
    {
        float3 to = _WormSpots[i].xyz - p;
        float far = length(to);
        to /= far;
        half face = saturate(dot(n, to) * 0.9 + 0.1) * saturate(to.z * 0.85 + 0.2);
        if (face > 0.002) sum += face * Unhidden(p + n * 0.02, i, length(_WormSpots[i].xyz - p - n * 0.02)) / (far * far + 0.22);
    }
    half3 c = colour * (sum * 0.25 * k);
    // The wall that it's in gets what its edge throws sideways, and everything a little of what comes back from the room.
    float side = length(way.xy);
    c += _WormIn.rgb * (0.26 * smoothstep(-0.45, 0.0, way.z) * saturate(0.35 - n.z) / (side * side * side * 2.2 + 0.16));
    c += (_WormIn.rgb + _WormOut.rgb) * 0.012 / (1 + 0.12 * dot(way, way));
    return c * _WormAt.w;
}

// It mirrors in whatever is smooth.
half3 WormShine(float3 p, half3 plain, half3 n, half3 view, half3 spec, half smooth)
{
    if (_WormAt.w <= 0) return 0;
    float3 to = _WormAt.xyz - p;
    float far = length(to);
    to /= far;
    half s = saturate(dot(n, normalize(to + view)));
    return spec * lerp(_WormIn.rgb, _WormOut.rgb, 0.6) * (_WormAt.w * pow(s, 6 + 160 * smooth * smooth) * (0.4 + 5 * smooth * smooth) * saturate(dot(plain, to) * 4) * saturate(to.z * 2) * Unhidden(p + plain * 0.02, 0, length(_WormSpots[0].xyz - p - plain * 0.02)) / (0.4 + far));
}
