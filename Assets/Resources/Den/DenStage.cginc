// The light on both players in the face-off before a match (see DenStage.cs), for Den.shader and DenStage.shader.
// The living room's lamps are off then: there's one light in front, one from behind on either side, and sparks where they meet.
#ifndef DEN_STAGE_INCLUDED
#define DEN_STAGE_INCLUDED

half4 _DenStage; // 1 while it's on (instead, 2: in The Floor Is Lava's house, see LavaLight.cginc; 3: in Express Lane's shop, see InShop; 4: in Loose Ends' space station, see InStation; 5: in Sold Separately's yard, see InYard), how bright the sparks are, a white flash, how wide the picture is next to its height
half4 _DenShow;  // its clock, where the blue half begins (-1 to 1, from side to side), how fast it all rushes by, how much bursts out of the middle
half4 _DenKey;   // the light in front
half4 _DenLeft, _DenRight; // the ones behind: red's corner and blue's
float4 _DenFire[2]; // gold that lights them from below: where, and how strongly. Only on the bridge (see BridgeLook.cs)

sampler2D _MartAir; // the shop's own light at chest height: see Mart.cginc. Or the station's: see Ends.cginc
half4 _EndsAlarm;   // the station: how bright its lamps are, and its alarm

#define SPARKS_AT float3(0, 1.0, -0.06)

half3 OnStage(float3 p, half3 n, half3 view, half3 diff, half3 spec, half smooth)
{
    half3 front = normalize(half3(-0.15, 0.62, -0.77)), left = normalize(half3(-0.80, 0.28, 0.42)), right = half3(-left.x, left.yz);
    half facing = saturate(dot(n, view)), rim = pow(1 - facing, 2.2);
    half fromLeft = saturate(dot(n, left) * 0.85 + 0.15), fromRight = saturate(dot(n, right) * 0.85 + 0.15);
    half3 sides = _DenLeft.rgb * fromLeft * fromLeft + _DenRight.rgb * fromRight * fromRight;
    half3 light = _DenKey.rgb * (saturate(dot(n, front) * 0.7 + 0.3) + 0.10) + sides * 0.75 + (_DenLeft.rgb + _DenRight.rgb) * (0.05 + 0.05 * n.y);
    float3 to = SPARKS_AT - p;
    float far = dot(to, to);
    half3 sparks = half3(1, 0.86, 0.62) * _DenStage.y;
    light += sparks * saturate(dot(n, to) * rsqrt(far + 1e-4) * 0.8 + 0.2) * 0.008 / (far + 0.012);
    light += _DenStage.z * 0.8;
    for (int i = 0; i < 2; i++)
    {
        float3 gold = _DenFire[i].xyz - p;
        float apart = dot(gold, gold);
        light += half3(1, 0.56, 0.12) * (_DenFire[i].w * saturate(dot(n, gold) * rsqrt(apart + 1e-4) * 0.75 + 0.25) / (apart + 0.16));
    }
    half3 c = diff * light;
    // An edge of light all along their backs, whatever they wear.
    c += (diff * 1.6 + 0.10) * rim * (_DenLeft.rgb * saturate(dot(n, left) + 0.25) + _DenRight.rgb * saturate(dot(n, right) + 0.25)) * 1.5;
    // The lamps in whatever is smooth, and the two halves of the backdrop.
    half gloss = 8 + 500 * smooth * smooth * smooth, bright = 0.12 + 3 * smooth * smooth;
    half3 r = reflect(-view, n);
    c += spec * bright * (_DenKey.rgb * pow(saturate(dot(r, front)), gloss) * 2 + _DenLeft.rgb * pow(saturate(dot(r, left)), gloss * 0.5) + _DenRight.rgb * pow(saturate(dot(r, right)), gloss * 0.5));
    half3 around = lerp(_DenLeft.rgb, _DenRight.rgb, smoothstep(-0.5, 0.5, r.x)) * (0.10 + 0.25 * saturate(r.z + 0.3)) + _DenKey.rgb * 0.35 * saturate(r.y) * saturate(0.3 - r.z);
    c += lerp(spec, saturate(smooth + spec), pow(1 - facing, 5)) * around * (0.25 + 0.75 * smooth);
    return c;
}

// Out shopping: lamps along the ceiling, and a pale floor. The same sums as Mart.cginc's.
half3 InShop(float3 p, half3 n, half3 view, half3 diff, half3 spec, half smooth)
{
    half3 c = tex2Dlod(_MartAir, float4(p.x / 20.8 + 0.5, p.z / 23.4, 0, 0)).rgb;
    c *= c * 6;
    half facing = saturate(dot(n, view)), s = saturate(dot(n, normalize(half3(view.x, view.y + 1, view.z))));
    half3 light = c * (0.62 + 0.50 * n.y + 0.16 * n.y * n.y) + c * half3(0.20, 0.19, 0.16) * saturate(0.5 - n.y * 0.5);
    half3 o = diff * light * (1.12 + 0.5 * pow(1 - facing, 3));
    o += spec * light * pow(s, 6 + 260 * smooth * smooth * smooth) * (0.15 + 3 * smooth * smooth);
    return o + lerp(spec, saturate(smooth + spec), pow(1 - facing, 5)) * c * (0.12 + 0.5 * smooth) * saturate(0.6 + 0.4 * reflect(-view, n).y);
}

// Out in space: lamps along every wall, and no up or down. The same sums as Ends.cginc's.
half3 InStation(float3 p, half3 n, half3 view, half3 diff, half3 spec, half smooth)
{
    float2 at = float2(clamp((p.x + 3.5) / 12, 0.006, 0.994) * 0.5, (p.z + 8.5) / 17);
    half4 up = tex2Dlod(_MartAir, float4(at, 0, 0)), down = tex2Dlod(_MartAir, float4(at.x + 0.5, at.y, 0, 0)), c = lerp(down * down, up * up, n.y * 0.5 + 0.5) * 6;
    half3 light = (c.rgb * _EndsAlarm.x + half3(1.5, 0.46, 0.10) * ((c.a + c.g * 0.30) * _EndsAlarm.y)) * (1 + 0.12 * n.y);
    half facing = saturate(dot(n, view)), s = saturate(dot(n, normalize(half3(view.x, view.y + 1, view.z))));
    half3 o = diff * light * (1.12 + 0.55 * pow(1 - facing, 3));
    o += spec * light * pow(s, 6 + 260 * smooth * smooth * smooth) * (0.15 + 3 * smooth * smooth);
    return o + lerp(spec, saturate(smooth + spec), pow(1 - facing, 5)) * light * (0.12 + 0.5 * smooth);
}

// Out in the backyard on a summer afternoon. The same sums as FoamSolid.shader's; nobody's shadow falls on them, so they stand out.
half3 InYard(half3 n, half3 view, half3 diff, half3 spec, half smooth)
{
    half3 sun = half3(0.76, 0.60, -0.25), sunny = half3(1.72, 1.50, 1.14), r = reflect(-view, n);
    half facing = saturate(dot(n, view)), lit = saturate(dot(n, sun) * 0.92 + 0.08);
    half3 light = sunny * lit + lerp(half3(0.22, 0.24, 0.12), half3(0.42, 0.54, 0.72), n.y * 0.5 + 0.5) * 0.95;
    half3 c = diff * light * (1 + 0.45 * pow(1 - facing, 3));
    c += spec * sunny * (pow(saturate(dot(r, sun)), 5 + 300 * smooth * smooth * smooth) * smooth * (1 + 9 * smooth * smooth)) * saturate(dot(n, sun) * 6);
    half3 around = lerp(half3(0.09, 0.20, 0.03), half3(0.34, 0.56, 0.90), smoothstep(-0.15, 0.25, r.y));
    return c + lerp(spec, saturate(smooth + spec), pow(1 - facing, 5)) * around * (smooth * (0.25 + 0.75 * smooth));
}
#endif
