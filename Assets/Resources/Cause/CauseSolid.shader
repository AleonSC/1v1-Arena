// Everything solid in Probable Cause. What a spot is made of, how much it shines and how much light gets there come with the model
// (Art/Cause/layby.py); grain, weave, flakes in the paint and the flowers on a shirt are worked out here.
Shader "Cause/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how warm it glows when it's looked at", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, or the paint of a passing car; w: how bright its lamps are", Vector) = (1, 1, 1, 1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Sides left out", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Cause.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float4 _Tint, _Team;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };

    bool Leaf(float kind) { return kind > 17.5 && kind < 18.5; }

    float3 World(float4 vertex, float kind)
    {
        float3 p = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
        return Leaf(kind) ? Swayed(p, unity_ObjectToWorld._m13) : p;
    }

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float4 uv : TEXCOORD2;      // uv in metres (cloth with a pattern), what it is made of, how much it shines
        float3 at : TEXCOORD3;      // in the thing's own metres, y up, so that its grain goes along with it
        float4 color : COLOR;
        UNITY_SHADOW_COORDS(4)
    };

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.world = World(v.vertex, v.made.x);
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
        o.at = float3(v.vertex.x, v.vertex.z, -v.vertex.y) * length(unity_ObjectToWorld._m00_m10_m20); // the files have z up
        o.uv = float4(v.uv, v.made);
        o.color = v.color;
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
        return o;
    }

    // Tilts n the way a surface with bumps `high` metres high would lie.
    float3 Bumped(float3 n, float3 p, float high)
    {
        float3 dx = ddx(p), dy = ddy(p), a = cross(dy, n), b = cross(n, dx);
        float d = dot(dx, a);
        float3 g = sign(d) * (ddx(high) * a + ddy(high) * b);
        return normalize(max(abs(d), 1e-9) * n - g);
    }

    // Big flowers and leaves, one to every cell: x how much of a flower, y its middle, z leaf.
    float3 Flowers(float2 uv)
    {
        float3 got = float3(0, 0, 0);
        [unroll] for (int k = 0; k < 2; k++)
        {
            float2 q = uv / 0.115 + k * float2(0.5, 0.43), cell = floor(q);
            float a = Hash(float3(cell, k + 2.0)), b = Hash(float3(cell, k + 9.0));
            float2 to = q - cell - 0.5 - 0.16 * (float2(a, b) - 0.5);
            float r = length(to), turn = atan2(to.y, to.x) + a * 6.28;
            if (k == 0) { got.x = smoothstep(0.02, -0.02, r - 0.30 - 0.085 * cos(turn * 5.0)); got.y = smoothstep(0.09, 0.05, r) + 0.5 * smoothstep(0.03, 0.0, abs(sin(turn * 2.5)) * r) * got.x; }
            else got.z = smoothstep(0.02, -0.02, abs(sin(turn)) * r - 0.13 * saturate(1.0 - r * 2.2)) * step(b, 0.85);
        }
        return got;
    }

    Stuff Matter(v2f i, float face)
    {
        float3 n = normalize(i.normal) * (face < 0.0 ? -1.0 : 1.0), p = i.at, c = Pick(i.color.rgb), v = normalize(_WorldSpaceCameraPos - i.world), team = Pick(_Team.rgb);
        float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), detail = saturate(1.3 - far / 9.0), high = 0.0, lit = _Team.w;
        Stuff s;
        s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0; s.clear = 0.0;

        if (kind < 0.5) // plastic, paint, anything plain
        {
            float w = Fbm(p * 23.0);
            s.smooth *= 0.7 + 0.5 * w;
            c *= 0.90 + 0.18 * w;
        }
        else if (kind < 1.5) // bare metal
        {
            float w = Fbm(p * 14.0);
            s.metal = 0.75; s.smooth *= 0.78 + 0.44 * Noise(p * 40.0);
            c *= 0.85 + 0.3 * w;
        }
        else if (kind < 2.5 || kind > 23.5 && kind < 24.5) // the paint of cars; a passing one has its own
        {
            if (kind > 20.0) c *= team;
            float a = Fbm(p * 3.0), dust = smoothstep(0.35, 0.75, Fbm(p * float3(5.0, 9.0, 5.0)));
            s.clear = 1.0 - 0.6 * dust;
            s.smooth = 0.55; s.metal = 0.12;
            c = lerp(c * (0.90 + 0.18 * a), float3(0.16, 0.14, 0.11), dust * 0.12);
            high = Noise(p * 420.0) * 0.00004 * detail;
        }
        else if (kind < 3.5) // rubber
        {
            c *= 0.8 + 0.4 * Fbm(p * 30.0);
        }
        else if (kind < 4.5) // glass that nobody can look through
        {
            float dirt = smoothstep(0.42, 0.72, Fbm(p * 6.0));
            c *= 0.5 + 0.6 * dirt;
            s.smooth *= 1.0 - 0.18 * dirt; s.clear = 1.0;
        }
        else if (kind < 5.5) // chrome, with a few spots
        {
            float spot = smoothstep(0.66, 0.78, Fbm(p * 37.0));
            s.metal = 1.0; s.smooth *= 1.0 - 0.4 * spot;
            c *= 1.0 - 0.45 * spot;
        }
        else if (kind < 6.5) { s.glow = c * (2.6 * lit); c *= 0.25; } // small lamps, screens
        else if (kind < 7.5) // wood that is really a photograph of wood
        {
            float run = Noise(p * float3(90.0, 90.0, 3.0) + Noise(p * 5.0) * 2.0), wave = Noise(p * float3(16.0, 26.0, 1.3) + 3.0);
            c *= 0.55 + 0.50 * run + 0.42 * smoothstep(0.35, 0.7, wave);
            s.clear = 0.35;
        }
        else if (kind < 8.5 || kind > 12.5 && kind < 13.5) // cloth; the second in the player's colour
        {
            if (kind > 10.0) c *= team;
            float3 q = p * 900.0;
            float weave = sin(q.x + q.y) * sin(q.y - q.z);
            c *= (0.86 + 0.26 * Fbm(p * 9.0)) * (1.0 + 0.10 * weave * detail * detail);
            high = Fbm(p * 11.0) * 0.0025;
            s.thin = 0.05;
        }
        else if (kind < 9.5) // skin
        {
            float a = Fbm(p * 21.0), pore = Noise(p * 260.0);
            c *= 0.88 + 0.22 * a;
            high = a * 0.0010 + pore * 0.00022 * detail;
            s.smooth *= 0.75 + 0.45 * a; s.thin = 0.18;
        }
        else if (kind < 10.5) // hair
        {
            float a = Noise(p * float3(160.0, 14.0, 160.0));
            c *= 0.55 + 0.8 * a; high = a * 0.0010;
            s.smooth *= 0.8 + 0.8 * a;
        }
        else if (kind < 11.5) // leather
        {
            float a = Noise(p * 130.0), b = Fbm(p * 12.0);
            c *= 0.80 + 0.32 * b; high = a * 0.0004 * detail;
            s.smooth *= 0.75 + 0.5 * b;
        }
        else if (kind < 12.5) // the shirt; and, where nobody laid out a pattern, a blanket
        {
            float2 q = i.uv.xy;
            if (abs(q.x) + abs(q.y) < 1e-5)
            {
                float2 w = abs(frac(p.xz * 5.5) - 0.5), fine = step(0.44, w) + 0.6 * step(0.21, w) * step(w, 0.27);
                c = lerp(c, float3(0.55, 0.42, 0.14), 0.5 * (fine.x + fine.y) * 0.6) * (0.62 + 0.4 * (step(0.25, w.x) + step(0.25, w.y)) * 0.6);
                high = Noise(p * 160.0) * 0.0008 * detail;
            }
            else
            {
                float3 f = Flowers(q);
                float3 base = team * 0.85 + 0.015, light = lerp(team, float3(1, 1, 1), 0.78);
                float3 made = lerp(base, float3(0.045, 0.16, 0.07), f.z);
                made = lerp(made, light, f.x);
                made = lerp(made, float3(0.80, 0.42, 0.05), saturate(f.y) * f.x);
                c *= made * (0.9 + 0.2 * Fbm(p * 12.0)) * 1.25;
            }
            high += Fbm(p * 11.0) * 0.0022;
            s.thin = 0.08;
        }
        else if (kind < 14.5) // tar
        {
            float3 q = i.world;
            float a = Fbm(q * 0.8), grit = Noise(q * 95.0), stone = smoothstep(0.62, 0.8, Noise(q * 52.0)) * detail;
            float crack = smoothstep(0.018, 0.0, abs(Fbm(q * float3(0.55, 1.0, 0.35) + 5.0) - 0.5)) * smoothstep(0.4, 0.6, a);
            c *= (0.60 + 0.5 * a) * (0.82 + 0.36 * grit * detail + 0.18 * (1.0 - detail)) * (1.0 - 0.7 * crack);
            c += stone * 0.02;
            high = (grit * 0.0022 + stone * 0.0016) * detail - crack * 0.004;
            s.smooth *= 0.7 + 0.8 * a;
        }
        else if (kind < 15.5) // gravel
        {
            float3 q = i.world;
            float a = Fbm(q * 1.1), big = Noise(q * float3(34.0, 20.0, 34.0)), small = Noise(q * float3(83.0, 40.0, 83.0)), pebble = smoothstep(0.55, 0.80, big);
            c *= (0.62 + 0.45 * a) * (0.62 + 0.40 * small + 0.55 * pebble * detail + 0.25 * (1.0 - detail));
            c = lerp(c, c * float3(1.15, 1.0, 0.82), Noise(q * 21.0));
            high = (pebble * 0.010 + small * 0.004) * detail + a * 0.012;
        }
        else if (kind < 17.5) // earth, and the grass on it
        {
            float3 q = i.world;
            float a = Fbm(q * 0.9), b = Fbm(q * 6.0), blades = Noise(float3(q.x * 38.0 + b * 5.0, 0.0, q.z * 11.0)) * Noise(float3(q.x * 12.0, 3.0, q.z * 41.0 + a * 6.0));
            c *= 0.42 + 0.55 * a + 1.5 * blades * detail + 0.35 * (1.0 - detail);
            high = b * 0.020 + blades * 0.05 * detail;
        }
        else if (kind < 18.5) // leaves
        {
            c *= (0.72 + 0.50 * Noise(i.world * float3(1.3, 0.8, 1.3))) * (0.86 + 0.28 * Noise(i.world * 24.0));
            s.thin = 0.5;
        }
        else if (kind < 19.5) // rust
        {
            float a = Fbm(p * 7.0), b = Noise(p * 61.0);
            c *= lerp(float3(0.72, 0.66, 0.62), float3(1.35, 1.12, 0.95), smoothstep(0.32, 0.68, a)) * (0.8 + 0.4 * b);
            s.metal = 0.15; high = a * 0.004 + b * 0.0008;
        }
        else if (kind < 20.5) { s.glow = float3(9.0, 0.16, 0.10) * _CauseStrobe.x + float3(0.05, 0.002, 0.002); c = float3(0.30, 0.01, 0.01); s.smooth = 0.9; }
        else if (kind < 21.5) { s.glow = float3(0.12, 0.55, 10.0) * _CauseStrobe.y + float3(0.002, 0.004, 0.06); c = float3(0.01, 0.03, 0.30); s.smooth = 0.9; }
        else if (kind < 22.5) { s.glow = c * (7.0 * lit * (0.25 + 0.75 * pow(saturate(dot(n, v)), 1.5))); c *= 0.4; s.smooth = 0.9; }
        else if (kind < 23.5) { s.glow = c * (1.5 * lit); c *= 0.5; s.smooth = 0.9; }
        else if (kind < 25.5) // vinyl: a grain, and a shine where people have sat
        {
            float a = Noise(p * 210.0), b = Fbm(p * 9.0), crack = smoothstep(0.03, 0.0, abs(Fbm(p * 24.0) - 0.5)) * smoothstep(0.55, 0.7, Fbm(p * 5.0 + 8.0));
            c *= (0.82 + 0.30 * b) * (1.0 - 0.5 * crack);
            high = a * 0.00028 * detail - crack * 0.0006;
            s.smooth *= 0.72 + 0.55 * b;
        }
        else if (kind < 26.5) // carpet
        {
            float a = Noise(p * 240.0);
            c *= (0.55 + 0.75 * a) * (0.75 + 0.45 * Fbm(p * 7.0)); high = a * 0.0022 * detail;
        }
        else if (kind < 27.5) // fur
        {
            float a = Noise(p * float3(190.0, 60.0, 190.0)), rim = pow(1.0 - saturate(dot(n, v)), 2.0);
            c *= 0.62 + 0.62 * a + 0.8 * rim; high = a * 0.0016;
            s.thin = 0.15;
        }
        else if (kind < 28.5) // paper and card
        {
            c *= 0.88 + 0.22 * Fbm(p * 28.0); high = Fbm(p * 30.0) * 0.0009; s.thin = 0.06;
        }
        else if (kind < 29.5) { s.glow = c * (2.4 * _CauseStrobe.w); c *= 0.7; } // the light in the roof
        else if (kind < 30.5) { s.glow = c * (1.5 * _CauseStrobe.z); c *= 0.3; } // the clocks
        else // bark, old posts
        {
            float grain = Noise(p * float3(38.0, 3.0, 38.0) + Noise(p * 6.0) * 1.6);
            c *= 0.52 + 0.75 * grain; high = grain * 0.007;
        }
        n = lerp(n, Bumped(n, i.world, high), saturate(1.4 - far / 16.0));

        s.color = min(c * Pick(_Tint.rgb), 0.95);
        s.normal = normalize(n);
        // What the player looks at has a warm edge.
        s.glow += _Tint.w * (float3(1.0, 0.70, 0.24) * (0.02 + 0.55 * pow(1.0 - saturate(dot(s.normal, v)), 2.0)) + s.color * 0.35);
        return s;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            float4 frag(v2f i, float face : VFACE) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                Stuff s = Matter(i, face);
                float4 air = CauseAir(i.world);
                return CauseOut(CauseLight(s, i.world, shadow) * air.a + air.rgb, 1.0);
            }
            ENDCG
        }

        // The torch and the cruiser's headlights.
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows

            float4 frag(v2f i, float face : VFACE) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(gets, i, i.world);
                if (gets < 0.002) return 0;
                Stuff s = Matter(i, face);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.world * _WorldSpaceLightPos0.w), light = _LightColor0.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                light = pow(max(light, 0.0), 2.2); // the same as Unity does when it works in linear colour
                #endif
                light *= gets;
                light /= 1.0 + max(0.0, max(light.r, max(light.g, light.b)) - 0.4); // eyes get used to what's right in front of a torch
                float4 air = CauseAir(i.world);
                // What's on screen has been bent already, and light can't be added up that way: only add what's missing.
                float3 was = CauseLight(s, i.world, 0.5) * air.a + air.rgb, more = Shone(s, normalize(_WorldSpaceCameraPos - i.world), l) * light * (air.a * lerp(0.4, 1.0, s.open));
                return float4(max(CauseOut(was + more, 0.0).rgb - CauseOut(was, 0.0).rgb, 0.0), 0.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow(appdata v)
            {
                v2s o;
                if (Leaf(v.made.x)) v.vertex = mul(unity_WorldToObject, float4(World(v.vertex, v.made.x), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
