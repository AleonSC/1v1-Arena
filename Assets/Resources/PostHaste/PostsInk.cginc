// What the three shaders of Post Haste share.
#ifndef POSTS_INK
#define POSTS_INK

float4 _PostsEye;     // where it is
float4x4 _PostsLook;  // from the world to how the eye sees it
float4 _PostsSize;    // the picture's width and height, how big a pixel of a picture 720 high is, how much bigger the first pass draws
float _PostsTime, _PostsLake; // seconds; how high the water stands
sampler2D _PostsNoise; // from PostsNoise.cs

/// Clouds: about 0.48 on average, a cell is 1 wide.
float Fbm(float2 p) { return tex2Dlod(_PostsNoise, float4(p / 8, 0, 0)).r; }
/// One size only, softly from 0 to 1.
float Soft(float2 p) { return tex2Dlod(_PostsNoise, float4(p / 8, 0, 0)).g; }
/// Different in every pixel.
float Grain(float2 p) { return tex2Dlod(_PostsNoise, float4((floor(p) + 0.5) / 512, 0, 0)).b; }

#endif
