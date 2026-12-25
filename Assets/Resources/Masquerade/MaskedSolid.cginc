// Everything solid: used as it is by Masked.shader, and upside down by MaskedMirror.shader.
#ifndef MASKED_SOLID_INCLUDED
#define MASKED_SOLID_INCLUDED
#include "Masked.cginc"

sampler2D _Main, _Bumps;
half4 _Look; // smoothness, metal, kind (0 paint on a grey texture, 1 a picture, 2 costume), shines (1 flame, 2 night sky)
float _Still;

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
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
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
    #ifdef MASKED_MIRROR
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world.x, -o.world.y, o.world.z, 1));
    #else
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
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

half4 frag (v2f i) : SV_Target
{
    #ifdef MASKED_MIRROR
    clip(i.world.y - 0.001);
    #endif
    // The polish is worn: what's further from the floor is mirrored less clearly, until only the light is left.
    float far = 0;
    #ifdef MASKED_MIRROR
    far = smoothstep(0.1, 2.1, i.world.y);
    #endif
    if (_Look.w > 0.5) return Out(i.color.rgb * (_Look.w > 1.5 ? 0.55 : 5 * _MaskedMood.x) * (1 - far), 1); // it shines by itself

    float3 eye = _WorldSpaceCameraPos;
    #ifdef MASKED_MIRROR
    eye.y = -eye.y; // in the floor it is seen from as far below
    #endif
    half3 plain = normalize(i.normal), n = plain, view = normalize(eye - i.world), paint;
    half metal, smooth;
    if (_Look.z > 1.5) // costumes and flowers: every vertex says how shiny it is (finish() in Art/Masquerade/base.py)
    {
        metal = step(0.5, i.color.a);
        smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
        paint = i.color.rgb;
        if (dot(plain, view) < -0.12) plain = -plain; // the inside of a sleeve, the back of a leaf
        n = plain;
    }
    else
    {
        half4 tex = tex2D(_Main, i.uv.xy);
        // The textures are painted round mid grey, so that vertex colours come out as they were picked.
        paint = _Look.z > 0.5 ? Lin(tex.rgb) : Lin(tex.rgb) * 4.6 * i.color.rgb;
        metal = _Look.y;
        smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
        n = Bumped(i.world, plain, i.uv.xy);
    }
    paint = min(paint, 0.95);
    half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
    float3 from = LightFrom(i.world);
    half3 light = _Still > 0.5 ? Baked(i.uv.zw, i.world, n) : AirLight(i.world, n);
    // The baked light has no direction: pretend it comes from the chandeliers, just for the bumps.
    light *= clamp(1 + dot(n - plain, from) * 1.3, 0.2, 2);
    // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
    half3 bend = fwidth(plain);
    smooth *= saturate(1.1 - dot(bend, bend) * 1.6);
    half rough = 1 - smooth, facing = saturate(dot(n, view));
    half3 way = reflect(-view, n), mirror = Around(i.world, way, 1 + rough * 5.5);
    if (_Still < 0.5) mirror = lerp(mirror, light * half3(0.22, 0.13, 0.08), saturate(-way.y * 3)); // the floor below
    // Nothing mirrors light where none gets to: in folds, under tables.
    half bright = max(light.r, max(light.g, light.b));
    mirror += light * 0.3 * metal * (0.6 + 0.4 * n.y); // the room is dark from its middle, but metal always finds a candle
    mirror *= saturate(bright * 1.6 + 0.12) * (_Still > 0.5 ? lerp(1, 0.2, smoothstep(3.6, 7.2, i.world.y)) : 1);
    half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
    half3 c = diff * light + mirror * shine;
    // The chandeliers themselves, small and bright in whatever is smooth.
    half s = saturate(dot(n, normalize(from + view)));
    c += spec * light * pow(s, 6 + 500 * smooth * smooth * smooth) * (0.15 + 5 * smooth * smooth) * saturate(dot(n, from) * 4);
    if (_Look.z > 1.5)
    {
        // Velvet and wool catch the light along their edges; that also sets everybody off from the floor.
        c += (paint * 0.75 + 0.05) * light * pow(1 - facing, 3) * (1 - metal) * (0.75 - 0.4 * smooth);
    }
    c = Calm(c);
    #ifdef MASKED_MIRROR
    c = lerp(c, Around(i.world, -view, 3.5), far * 0.85);
    #endif
    return Out(c, 1);
}
#endif
