// Paint and glass: the planes, the airship and the balloons.
#include "Ace.cginc"

half4 _Tint;        // for cloth that takes a colour of its own (alpha under a tenth)
half4 _Flash;       // light laid over all of it, w says how much
half4 _Wear;        // x: soot, 0 to 1. y: how much sun gets there. z: how far the glow of its own fire goes
half4 _Fire;

struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
struct v2f { float4 pos : SV_POSITION; half4 color : COLOR; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 own : TEXCOORD2; };

v2f vert(appdata v)
{
    v2f o;
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.own = v.vertex.xyz;
    o.color = v.color;
    return o;
}

// The world as a polished side shows it: sky above, water below.
half3 Shown(float3 way)
{
    half3 sea = lerp(half3(0.03, 0.22, 0.27), half3(0.30, 0.52, 0.62), exp(-saturate(-way.y) * 6));
    return lerp(sea, Day(way), smoothstep(-0.03, 0.05, way.y));
}
