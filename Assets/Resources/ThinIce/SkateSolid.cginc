// The canal and everything on its banks: used as it is by SkateSolid.shader, and upside down by SkateMirror.shader.
#ifndef SKATE_SOLID_INCLUDED
#define SKATE_SOLID_INCLUDED
#include "Skate.cginc"

sampler2D _Main, _Bumps, _Light;
half4 _Look; // smoothness, metal, kind (0 paint on a grey texture, 1 windows, 2 thin things without a texture, 3 lamps, 4 snow)

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
};

struct v2f
{
    float4 pos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 world : TEXCOORD1;
    half3 normal : TEXCOORD2;
    half4 color : COLOR;
};

v2f vert (appdata v)
{
    v2f o;
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
    float3 at = o.world;
    #ifdef SKATE_MIRROR
    at.y = -at.y;
    #endif
    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.uv = float4(v.uv, v.uv1);
    o.color = half4(Pick(v.color.rgb), v.color.a);
    return o;
}

// The bumps' own axes, worked out from how the texture runs across the screen.
half3 Bumped(float3 p, half3 n, float2 uv)
{
    half3 b = UnpackNormal(tex2D(_Bumps, uv));
    float3 dx = ddx(p), dy = ddy(p);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(dy, n), c = cross(n, dx);
    float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
    float k = max(dot(t, t), dot(s, s));
    if (k < 1e-12) return n;
    k = rsqrt(k) * (dot(dx, a) < 0 ? -1 : 1); // some machines count the screen's rows from the bottom
    return normalize(t * k * b.x + s * k * b.y + n * b.z);
}

half4 frag (v2f i) : SV_Target
{
    #ifdef SKATE_MIRROR
    clip(i.world.y - 0.004);
    #endif
    float kind = _Look.z;
    half3 c;
    if (kind > 2.5 && kind < 3.5) c = i.color.rgb * 3.4 * _SkateMood.x * _SkateCold.w; // it shines by itself
    else
    {
        half4 tex = tex2D(_Main, i.uv.xy);
        half3 light = tex2D(_Light, i.uv.zw).rgb, n = normalize(i.normal);
        light *= light * TOP * _SkateMood.x;
        if (kind > 0.5 && kind < 1.5) // windows: most have somebody home
        {
            half lit = tex.a * i.color.a;
            half3 room = Lin(tex.rgb);
            c = room * light * 0.9 + room * lit * 1.9 * _SkateMood.x * _SkateCold.w;
            // The evening in the glass.
            float3 view = normalize(_WorldSpaceCameraPos - i.world);
            float3 way = reflect(-view, n);
            c += Haze(way) * (0.05 + 0.35 * pow(1 - saturate(dot(n, view)), 4)) * saturate(1 - lit * 0.6) * step(tex.a, 0.999);
        }
        else if (kind > 1.5 && kind < 2.5)
        {
            // Reeds, twigs and iron against the light: they have no light of their own on the map, only the air's.
            half up = 0.75 + 0.25 * n.y;
            c = i.color.rgb * light * up;
            c += i.color.rgb * Haze(SUN) * 0.10 * saturate(dot(n, SUN) * 0.5 + 0.5);
        }
        else
        {
            half3 paint = min(Lin(tex.rgb) * 4.6 * i.color.rgb, 0.95);
            #ifndef SKATE_MIRROR
            half3 b = Bumped(i.world, n, i.uv.xy);
            // The baked light has no direction: pretend that most comes from where the sky is bright, just for the bumps.
            light *= clamp(1 + dot(b - n, normalize(SUN + float3(0, max(0.35, _SkateSun.y), 0))) * 0.9, 0.35, 1.8);
            float3 view = normalize(_WorldSpaceCameraPos - i.world);
            half facing = saturate(dot(b, view)), smooth = saturate(_Look.x * (0.55 + 0.9 * tex.a));
            c = paint * light;
            if (kind > 3.5)
            {
                // Snow: light gets into it and comes out blue, and here and there a flake catches the eye.
                c *= half3(0.93, 0.98, 1.07) * 1.3;
                float near = saturate(1 - distance(_WorldSpaceCameraPos, i.world) / 22);
                if (near > 0)
                {
                    float2 cell = floor(i.uv.xy * 230);
                    float spark = Hash(cell), turn = frac(spark * 57.3 + dot(view, float3(7.1, 9.7, 8.3)) * 1.6);
                    c += light * near * step(0.982, spark) * smoothstep(0.90, 1, turn) * 5;
                }
            }
            else c += Haze(reflect(-view, b)) * smooth * (0.03 + 0.55 * pow(1 - facing, 5)) * saturate(light.b * 3);
            #else
            c = paint * light;
            #endif
        }
    }
    #ifdef SKATE_MIRROR
    float3 p = float3(i.world.x, -i.world.y, i.world.z);
    #else
    float3 p = i.world;
    #endif
    return Out(Calm(Air(c, p)), 1);
}
#endif
