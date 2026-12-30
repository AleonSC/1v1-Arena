// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.166, 0.036, 0.000)
#define LAMPS_HIGH float3(0.279, 0.159, 0.080)
#define FLOOR_LAMP float3(3.011, 2.009, 1.114)
#define TABLE_LAMP float3(4.519, 2.858, 1.463)
#define NOOK_LAMP float3(10.284, 7.097, 4.149)
#define KITCHEN_LAMP float3(16.933, 10.071, 4.827)
#define HALL_LAMP float3(9.528, 6.272, 3.047)
#define BED_LAMP float3(30.993, 21.003, 10.841)
#define NIGHT_LOW float3(0.037, 0.017, 0.024)
#define NIGHT_HIGH float3(0.050, 0.043, 0.075)
#define FIRE float3(2.840, 1.496, 0.862)
#define LAVA float3(0.250, 0.086, 0.294)
#define HOOD float3(0.334, 0.227, 0.064)
#define SCREEN 12.919
#define SCREEN_AIR 0.009
#define SMALL 2.912
#define PORCH_LAMP 10.721
#define FLOOR_LAMP_AT float3(4.320, 1.520, -1.120)
#define TABLE_LAMP_AT float3(-0.120, 1.130, 0.620)
#define NOOK_LAMP_AT float3(1.250, 1.900, -3.500)
#define KITCHEN_LAMP_AT float3(-4.120, 2.280, -0.300)
#define HALL_LAMP_AT float3(-1.400, 2.200, -4.600)
#define BED_LAMP_AT float3(-3.760, 1.930, -4.360)
#define BATH_LAMP_AT float3(0.990, 1.860, -5.340)
#define HOOD_AT float3(-4.960, 1.490, -0.130)
#define FRIDGE_AT float3(-4.680, 1.440, 1.220)
#define MICRO_AT float3(-4.800, 1.025, 0.600)
#define FIRE_AT float3(1.900, 0.420, 2.020)
#define SCREEN_WAY float3(-0.707, 0.000, -0.707)
#define LAVA_AT float3(4.290, 1.050, -2.300)
#define SCREEN_AT float3(3.502, 0.860, 1.502)
#define SMALL_AT float3(-3.070, 1.103, -1.504)
#define SMALL_WAY float3(0.993, 0.000, -0.122)
#define PORCH_AT float3(-2.300, 2.200, 3.250)
#define DOOR float3(-2.300, 0.000, 2.500)
#define PORCH half3(1.0, 0.72, 0.42)
#define NOOK float4(-0.500, 4.050, 2.400, -2.500) // the way into the nook: from where to where, how high, and at which z
#define BETWEEN -3.165 // the wall to the kitchen: what has a smaller x is in there
#define HATCH float4(-2.100, 0.320, 0.995, 1.980) // its two openings, over the bar and the doorway: from which z to which, and from how low to how high
#define WAY float4(0.560, 1.420, -1.000, 1.980)
#define HALL float4(-1.900, -0.900, -1.000, 2.050) // the way into the hallway, next to the nook's
#define BESIDE float2(-1.960, -0.700) // the walls on both sides of it, to the bedroom and to the nook and the bathroom: at which x
#define BED_WAY float4(-3.950, -3.130, -1.000, 2.020) // the bedroom's doorway: from which z to which, and how high
#define BATH_WALL -4.800 // what has a smaller z, and is on the nook's side of the hallway, is in the bathroom
#define FRIDGE_HOLE float4(1.220, 0.260, 1.550, -4.600) // what the open fridge shines out of: its middle along z, half as wide, how high, and at which x
#define MICRO_HOLE float4(0.600, 0.135, 1.100, -4.680)
#define FAN_LAMP float3(6.000, 4.300, 2.400)
#define FAN_LAMP_AT float3(0.460, 2.300, 0.100)
#define TALL 2.850 // how high the living room and the kitchen are
