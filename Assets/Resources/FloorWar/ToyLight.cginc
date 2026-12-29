// The lights that only this game has, over the living room's own (../Den/Den.cginc): Mom's flashlight, the desk lamp, and whatever goes off.
// And the light of its two other places, the bedroom and the sandbox, which Art/FloorWar/places.py works out.
#ifndef TOY_LIGHT_INCLUDED
#define TOY_LIGHT_INCLUDED
#include "../Den/Den.cginc"

// 0: her flashlight, 1: the desk lamp. A cone of light, given by where it comes from (w: how strong), and the circle that it makes on the floor (x, z, how far it reaches).
float4 _ToyFrom[2], _ToyPool[2];
half4 _ToyColor[2];
// Explosions: where, and how far they reach; and their colour.
float4 _ToyFlash[4];
half4 _ToyFlashColor[4];

// ---- The other places. ToyPlace.cs sets all of this.
half _ToyPlace;       // 0 in the living room, 1 in one of the others
sampler2D _ToyLit;    // the light on everything that never moves, by its second texture coordinates: sqrt(light / 4)
sampler2D _ToyAir;    // the same just over the floor, seen from above: for whatever does move
float4 _ToyArea;      // what that covers: its x and z, and one over how wide and how deep it is
float4 _ToyWay;       // the way to the light that counts most there, and how much of the rest comes from all round
half4 _ToyLow, _ToyHigh; // what smooth things show of the place, below and above
float4 _ToyBulbs[2];  // two lights that show up in them as well: where, and how big
half4 _ToyBulbColors[2];
float4 _ToyDoor;      // the lamp in the hall behind the bedroom's door, and how far that is open
static const float3 TOY_DOORWAY = float3(-2.3, 2.45, 2.02); // the middle of the doorway, the wall it's in, and how high it is
static const half3 TOY_HALL = half3(1.9, 1.35, 0.8);

// What falls in when she opens the door.
half3 DoorLight(float3 p, half3 n)
{
    float3 way = _ToyDoor.xyz - p;
    float2 gap = (p + way * ((TOY_DOORWAY.y - p.z) / max(way.z, 0.05))).xy;
    half through = smoothstep(0.50, 0.34, abs(gap.x - TOY_DOORWAY.x)) * smoothstep(TOY_DOORWAY.z + 0.08, TOY_DOORWAY.z - 0.10, gap.y);
    float far = dot(way, way);
    return TOY_HALL * (_ToyDoor.w * through * saturate(dot(n, way) * rsqrt(far) * 0.8 + 0.2) * 4 / (far + 1));
}

// The light on something that moves.
half3 PlaceAir(float3 p, half3 n)
{
    half3 c = tex2Dlod(_ToyAir, float4((p.xz - _ToyArea.xy) * _ToyArea.zw, 0, 0)).rgb;
    half round_ = _ToyWay.w * (0.72 + 0.28 * n.y), straight = (1 - _ToyWay.w) * min(saturate(dot(n, _ToyWay.xyz)) / max(_ToyWay.y, 0.35), 1.5);
    return c * c * 4 * (round_ + straight) + DoorLight(p, n);
}

// And on what never does.
half3 PlaceLit(float2 uv, float3 p, half3 n)
{
    half3 c = tex2Dlod(_ToyLit, float4(uv, 0, 0)).rgb;
    return c * c * 4 + DoorLight(p, n);
}

half3 PlaceMirror(float3 r) { return lerp(_ToyLow.rgb, _ToyHigh.rgb, smoothstep(-0.35, 0.75, r.y)); }

half3 ToyLight(float3 p, half3 n)
{
    half3 c = 0;
    for (int i = 0; i < 2; i++)
    {
        float3 from = _ToyFrom[i].xyz, way = p - from;
        // Where on the floor this ray would end up.
        float2 at = from.xz + way.xz * (from.y / max(from.y - p.y, 0.05));
        half edge = smoothstep(1.02, 0.80, length(at - _ToyPool[i].xy) / max(_ToyPool[i].z, 0.01));
        half facing = saturate(dot(n, -normalize(way)) * 0.85 + 0.15);
        c += _ToyColor[i].rgb * (_ToyFrom[i].w * edge * facing);
    }
    for (int k = 0; k < 4; k++)
    {
        float3 to = _ToyFlash[k].xyz - p;
        float far = length(to);
        half near = saturate(1 - far / max(_ToyFlash[k].w, 0.01));
        c += _ToyFlashColor[k].rgb * (near * near * saturate(dot(n, to) / max(far, 0.001) * 0.7 + 0.3));
    }
    return c;
}
#endif
