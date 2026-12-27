// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.226, 0.049, 0.000)
#define LAMPS_HIGH float3(0.353, 0.194, 0.094)
#define FLOOR_LAMP float3(6.273, 4.220, 2.302)
#define TABLE_LAMP float3(4.393, 2.699, 1.377)
#define NOOK_LAMP float3(4.658, 3.044, 1.682)
#define KITCHEN_LAMP float3(18.810, 11.082, 5.101)
#define HALL_LAMP float3(10.495, 6.977, 3.301)
#define BED_LAMP float3(31.037, 21.178, 10.895)
#define NIGHT_LOW float3(0.054, 0.034, 0.042)
#define NIGHT_HIGH float3(0.042, 0.031, 0.055)
#define ARCADE float3(1.592, 1.040, 1.318)
#define LAVA float3(0.132, 0.030, 0.146)
#define HOOD float3(0.439, 0.296, 0.088)
#define SCREEN 14.134
#define SCREEN_AIR 0.023
#define SMALL 3.099
#define PORCH_LAMP 10.999
#define FLOOR_LAMP_AT float3(1.820, 1.520, 2.180)
#define TABLE_LAMP_AT float3(-0.800, 0.900, -1.200)
#define NOOK_LAMP_AT float3(0.670, 1.760, -3.100)
#define KITCHEN_LAMP_AT float3(-4.120, 2.280, -0.300)
#define HALL_LAMP_AT float3(-1.400, 2.200, -4.350)
#define BED_LAMP_AT float3(-3.760, 1.930, -4.360)
#define BATH_LAMP_AT float3(0.990, 1.860, -4.740)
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
#define HALL float4(-1.900, -0.900, -1.000, 2.050) // the way into the hallway, next to the nook's
#define BESIDE float2(-1.960, -0.700) // the walls on both sides of it, to the bedroom and to the nook and the bathroom: at which x
#define BED_WAY float4(-3.950, -3.130, -1.000, 2.020) // the bedroom's doorway: from which z to which, and how high
#define BATH_WALL -4.225 // what has a smaller z, and is on the nook's side of the hallway, is in the bathroom
#define FRIDGE_HOLE float4(1.220, 0.260, 1.550, -4.600) // what the open fridge shines out of: its middle along z, half as wide, how high, and at which x
#define MICRO_HOLE float4(0.600, 0.135, 1.100, -4.680)
