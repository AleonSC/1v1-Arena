// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.105, 0.012, 0.000)
#define LAMPS_HIGH float3(0.220, 0.123, 0.061)
#define FLOOR_LAMP float3(5.442, 3.408, 1.733)
#define TABLE_LAMP float3(5.531, 3.217, 1.564)
#define NOOK_LAMP float3(5.109, 3.312, 1.814)
#define KITCHEN_LAMP float3(18.680, 11.911, 6.200)
#define NIGHT_LOW float3(0.052, 0.033, 0.045)
#define NIGHT_HIGH float3(0.039, 0.030, 0.052)
#define ARCADE float3(1.492, 1.015, 1.257)
#define LAVA float3(0.124, 0.025, 0.129)
#define HOOD float3(0.352, 0.242, 0.077)
#define SCREEN 14.056
#define SCREEN_AIR 0.031
#define SMALL 3.110
#define PORCH_LAMP 11.024
#define FLOOR_LAMP_AT float3(1.820, 1.520, 2.180)
#define TABLE_LAMP_AT float3(-0.800, 0.900, -1.200)
#define NOOK_LAMP_AT float3(0.670, 1.760, -3.100)
#define KITCHEN_LAMP_AT float3(-4.120, 2.280, -0.300)
#define HOOD_AT float3(-4.960, 1.490, -0.130)
#define FRIDGE_AT float3(-4.680, 1.440, 1.220)
#define MICRO_AT float3(-4.800, 1.025, 0.600)
#define ARCADE_AT float3(2.180, 1.120, -2.020)
#define LAVA_AT float3(-1.470, 1.050, 2.190)
#define SCREEN_AT float3(0.750, 0.860, 1.890)
#define SMALL_AT float3(-3.070, 1.103, -1.504)
#define SMALL_WAY float3(0.993, 0.000, -0.122)
#define PORCH_AT float3(-2.300, 2.200, 3.250)
#define DOOR float3(-2.300, 0.000, 2.500)
#define PORCH half3(1.0, 0.72, 0.42)
#define NOOK float4(-0.500, 1.840, 2.060, -2.500) // the way into the nook: from where to where, how high, and at which z
#define BETWEEN -3.165 // the wall to the kitchen: what has a smaller x is in there
#define HATCH float4(-2.100, 0.320, 0.995, 1.980) // its two openings, over the bar and the doorway: from which z to which, and from how low to how high
#define WAY float4(0.560, 1.420, -1.000, 1.980)
#define FRIDGE_HOLE float4(1.220, 0.260, 1.550, -4.600) // what the open fridge shines out of: its middle along z, half as wide, how high, and at which x
#define MICRO_HOLE float4(0.600, 0.135, 1.100, -4.680)
