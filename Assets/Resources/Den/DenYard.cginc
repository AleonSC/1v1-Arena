// Written by Art/Den/yard.py: the light in the backyard, for whatever moves about in it.
#define YARD_LAMPS 8
#define YARD_DOOR float4(4.730, -0.450, 1.050, 2.060) // the wall between the house and the yard, and the hole in it: from where to where along it, and how high
#define YARD_GAIN 0.5625
#define YARD_DARK half3(0.090, 0.081, 0.099)
#define YARD_SKY half3(0.153, 0.144, 0.270)
static const float4 YARD_LAMP_AT[8] = { float4(6.041, 2.490, 1.421, 0), float4(7.380, 2.383, -2.759, 0), float4(10.029, 2.771, 2.794, 0), float4(10.186, 2.337, -1.443, 0), float4(7.565, 2.525, 4.239, 0), float4(4.940, 1.840, 1.350, 0), float4(4.870, 1.400, 0.300, 0), float4(5.450, 0.800, 2.350, 0) };
static const half4 YARD_LAMP[8] = { half4(1.516, 1.031, 0.515, 0), half4(1.516, 1.031, 0.515, 0), half4(1.299, 0.884, 0.442, 0), half4(1.733, 1.178, 0.589, 0), half4(2.382, 1.620, 0.810, 0), half4(1.026, 0.739, 0.431, 0), half4(1.026, 0.718, 0.431, 0), half4(0.182, 0.066, 0.018, 0) };
