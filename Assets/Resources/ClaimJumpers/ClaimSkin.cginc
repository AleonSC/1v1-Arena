// Whatever was built by hand: ships, suits, tools, ore. What a face is made of is in its texture coordinate: see SLOTS in
// Art/ClaimJumpers/base.py. HULL adds plates, BENT bones.
#ifndef CLAIM_SKIN_INCLUDED
#define CLAIM_SKIN_INCLUDED
#include "Claim.cginc"

sampler2D _MainTex;
float4 _Team;   // whose it is
float4 _State;  // a flash; how hot (the suit, the hatch, or ore that is coming loose); how bright its lamps are; jammed
float4 _More;   // how full the silo is; whether it thins out close to the camera

#ifdef BENT
float4x4 _Bones[17];
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 bones : TEXCOORD1; float2 weight : TEXCOORD2; };
#else
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
#endif
struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float3 own : TEXCOORD3; float3 plain : TEXCOORD4; };

v2f vert(appdata v)
{
    v2f o;
    #ifdef BENT
    int2 which = (int2)floor(v.bones * 32);
    float w = saturate(v.weight.x);
    float4 one = mul(_Bones[which.x], v.vertex), two = mul(_Bones[which.y], v.vertex);
    o.world = lerp(one.xyz, two.xyz, w);
    o.normal = lerp(mul((float3x3)_Bones[which.x], v.normal), mul((float3x3)_Bones[which.y], v.normal), w);
    #else
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
    #endif
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
    o.color = v.color; o.uv = v.uv; o.own = v.vertex.xyz; o.plain = v.normal;
    return o;
}

half4 frag(v2f i) : SV_Target
{
    #if !defined(HULL) && !defined(BENT)
    if (_More.y > 0) // in a fine grain of holes, so that nothing has to be drawn in order
        clip(lerp(0.14, 1.01, smoothstep(2.6, 5.4, distance(_WorldSpaceCameraPos, i.world))) - 0.004 - 0.99 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))));
    #endif
    float slot = floor(i.uv.x * 16), t = _ClaimSun.w;
    float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world);
    half3 paint = Pick(i.color.rgb), team = Pick(_Team.rgb), glow = 0;
    half metal = step(0.505, i.color.a), smooth = saturate((i.color.a - metal * 0.51) / 0.48), open = i.uv.y;
    #define IS(k) (abs(slot - k) < 0.5)

    #ifdef HULL
    // Plates and scratches, as they lie on the thing itself
    if (slot < 1.5)
    {
        float4 plate = Sides(_MainTex, i.own * 0.17, normalize(i.plain));
        n = normalize(n - mul((float3x3)unity_ObjectToWorld, plate.xyz) * 0.45);
        paint *= lerp(0.72, 1.12, plate.w);
        smooth *= lerp(0.7, 1.1, plate.w);
    }
    #endif

    if (IS(1)) paint = team * lerp(0.55, 1.15, dot(paint, half3(0.3, 0.6, 0.1)));
    else if (IS(2)) { glow = paint * 1.7 * _State.z; paint *= 0.35; }
    else if (IS(3)) { glow = (team + 0.06) * 1.9 * _State.z; paint = team * 0.35; }
    else if (IS(4)) { paint = half3(0.30, 0.165, 0.045); metal = 1; smooth = 0.96; glow = team * pow(1 - saturate(dot(n, eye)), 3) * 0.35 * _State.z; }
    else if (IS(5))
    {
        half on = step(i.color.a - 0.02, _More.x), next = step(i.color.a - 0.12, _More.x) * (1 - on);
        glow = (team + 0.10) * (on * 1.8 + next * (0.25 + 0.25 * sin(t * 5))) * _State.z;
        paint = 0.035; metal = 0; smooth = 0.6;
    }
    else if (IS(6))
    {
        half face = saturate(dot(n, eye));
        glow = lerp(half3(0.10, 0.62, 0.95), half3(0.75, 0.97, 1), pow(1 - face, 2)) * (0.24 + 0.10 * sin(t * 2.1 + i.own.y * 3)) + half3(1, 1, 1) * pow(saturate(sin(dot(n, float3(19, 31, 23)) + t * 0.9)), 24) * 0.7;
        glow += half3(1.6, 1.5, 1.3) * _State.y;
        paint = half3(0.16, 0.52, 0.66); smooth = 0.92; metal = 0;
    }
    else if (IS(7))
    {
        half swirl = 0.72 + 0.28 * sin(t * 6 - length(i.own.xy) * 3.2);
        half3 calm = team * 0.85 * swirl, stuck = half3(1.5, 0.22, 0.04) * (0.35 + 0.65 * step(0.4, frac(t * 2.3)));
        glow = lerp(calm, stuck, _State.w) * lerp(0.35, 1.1, open);
        paint *= 0.3;
    }
    else if (IS(8)) glow = lerp(half3(1.1, 0.09, 0.01), half3(2.6, 1.5, 0.55), _State.y) * smoothstep(0.02, 0.6, _State.y) * 1.3;
    else if (IS(9))
    {
        float3 grain = floor(i.own * 9 + n * 2);
        half star = pow(saturate(sin(Hash(grain.xy + grain.z * 7.3) * 40 + dot(eye, float3(9, 13, 11)))), 18);
        glow = paint * (0.13 + star * 1.6);
        glow += half3(1.9, 0.62, 0.12) * _State.y * _State.y;
        metal = 1; smooth = max(smooth, 0.55);
    }

    half sunny = Sunny(i.world, -1) * saturate(dot(n, _ClaimSun.xyz));
    half3 lamps = Lamps(i.world, n), light = SUNLIGHT * sunny * lerp(0.75, 1, open) + (Around(n) * 1.2 + lamps) * open;
    half3 c = paint * light * (1 - metal * 0.72) + (Shine(n, eye, paint, smooth, metal, sunny) + lamps * paint * metal * 0.5) * open;
    c = Tame(c) + glow;
    #ifdef BENT
    half rim = pow(1 - saturate(dot(n, eye)), 3);
    c += team * rim * 0.30 * _State.z + half3(1.9, 0.34, 0.03) * _State.y * _State.y * (0.25 + 1.2 * rim); // stands out from the dark; and glows as it heats up
    #endif
    c = lerp(c, half3(2.2, 2.0, 1.8), saturate(_State.x) * 0.75);
    return Out(Dust(c, i.world, 0.55), 1);
}
#endif
