// Written by Art/Den/light.py: where the room's lamps are, and how strong they are on something in the middle of it.
#define LAMPS_LOW float3(0.252, 0.070, 0.000)
#define LAMPS_HIGH float3(0.417, 0.222, 0.106)
#define FLOOR_LAMP float3(2.872, 1.941, 1.112)
#define TABLE_LAMP float3(3.589, 2.310, 1.321)
#define NOOK_LAMP float3(9.892, 7.020, 4.076)
#define KITCHEN_LAMP float3(17.164, 10.100, 4.775)
#define HALL_LAMP float3(8.434, 5.831, 2.992)
#define BED_LAMP float3(30.110, 20.595, 10.706)
#define FAN_LAMP float3(11.457, 7.644, 4.058)
#define NIGHT_LOW float3(0.044, 0.020, 0.016)
#define NIGHT_HIGH float3(0.075, 0.055, 0.080)
#define FIRE float3(4.276, 2.227, 2.024)
#define LAVA float3(0.241, 0.077, 0.256)
#define HOOD float3(0.339, 0.237, 0.074)
#define SCREEN 12.880
#define SCREEN_AIR 0.010
#define SMALL 2.901
#define PORCH_LAMP 10.630
#define FLOOR_LAMP_AT float3(4.320, 1.520, -1.120)
#define TABLE_LAMP_AT float3(-0.120, 1.130, 0.620)
#define NOOK_LAMP_AT float3(1.250, 1.900, -3.500)
#define KITCHEN_LAMP_AT float3(-4.120, 2.280, -0.300)
#define HALL_LAMP_AT float3(-1.400, 2.200, -4.600)
#define BED_LAMP_AT float3(-3.760, 1.930, -4.360)
#define FAN_LAMP_AT float3(0.460, 2.300, 0.100)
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
#define TALL 2.850 // how high the living room and the kitchen are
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
