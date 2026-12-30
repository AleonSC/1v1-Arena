// Written by Art/Den/attic.py: the attic over the garage, the hole in between, and the light up there for whatever moves about in it.
#define ATTIC_CEILING 2.600 // the garage's
#define ATTIC_HOLE float4(-9.300, -7.840, -1.930, -1.170) // from where to where in that, along x and along z
#define ATTIC_FLOOR 2.820
#define ATTIC_WINDOW float3(-7.850, 4.540, 2.700) // what you look out through
#define ATTIC_MIDDLE float3(-7.850, 3.970, 0.600) // where AtticAround.png was taken from
#define ATTIC_LO float3(-10.400, 2.820, -2.500) // and how large the room is, for that
#define ATTIC_HI float3(-5.300, 5.020, 2.700)
#define ATTIC_LOW half3(0.032, 0.009, 0.000)
#define ATTIC_HIGH half3(0.198, 0.113, 0.060)
#define ATTIC_SPOT half3(1.366, 1.110, 0.665) // each of the lamps over the boxes
#define ATTIC_BIG half3(3.224, 2.795, 1.139) // and the one over the middle
#define ATTIC_LINE half3(1.204, 0.673, 0.419) // the bulbs on either side, all in one
#define ATTIC_SIGN half3(0.086, 0.031, 0.000)
#define ATTIC_SIGN_AT float3(-7.850, 5.220, 2.540)
#define ATTIC_MOON half3(2.545, 1.557, 1.840)
#define ATTIC_MOON_AT float3(-7.850, 4.540, 2.680)
#define ATTIC_BIG_AT float3(-7.850, 5.101, 0.774)
#define ATTIC_BIG_TO float3(0.000, -0.737, 0.676)
static const float3 ATTIC_LINE_AT[2] = { float3(-9.660, 3.984, 1.049), float3(-6.040, 3.984, 0.100) };
static const float3 ATTIC_SPOT_AT[8] = { float3(-8.762, 4.801, -0.420), float3(-8.762, 4.801, 0.440), float3(-8.762, 4.801, 1.300), float3(-8.762, 4.801, 2.160), float3(-6.938, 4.801, -0.420), float3(-6.938, 4.801, 0.440), float3(-6.938, 4.801, 1.300), float3(-6.938, 4.801, 2.160) };
static const float3 ATTIC_SPOT_TO[8] = { float3(-0.653, -0.758, 0.000), float3(-0.653, -0.758, 0.000), float3(-0.653, -0.758, 0.000), float3(-0.653, -0.758, 0.000), float3(0.653, -0.758, 0.000), float3(0.653, -0.758, 0.000), float3(0.653, -0.758, 0.000), float3(0.653, -0.758, 0.000) };
