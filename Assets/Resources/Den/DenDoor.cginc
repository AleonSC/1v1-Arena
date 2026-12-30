// The walls between the house and what was built on to it: the yard, the garage, the basement under that, and the floor between it and the attic over it. All of it is always there, but from one of them you only see as much of the others as there is behind
// a door: the camera looks into the living room from where walls are missing, and over them.
#ifndef DEN_DOOR_INCLUDED
#define DEN_DOOR_INCLUDED
#include "DenYard.cginc"
#include "DenGarage.cginc"
#include "DenBasement.cginc"
#include "DenAttic.cginc"

float _DenGarage; // 1 for a camera that looks at the garage, from in there or through its near wall, which is missing then (DenGarage.cs)
float _DenAttic;  // 1 for one that looks at the attic, from in there or through its near gable (DenAttic.cs). Then the other one is 1 too

// In the basement, which is under it, or on the stairs down there.
bool Cellared(float3 p)
{
    return p.z < CELLAR_STAIRS.w ? p.z > CELLAR_STAIRS.z - 0.06 && p.x > CELLAR_STAIRS.x - 0.1 && p.x < CELLAR_STAIRS.y + 0.05 : p.y < CELLAR_ROOF + 0.02 && p.x < CELLAR.y + 0.1;
}

bool Garaged(float3 p) { return p.x < GARAGE_DOOR.x && p.z > GARAGE_NEAR && p.z < GARAGE_STREET.z + 0.06 && p.y > CELLAR_ROOF + 0.02; }

#define LOFT (ATTIC_CEILING + 0.06) // between the garage's ceiling and the attic's floor
bool Lofted(float3 p) { return p.y > LOFT && Garaged(p); }
bool InHole(float2 p) { return p.x > ATTIC_HOLE.x - 0.03 && p.x < ATTIC_HOLE.y + 0.03 && p.y > ATTIC_HOLE.z - 0.03 && p.y < ATTIC_HOLE.w + 0.03; }

// Whether the way from the camera to p misses the hole in the wall at door.x, with p on the other side of it than the camera.
bool Missed(float3 p, float4 door)
{
    float3 eye = _WorldSpaceCameraPos;
    p.x = eye.x > door.x ? min(p.x, door.x - 0.001) : max(p.x, door.x + 0.001); // a door frame reaches into the wall
    float2 at = (eye + (p - eye) * ((door.x - eye.x) / (p.x - eye.x))).zy;
    return at.x < door.y - 0.03 || at.x > door.z + 0.03 || at.y > door.w + 0.02;
}

// Whether one of those walls is between the camera and p. still: which model p is part of (_Still in Den.shader).
bool Walled(float3 p, float still)
{
    float3 eye = _WorldSpaceCameraPos;
    bool buried = still > 4.5, parked = still > 2.5 && !buried || Garaged(p), from = _DenGarage > 0.5, up = still > 3.5 && !buried || Lofted(p), aloft = _DenAttic > 0.5;
    if (up != aloft)
    {
        if (!parked) return true; // from up there you don't see the house. Up into it you do, but only through the hatch, and from the kitchen through the door as well: see below
        if (!InHole((eye + (p - eye) * saturate((LOFT - eye.y) / (p.y - eye.y))).xz)) return true;
    }
    // The garage's ceiling has no hole in it. This is where that is.
    if (still > 2.5 && still < 3.5 && p.y > ATTIC_CEILING - 0.005 && p.x > ATTIC_HOLE.x && p.x < ATTIC_HOLE.y && p.z > ATTIC_HOLE.z && p.z < ATTIC_HOLE.w) return true;
    if (parked != from && ((eye.x < GARAGE_DOOR.x) != from || Missed(p, GARAGE_DOOR))) return true;
    bool yard = still > 1.5 && still < 2.5 || p.x > YARD_DOOR.x;
    return yard != (eye.x > YARD_DOOR.x) && Missed(p, YARD_DOOR);
}
#endif
