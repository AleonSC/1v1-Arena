// Skaters, onlookers, lanterns and floes. How shiny a vertex is stands in its alpha, see finish() in Art/Masquerade/base.py.
#ifndef SKATE_SUIT_INCLUDED
#define SKATE_SUIT_INCLUDED
#include "Skate.cginc"

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Team)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Spot)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Origin)
UNITY_INSTANCING_BUFFER_END(Props)

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f
{
    float4 pos : SV_POSITION;
    float3 world : TEXCOORD0;
    half3 normal : TEXCOORD1;
    half4 color : TEXCOORD2;
    float2 along : TEXCOORD3;
    half whole : TEXCOORD4;
};

v2f vert (appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    float4 spot = UNITY_ACCESS_INSTANCED_PROP(Props, _Spot), origin = UNITY_ACCESS_INSTANCED_PROP(Props, _Origin), team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
    o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
    half mark = v.uv.x;
    if (origin.w > 0)
    {
        // Somebody on the bank: stamping their feet, and waving if they have an arm to spare (u). w is how excited they are.
        mark = v.uv.y;
        float each = Hash(origin.xz) * 6.283, t = _Time.y * (2.2 + 1.6 * frac(each * 7.1)) + each, h = o.world.y - origin.y;
        o.world.y += h * 0.5 * origin.w * abs(sin(t * 1.35)) * 0.16;
        o.world.xz += float2(sin(t), cos(t * 0.8)) * h * h * 0.022 * origin.w;
        o.world.xz += float2(spot.w, -spot.z) * (sin(t * 2.6) * 0.17 * v.uv.x * saturate(h - 1)) * origin.w;
    }
    // A racer close behind the one this camera follows would hide them.
    o.whole = origin.w < 0 ? lerp(0.2, 1, smoothstep(2.3, 3.3, distance(origin.xz, _WorldSpaceCameraPos.xz))) : 1;
    float3 off = o.world - origin.xyz;
    o.along = spot.xy + float2(dot(off.xz, float2(spot.z, spot.w)), dot(off.xz, float2(spot.w, -spot.z)));
    float3 at = o.world;
    #ifdef SKATE_MIRROR
    at.y = -at.y;
    #endif
    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.color = half4(Pick(v.color.rgb) * lerp(half3(1, 1, 1), Pick(team.rgb), mark), v.color.a);
    return o;
}

half4 frag (v2f i) : SV_Target
{
    #ifdef SKATE_MIRROR
    clip(i.world.y - 0.002);
    #endif
    if (i.whole < 0.999) clip(i.whole - frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(0.06711056, 0.00583715)))) - 0.001);
    float3 eye = _WorldSpaceCameraPos;
    #ifdef SKATE_MIRROR
    eye.y = -eye.y; // in the ice they are seen from as far below
    #endif
    half3 n = normalize(i.normal), view = normalize(eye - i.world);
    if (dot(n, view) < -0.15) n = -n;
    half metal = step(0.5, i.color.a), smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
    half3 air = AirAt(i.along);
    // Light comes from the lamps and the sky above, off the snow below, and from the glow where the sun went.
    air = air / (1 + max(air.r, max(air.g, air.b)) * 0.55); // right under a lamp nobody glows
    half3 light = air * (0.62 + 0.46 * n.y) + air * half3(0.9, 0.95, 1.05) * 0.24 * saturate(0.5 - n.y * 0.5);
    light += Haze(SUN) * 0.30 * saturate(dot(n, SUN) * 0.75 + 0.25);
    light += half3(0.05, 0.07, 0.13);
    half facing = saturate(dot(n, view)), rough = 1 - smooth;
    half3 spec = lerp(half3(0.04, 0.04, 0.04), i.color.rgb, metal), way = reflect(-view, n);
    half3 c = i.color.rgb * (1 - metal) * light;
    half3 mirror = lerp(air * 0.5, Sky(way, 3 + rough * 4), saturate(way.y * 2 + 0.6));
    c += mirror * lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
    // The glow behind somebody runs round their edges, wool most of all.
    half rim = pow(1 - facing, 3);
    c += (i.color.rgb * 0.7 + 0.12) * rim * (Haze(SUN) * 0.75 * saturate(dot(n, SUN) + 0.55) + air * 0.35) * (1 - metal) * (1 - 0.35 * smooth);
    #ifdef SKATE_MIRROR
    float3 p = float3(i.world.x, -i.world.y, i.world.z);
    #else
    float3 p = i.world;
    #endif
    return Out(Calm(Air(c, p)), 1);
}
#endif
