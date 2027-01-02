// What the shaders of Zombie Survival's intro have in common. FilmPainter.cs fills all of this in.
#ifndef ZOMBIE_FILM
#define ZOMBIE_FILM
#include "UnityCG.cginc"
#define LAMPS 14
#define SHADES 4

float4x4 _ZFilmSee, _ZFilmWas, _ZFilmLampSee[SHADES];
float4 _ZFilmLampAt[LAMPS], _ZFilmLampWay[LAMPS], _ZFilmLampColour[LAMPS], _ZFilmLampMore[LAMPS];
float4 _ZFilmLamps; // how many, which way is towards a lamp in its shadows, one of their dots
float4 _ZFilmEye, _ZFilmRight, _ZFilmUp, _ZFilmAhead, _ZFilmRight0, _ZFilmUp0, _ZFilmAhead0, _ZFilmLens; // the camera, and where it was a moment ago
float4 _ZFilmFog, _ZFilmSky, _ZFilmBelow, _ZFilmMoon; // fog.a: how thick. sky.a: how much of it there is to see
float4 _ZFilmAir, _ZFilmSize, _ZFilmStep; // air: dust, how wet the road is, what is in focus, how soft the rest is. size: the picture, seconds, which noise
float _ZFilmFlip;
float4 _ZFilmFrom, _ZFilmRows; // where a list starts for what's being drawn, and how many rows each has
sampler2D_float _ZFilmThings, _ZFilmOrder;
sampler2D_float _ZFilmShape; // how each dot moves, and 1 / how far away it is (0: the sky)
sampler2D _GritTex, _ZFilmA, _ZFilmB, _ZFilmC;
UNITY_DECLARE_SHADOWMAP(_ZFilmShade);

// ---------------------------------------------------------------- lists: 1024 numbers to a row, see FilmPainter.Tell

#define LISTED(list, i, rows) tex2Dlod(list, float4((fmod(i, 1024.0) + 0.5) / 1024.0, (floor((i) / 1024.0) + 0.5) / (rows), 0, 0))
float4 Dot(float i) { return LISTED(_ZFilmThings, i, _ZFilmRows.x); }
float Which(uint id) { float i = _ZFilmFrom.x + id; return LISTED(_ZFilmOrder, i, _ZFilmRows.y).r * 8.0; }

// ---------------------------------------------------------------- passes that fill the picture

struct Full { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
Full Filled(float3 v) { Full o; o.uv = v.xy; o.pos = float4(v.x * 2.0 - 1.0, (v.y * 2.0 - 1.0) * _ZFilmFlip, 0.5, 1.0); return o; }

/// Uneven, but not so that it's seen: the same for each dot of the screen.
float Speckle(float2 p) { return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }
float Far(float2 uv) { return 1.0 / max(tex2Dlod(_ZFilmShape, float4(uv, 0, 0)).z, 0.0025); }

// ---------------------------------------------------------------- lamps

float Cone(int i, float3 way) { return _ZFilmLampMore[i].z < 0.5 ? 1.0 : pow(smoothstep(_ZFilmLampWay[i].w, _ZFilmLampColour[i].w, dot(-way, _ZFilmLampWay[i].xyz)), 1.4); }
/// Where something is on the sheet of shadows: four squares, one for each lamp that has any.
float3 OnSheet(int i, float3 at, float nearer)
{
    float which = _ZFilmLampMore[i].y;
    float4 q = mul(_ZFilmLampSee[(int)which], float4(at, 1.0));
    return float3(q.xy / q.w, q.z / q.w + _ZFilmLamps.y * nearer);
}
float Reached(int i, float3 q)
{
    float which = _ZFilmLampMore[i].y;
    float2 uv = (clamp(q.xy, _ZFilmLamps.z, 1.0 - _ZFilmLamps.z) + float2(fmod(which, 2.0), floor(which * 0.5))) * 0.5;
    return UNITY_SAMPLE_SHADOW(_ZFilmShade, float3(uv, q.z));
}
#endif
