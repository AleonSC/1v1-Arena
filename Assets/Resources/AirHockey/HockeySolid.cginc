// Everything solid: used as it is by Hockey.shader and upside down by HockeyMirror.shader.
#ifndef HOCKEY_SOLID_INCLUDED
#define HOCKEY_SOLID_INCLUDED
#include "Hockey.cginc"

sampler2D _Main, _Bumps, _HockeyBoard;
half4 _Look, _Tint, _Glow;
float _Still;

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
};

struct v2f
{
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 world : TEXCOORD1;
    half3 normal : TEXCOORD2;
    half4 color : COLOR;
};

v2f vert (appdata v)
{
    v2f o;
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    #ifdef HOCKEY_MIRROR
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world.x, -o.world.y, o.world.z, 1));
    #else
    o.pos = UnityObjectToClipPos(v.vertex);
    #endif
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.uv = float4(v.uv, v.uv1);
    o.color = half4(Pick(v.color.rgb), v.color.a);
    return o;
}

// The bumps' own axes, worked out from how the texture runs across the screen.
half3 Bumped(float3 p, half3 n, float2 uv)
{
    half3 b = UnpackNormal(tex2D(_Bumps, uv));
    float3 dx = ddx(p), dy = ddy(p);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(dy, n), c = cross(n, dx);
    float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
    float k = max(dot(t, t), dot(s, s));
    if (k < 1e-12) return n;
    k = rsqrt(k) * (dot(dx, a) < 0 ? -1 : 1); // some machines count the screen's rows from the bottom
    return normalize(t * k * b.x + s * k * b.y + n * b.z);
}

// The scoreboard: 96 x 32 round lamps.
half3 Lamps(float2 uv)
{
    float2 cell = uv * float2(96, 32), at = frac(cell) - 0.5;
    half3 c = Lin(tex2D(_HockeyBoard, (floor(cell) + 0.5) / float2(96, 32)).rgb);
    float wide = max(fwidth(cell.x), fwidth(cell.y));
    float dot_ = smoothstep(0.44 + wide * 0.7, 0.36 - wide * 0.7, length(at));
    dot_ = lerp(dot_, 0.45, saturate(wide * 1.6 - 0.5)); // too far off to tell one from the next
    return (c * 3.2 + 0.012) * dot_ + 0.004;
}

half4 frag (v2f i) : SV_Target
{
    #ifdef HOCKEY_MIRROR
    clip(i.world.y - 0.001);
    #endif
    if (_Look.w > 0.5) // it shines by itself
    {
        if (_Look.w > 2.5) return Out(Lamps(i.uv.xy), 1);
        if (_Look.w > 1.5) // a screen: white is dimmed most, or it would drown what's next to it
        {
            half3 see = Lin(tex2D(_Main, i.uv.xy).rgb);
            return Out(see * (0.62 - 0.4 * min(see.r, min(see.g, see.b))) * _HockeyPower.x, 1);
        }
        half a = i.color.a;
        half3 lit = i.color.rgb;
        if (_Still > 0.5) lit = a > 0.4 ? Ends(0, 2.2) + _HockeyPower.z * 0.12 : a > 0.15 ? Ends(2.2, 0) + _HockeyPower.y * 0.12 : lit * 0.8 * _HockeyPower.x;
        else lit *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), a);
        return Out(lit * _Glow.a + Lin(_Glow.rgb), 1);
    }
    half4 tex = tex2D(_Main, i.uv.xy);
    // The textures are painted round mid grey, so that vertex colours come out as they were picked.
    half3 paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
    if (_Still < 0.5) paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
    paint = min(paint, 0.95);
    half metal = _Look.y, smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
    half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
    half3 plain = normalize(i.normal), n = Bumped(i.world, plain, i.uv.xy), view = normalize(_WorldSpaceCameraPos - i.world);
    half3 light = _Still > 0.5 ? Baked(i.uv.zw) : AirLight(i.world, n);
    // The baked light has no direction: pretend it comes from over the table, just for the bumps.
    light *= clamp(1 + dot(n - plain, normalize(float3(0, 2.2, 0) - i.world)) * 1.4, 0.2, 2);
    // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
    half3 bend = fwidth(plain);
    smooth *= saturate(1.1 - dot(bend, bend) * 2);
    half rough = 1 - smooth, facing = saturate(dot(n, view));
    half3 way = reflect(-view, n), mirror = Around(i.world, way, 1 + rough * 6.5);
    // The ice is under everything on the table, and its ends glow.
    if (_Still < 0.5) mirror = lerp(mirror, Ends(saturate(0.5 - i.world.z), saturate(0.5 + i.world.z)) * 0.22, saturate(-way.y * 3));
    half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
    half3 c = diff * light + mirror * shine;
    // The two lamps over the table, small and bright in whatever is smooth.
    for (int k = -1; k <= 1; k += 2)
    {
        float3 to = normalize(float3(0, 2.2, HALF.y * 0.56 * k) - i.world);
        half s = saturate(dot(n, normalize(to + view)));
        c += spec * pow(s, 8 + 900 * smooth * smooth * smooth) * (0.2 + 5 * smooth * smooth) * _HockeyPower.w * saturate(dot(n, to) * 4) * smoothstep(2.6, 1.4, length(i.world.xz));
    }
    return Out(Calm(c) + Lin(_Glow.rgb), 1);
}
#endif
