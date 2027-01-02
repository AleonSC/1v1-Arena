// The corners and the paint of everything solid: see PicnicSolid.shader.
struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv0 : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Team) // whose colour, and how much of it
    UNITY_DEFINE_INSTANCED_PROP(float, _Walk)  // how far its legs have come
UNITY_INSTANCING_BUFFER_END(Props)

/// Legs swing and wings beat.
float3 Limbs(appdata v)
{
    float3 p = v.vertex.xyz;
    float walk = UNITY_ACCESS_INSTANCED_PROP(Props, _Walk), much = v.uv0.x;
    if (v.uv0.y > -0.5)
    {
        p.x += sin(walk * 9.0 + v.uv0.y) * much * 0.16;
        p.y += max(0.0, cos(walk * 9.0 + v.uv0.y)) * much * 0.1;
    }
    else p.y += sin(walk * 60.0) * much * 0.5;
    return p;
}

float3 Hue(appdata v)
{
    float4 team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
    return lerp(Real(v.color.rgb), team.rgb, v.color.a * team.a);
}

/// Paper shows through here and there.
float3 Blotched(float3 c, float3 at) { return lerp(c, float3(0.93, 0.84, 0.66), 0.02 + 0.2 * Noise3(at * 4.0) * Noise3(at * 11.0)); }
