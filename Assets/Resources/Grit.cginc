// Shared by the passes of Grit.shader. Define GRIT_LIT for the passes that light it.
#ifndef GRIT_INCLUDED
#define GRIT_INCLUDED
#include "UnityCG.cginc"

sampler2D _GritTex; // r: grain, g: blotches, b: cracks (0 in the crack), a: long fibres

UNITY_INSTANCING_BUFFER_START(Props)
    UNITY_DEFINE_INSTANCED_PROP(half4, _Color)
    UNITY_DEFINE_INSTANCED_PROP(float4, _Fx)
UNITY_INSTANCING_BUFFER_END(Props)

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    half4 color : COLOR;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

// Model space in metres, so detail keeps its size when a model is scaled.
float3 Metres(float3 p)
{
    float3x3 m = (float3x3)unity_ObjectToWorld;
    return p * float3(length(mul(m, float3(1, 0, 0))), length(mul(m, float3(0, 1, 0))), length(mul(m, float3(0, 0, 1))));
}

half4 Noise(float3 p, float3 n)
{
    float3 w = n * n;
    w *= w;
    w /= w.x + w.y + w.z + 1e-4;
    return tex2D(_GritTex, p.zy) * w.x + tex2D(_GritTex, p.xz) * w.y + tex2D(_GritTex, p.xy) * w.z;
}

// Rotting away: holes that open up along the blotches.
void Rot(float3 p, float3 n, float amount)
{
    if (amount > 0.001) clip(Noise(p * 1.7, n).g * 0.6 + Noise(p * 5.0, n).r * 0.4 - (amount * 1.1 - 0.05));
}

#ifdef GRIT_LIT
#include "Lighting.cginc"
#include "AutoLight.cginc"
#include "UnityPBSLighting.cginc"

struct v2f
{
    float4 pos : SV_POSITION;
    float3 world : TEXCOORD0;
    half3 normal : TEXCOORD1;
    float3 local : TEXCOORD2;  // metres
    half3 localNormal : TEXCOORD3;
    half4 color : COLOR;
    float2 kind : TEXCOORD4;
    UNITY_FOG_COORDS(5)
    UNITY_SHADOW_COORDS(6)
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

v2f vert (appdata v)
{
    v2f o;
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    o.local = Metres(v.vertex.xyz) + UNITY_ACCESS_INSTANCED_PROP(Props, _Fx).w * float3(7.3, 3.1, 5.7);
    if (v.uv.x > 12.5) // grass, in the wind
    {
        float3 at = mul(unity_ObjectToWorld, v.vertex).xyz;
        v.vertex.xz += sin(_Time.y * float2(1.7, 1.3) + at.xz * 0.9) * 0.05 * v.uv.y;
        v.uv.y = 0;
    }
    o.pos = UnityObjectToClipPos(v.vertex);
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.normal = UnityObjectToWorldNormal(v.normal);
    o.localNormal = v.normal;
    o.color = v.color;
    #ifndef UNITY_COLORSPACE_GAMMA
    o.color.rgb = GammaToLinearSpace(o.color.rgb);
    #endif
    o.kind = v.uv;
    UNITY_TRANSFER_FOG(o, o.pos);
    UNITY_TRANSFER_SHADOW(o, float2(0, 0));
    return o;
}

struct Skin
{
    half3 albedo, glow;
    half smooth, metal, height, shine; // height in metres; shine = strength of the sky's reflection
};

half3 Paint(half r, half g, half b)
{
    #ifdef UNITY_COLORSPACE_GAMMA
    return half3(r, g, b);
    #else
    return GammaToLinearSpace(half3(r, g, b));
    #endif
}

Skin Look(v2f i, half4 tint, float4 fx)
{
    float3 p = i.local;
    half3 n = normalize(i.localNormal);
    half4 a = Noise(p * 1.3, n), b = Noise(p * 0.21 + 0.37, n);
    int kind = (int)(i.kind.x + 0.5);

    Skin s;
    s.albedo = i.color.rgb * lerp(half3(1, 1, 1), tint.rgb, i.color.a);
    s.smooth = 0.25; s.metal = 0; s.shine = 0.4;
    s.height = a.r * 0.004;
    s.glow = 0;

    if (kind == 0) s.albedo *= 0.8 + 0.4 * a.r;                                   // plain
    else if (kind == 1)                                                           // cloth
    {
        half weave = Noise(p * 6.0, n).a;
        s.albedo *= 0.78 + 0.3 * weave + 0.24 * (a.r - 0.5);
        s.albedo = lerp(s.albedo, s.albedo * Paint(0.5, 0.42, 0.33), 0.85 * smoothstep(0.42, 0.72, a.g)); // stains
        s.smooth = 0.08; s.shine = 0.1;
        s.height = weave * 0.0015 + a.g * 0.03;
    }
    else if (kind == 2)                                                           // dead skin
    {
        half vein = 1 - smoothstep(0.02, 0.14, a.b);
        s.albedo *= 0.62 + 0.75 * a.g;
        s.albedo = lerp(s.albedo, s.albedo * Paint(0.55, 0.35, 0.5), vein * 0.6);
        s.smooth = 0.3 + 0.2 * a.r; s.shine = 0.35;
        s.height = a.g * 0.014 + a.r * 0.004;
    }
    else if (kind == 3)                                                           // raw flesh and blood
    {
        s.albedo *= 0.45 + 1.0 * a.g;
        half pool = n.y > 0.97; // lies flat and still
        s.smooth = 0.82; s.shine = pool ? 0.35 : 1;
        s.height = (a.g * 0.03 + a.r * 0.008) * (pool ? 0.12 : 1);
    }
    else if (kind == 4)                                                           // bare metal
    {
        s.albedo *= 0.7 + 0.6 * a.a;
        s.metal = 0.75; s.smooth = 0.42 + 0.25 * a.r;
        s.height = a.a * 0.001;
        s.shine = 0.8;
    }
    else if (kind == 5)                                                           // paint, rusting through
    {
        half rust = smoothstep(0.53, 0.62, a.g * 0.55 + b.g * 0.35 + a.r * 0.15);
        half3 iron = lerp(Paint(0.24, 0.1, 0.05), Paint(0.42, 0.2, 0.09), a.r);
        s.albedo = lerp(s.albedo * (0.82 + 0.3 * a.r), iron, rust);
        s.smooth = lerp(0.58, 0.12, rust); s.shine = lerp(0.9, 0.05, rust);
        s.height = rust * -0.002 + a.r * 0.002 * rust;
    }
    else if (kind == 6)                                                           // wood
    {
        s.albedo *= 0.5 + 0.9 * a.a;
        s.albedo *= 0.85 + 0.35 * a.g;
        s.smooth = 0.14; s.shine = 0.15;
        s.height = a.a * 0.012;
    }
    else if (kind == 7)                                                           // concrete, streaked by rain
    {
        half streak = tex2D(_GritTex, float2((p.x + p.z) * 0.45, p.y * 0.05)).g * (1 - abs(n.y));
        half crack = 1 - smoothstep(0.0, 0.06, b.b);
        s.albedo *= 0.72 + 0.5 * a.r * 0.6 + 0.3 * b.g;
        s.albedo *= 1 - 0.38 * smoothstep(0.5, 0.78, streak);
        s.albedo *= 1 - 0.6 * crack;
        s.smooth = 0.1 + 0.15 * smoothstep(0.5, 0.75, streak); s.shine = 0.15;
        s.height = a.r * 0.006 - crack * 0.02;
    }
    else if (kind == 8)                                                           // asphalt with puddles
    {
        half crack = 1 - smoothstep(0.0, 0.05, b.b + (a.r - 0.5) * 0.1);
        half pool = smoothstep(0.55, 0.6, tex2D(_GritTex, p.xz * 0.085 + 0.2).g + (a.r - 0.5) * 0.04);
        half damp = smoothstep(0.42, 0.6, tex2D(_GritTex, p.xz * 0.085 + 0.2).g);
        half grain = tex2D(_GritTex, p.xz * 5.0).r;
        s.albedo *= 0.55 + 0.9 * grain;
        s.albedo *= (0.8 + 0.4 * b.r) * (1 - 0.65 * crack);
        s.albedo *= 1 - 0.45 * damp - 0.3 * pool;
        s.smooth = lerp(lerp(0.22, 0.6, damp), 0.92, pool);
        s.shine = lerp(lerp(0.2, 0.7, damp), 1.6, pool);
        s.height = lerp(grain * 0.006 - crack * 0.012, 0, pool);
    }
    else if (kind == 9)                                                           // earth and dead grass
    {
        half grass = smoothstep(0.4, 0.6, b.g * 0.7 + a.g * 0.35);
        half3 dirt = Paint(0.2, 0.16, 0.12) * (0.55 + 0.9 * a.r);
        half blades = tex2D(_GritTex, p.xz * 4.3).r * 0.6 + tex2D(_GritTex, p.zx * float2(1.9, 7.0) + p.y).a * 0.4;
        s.albedo = lerp(dirt, s.albedo * (0.3 + 1.4 * blades), grass);
        half mud = smoothstep(0.5, 0.68, tex2D(_GritTex, p.zx * 0.17 + 0.6).g) * (1 - grass);
        s.smooth = 0.06 + 0.42 * mud; s.shine = 0.1 + 0.6 * mud;
        s.height = (lerp(a.r, blades, grass) * 0.013 + a.g * 0.05) * (1 - 0.8 * mud);
    }
    else if (kind == 10)                                                          // dark glass
    {
        half crack = 1 - smoothstep(0.0, 0.03, a.b);
        s.albedo += crack * 0.12;
        s.smooth = 0.94; s.shine = 1.6;
        s.height = 0;
    }
    else if (kind == 13) { s.albedo *= 0.7 + 0.6 * a.r; s.smooth = 0.12; s.shine = 0.1; s.height = 0; } // grass blades

    s.glow = s.albedo * i.kind.y;

    // Blood soaks in blotch by blotch.
    half soaked = a.g + 0.35 * b.g + (a.r - 0.5) * 0.2, blood = smoothstep(0.0, 0.1, fx.z) * smoothstep(1.16 - 0.65 * fx.z, 1.3 - 0.65 * fx.z, soaked);
    s.albedo = lerp(s.albedo, Paint(0.17, 0.012, 0.01) * (0.6 + 0.8 * a.r), blood * 0.9);
    s.smooth = lerp(s.smooth, 0.62, blood); s.shine = lerp(s.shine, 0.5, blood);
    s.glow *= 1 - blood;

    s.glow += fx.x * Paint(0.85, 0.3, 0.22);
    return s;
}

// Tilt the normal by the slope of `height` across the screen. Fades out before it would shimmer.
half3 Bump(float3 at, half3 n, half height)
{
    float3 dx = ddx(at), dy = ddy(at);
    float3 r1 = cross(dy, n), r2 = cross(n, dx);
    float det = dot(dx, r1);
    float fade = saturate(1.4 - length(fwidth(at)) * 14.0);
    float3 slope = (det < 0 ? -1 : 1) * (ddx(height) * r1 + ddy(height) * r2) * fade;
    return normalize(abs(det) * n - slope + n * 1e-9);
}

half4 Shade(v2f i, bool first)
{
    UNITY_SETUP_INSTANCE_ID(i);
    half4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
    float4 fx = UNITY_ACCESS_INSTANCED_PROP(Props, _Fx);
    Rot(i.local, normalize(i.localNormal), fx.y);

    if (i.kind.x > 10.5 && i.kind.x < 12.5) // lamps and eyes; and the far-off city, which fog leaves alone
    {
        half3 lit = i.color.rgb * lerp(half3(1, 1, 1), tint.rgb, i.color.a) * max(i.kind.y, 1);
        half4 c = first ? half4(lit * (1 - fx.y), 1) : half4(0, 0, 0, 1);
        if (i.kind.x < 11.5) { UNITY_APPLY_FOG(i.fogCoord, c); }
        return c;
    }

    Skin s = Look(i, tint, fx);
    half3 view = normalize(_WorldSpaceCameraPos - i.world);
    half3 normal = Bump(i.world, normalize(i.normal), s.height);

    half reflectivity;
    half3 spec;
    half3 diff = DiffuseAndSpecularFromMetallic(s.albedo, s.metal, spec, reflectivity);

    UNITY_LIGHT_ATTENUATION(atten, i, i.world);
    UnityLight light;
    light.color = _LightColor0.rgb * atten;
    light.dir = normalize(UnityWorldSpaceLightDir(i.world));
    UnityIndirect ambient;
    ambient.diffuse = 0;
    ambient.specular = 0;
    if (first)
    {
        ambient.diffuse = ShadeSH9(half4(normal, 1));
        // A made-up night sky to reflect: whatever skybox the open scene has would be far too bright.
        half up = reflect(-view, normal).y;
        half3 sky = lerp(unity_AmbientEquator.rgb, unity_AmbientSky.rgb * 1.15, saturate(up * 1.6));
        sky = lerp(sky, unity_FogColor.rgb * 1.5, saturate(1 - abs(up) * 5));
        ambient.specular = lerp(sky, unity_AmbientGround.rgb, saturate(-up * 4)) * s.shine;
    }
    half4 c = UNITY_BRDF_PBS(diff, spec, reflectivity, s.smooth, normal, view, light, ambient);
    if (first)
    {
        c.rgb += s.glow;
        // Moonlight catching the edges of anything that isn't flat ground.
        if (i.kind.x < 3.5)
        {
            half edge = 1 - saturate(dot(normal, view));
            c.rgb += edge * edge * edge * (0.35 + 0.65 * saturate(normal.y + 0.3)) * unity_AmbientSky.rgb * 0.55;
        }
        if (fx.y > 0.001) c.rgb *= 1 - fx.y * 0.8;
    }
    // A mirror-smooth puddle would otherwise sparkle right through the bloom.
    #ifdef UNITY_COLORSPACE_GAMMA
    c.rgb = min(c.rgb, 4);
    #else
    c.rgb = min(c.rgb, 2.5);
    #endif
    UNITY_APPLY_FOG(i.fogCoord, c);
    c.a = 1;
    return c;
}
#endif
#endif
