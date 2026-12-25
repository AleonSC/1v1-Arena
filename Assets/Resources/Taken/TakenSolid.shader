// Everything solid in Taken, from the ground to the corn and the ship. What a spot is made of, how much it shines and how much light
// gets there come with the model (Art/Taken/yard.py); the grain of wood, straw, hide and dirt is worked out here.
Shader "Taken/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how warm it is", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, and in w how bright its lamps are", Vector) = (1, 1, 1, 1)
        _More ("The lens of the beam, which cow it is, added light", Vector) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Taken.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float4 _Tint, _Team, _More;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };

    // Where a corner of the model ends up. Only leaves move by themselves.
    float3 World(float4 vertex, float kind)
    {
        float3 p = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
        return kind > 11.5 && kind < 12.5 ? Swayed(p) : p;
    }

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float4 uv : TEXCOORD2;      // uv in metres (checked cloth), what it is made of, how much it shines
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

    // 1 or 0 by turns, every `wide` metres, without crawling far away.
    float Stripe(float x, float wide)
    {
        float w = max(fwidth(x) / wide, 1e-4), t = abs(frac(x / (2.0 * wide)) * 2.0 - 1.0);
        return lerp(saturate((t - 0.5) / w + 0.5), 0.5, saturate(w * 1.5 - 0.5));
    }

    Stuff Matter(v2f i)
    {
        float3 n = normalize(i.normal), p = i.at, c = Pick(i.color.rgb), v = normalize(_WorldSpaceCameraPos - i.world);
        float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), detail = saturate(1.3 - far / 18.0), high = 0.0;
        float2 cloth = float2(Stripe(i.uv.x, 0.026), Stripe(i.uv.y, 0.026)); // up here, since inside an `if` it couldn't tell how far away it is
        Stuff s;
        s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0; s.heat = _Tint.w;

        if (kind < 0.5) // plastic, leather, anything plain
        {
            float w = Fbm(p * 23.0);
            s.smooth *= 0.6 + 0.7 * w;
            c *= 0.86 + 0.26 * w;
        }
        else if (kind < 1.5) // iron
        {
            float w = Fbm(p * 14.0), rust = smoothstep(0.58, 0.74, w + (1.0 - s.open) * 0.12);
            s.metal = 0.75 * (1.0 - rust);
            s.smooth *= lerp(0.75 + 0.5 * Noise(p * 40.0), 0.25, rust);
            c = lerp(c, float3(0.17, 0.066, 0.026), rust * 0.75);
        }
        else if (kind < 2.5) // paint that has seen some weather
        {
            float a = Fbm(p * 5.0), fine = Noise(p * float3(47.0, 140.0, 47.0)), flake = Noise(p * float3(19.0, 58.0, 19.0)) * 0.5 + fine * 0.3; // it comes off along the grain
            float chip = smoothstep(0.80, 0.83, flake + smoothstep(0.42, 0.75, Fbm(p * 1.7 + 2.0)) * 0.42);
            c = lerp(c * (0.80 + 0.36 * a), float3(0.10, 0.060, 0.040) * (0.7 + 0.7 * fine), chip * 0.75);
            s.smooth *= (0.6 + 0.7 * a) * (1.0 - chip * 0.8);
            high = -chip * 0.0006;
        }
        else if (kind < 3.5) // wood: the grain runs down walls and along floors
        {
            float flat_ = step(0.65, abs(n.y));
            float3 run = lerp(float3(55.0, 3.2, 55.0), float3(3.2, 55.0, 55.0), flat_);
            float grain = Noise(p * run + Noise(p * 7.0) * 1.6), ring = Noise(p * run * 0.3 + 4.0), rot = Fbm(p * 2.2 + 9.0);
            c *= (0.60 + 0.44 * grain + 0.36 * ring) * (0.82 + 0.34 * rot);
            high = grain * 0.0016 + ring * 0.0012;
        }
        else if (kind < 4.5) // straw, lying every way
        {
            float3 q = p + (Noise(p * 6.0) - 0.5) * 0.10;
            float a = Noise(float3(q.x * 14.0 + q.y * 60.0, q.y * 110.0 - q.x * 40.0, q.z * 110.0)), b = Noise(float3(q.x * 110.0, q.y * 22.0 + q.z * 55.0, q.z * 26.0 - q.y * 60.0));
            float straw = max(a, b), deep = Noise(p * 9.0);
            c *= 0.30 + 1.05 * straw * straw + 0.35 * deep;
            high = straw * 0.007 * detail + deep * 0.010;
            s.thin = 0.10;
        }
        else if (kind < 5.5) // cloth
        {
            float3 q = p * 480.0;
            float weave = sin(q.x + q.z) * sin(q.y + q.z * 0.7);
            c *= (0.84 + 0.30 * Fbm(p * 8.0)) * (1.0 + 0.14 * weave * detail);
            high = weave * 0.0003 * detail;
            s.thin = 0.06;
        }
        else if (kind < 6.5) // skin, theirs or the other kind
        {
            float a = Fbm(p * 21.0), pore = Noise(p * 260.0);
            c *= 0.86 + 0.26 * a;
            high = (a * 0.0012 + pore * 0.00025 * detail);
            s.smooth *= 0.75 + 0.45 * a;
            s.thin = 0.18;
        }
        else if (kind < 7.5) // a cow: no two have the same patches
        {
            float3 q = p * 1.55 + _More.y * float3(7.3, 3.1, 5.7);
            float patch_ = smoothstep(0.485, 0.515, Noise(q) * 0.72 + Noise(q * 2.1 + 5.0) * 0.28), hair = Noise(p * float3(70.0, 70.0, 26.0));
            c *= lerp(1.0, 0.055, patch_) * (0.80 + 0.32 * hair);
            high = hair * 0.0012 * detail;
            s.smooth *= 0.6 + 0.6 * patch_;
        }
        else if (kind < 8.5) // window glass
        {
            float dirt = smoothstep(0.42, 0.72, Fbm(p * 6.0));
            c *= 0.35 + 0.8 * dirt;
            s.smooth *= 1.0 - 0.25 * dirt;
        }
        else if (kind < 9.5) // lamps
        {
            float3 q = i.color.rgb;
            if (q.r > 0.9 && q.g < 0.1 && q.b > 0.9) s.glow = Pick(_Team.rgb) * (2.6 * _Team.w);       // the player's own colour
            else if (q.r < 0.1 && q.g > 0.9 && q.b > 0.9) s.glow = lerp(Pick(_Team.rgb), float3(1, 1, 1), 0.35) * (0.30 + 5.0 * _More.x); // the lens of the beam
            else if (max(q.r, max(q.g, q.b)) < 0.02) // the television
            {
                float t = floor(_TakenMoon.w * 24.0), snow = Hash(float3(floor(p.xy * 170.0), t)), bar = 0.6 + 0.4 * sin(p.y * 26.0 - _TakenMoon.w * 5.0);
                s.glow = float3(0.55, 0.75, 1.0) * ((0.25 + 1.6 * snow * bar) * _TakenSky.y);
                c = float3(0.012, 0.014, 0.014); s.smooth = 0.85;
            }
            else s.glow = c * 4.2;
            if (dot(s.glow, 1.0) > 0.5) { c *= 0.2; s.heat = max(s.heat, 0.55); }
        }
        else if (kind < 10.5) // stone
        {
            float a = Fbm(p * 3.1), b = Noise(p * 38.0), moss = smoothstep(0.55, 0.75, Fbm(p * 2.3 + 3.0)) * saturate(n.y + 0.4);
            c *= (0.70 + 0.44 * a) * (0.85 + 0.3 * b);
            c = lerp(c, float3(0.045, 0.062, 0.022), moss * 0.6);
            high = b * 0.0016 + a * 0.004;
        }
        else if (kind < 11.5) // the ground: grass where it's painted green, dirt where it isn't
        {
            float3 q = i.world;
            float green = saturate((c.g / max(c.r, 1e-3) - 0.86) * 4.0), a = Fbm(q * 1.3), b = Fbm(q * 7.0), fine = Noise(q * float3(46.0, 9.0, 46.0));
            float blades = Noise(float3(q.x * 38.0 + b * 5.0, 0.0, q.z * 11.0)) * Noise(float3(q.x * 12.0, 3.0, q.z * 41.0 + a * 6.0));
            float3 lawn = c * (0.50 + 0.55 * a + 1.5 * blades * detail + 0.35 * (1.0 - detail));
            float pebble = smoothstep(0.76, 0.84, Noise(q * float3(17.0, 9.0, 17.0))) * detail;
            float3 dirt = c * (0.62 + 0.55 * a) * (0.74 + 0.48 * b) * (0.90 + 0.2 * fine);
            dirt = lerp(dirt, float3(0.17, 0.155, 0.135) * (0.7 + 0.6 * a), pebble * 0.6);
            c = lerp(dirt, lawn, green);
            high = lerp(b * 0.022 + pebble * 0.010 + fine * 0.002, b * 0.020 + blades * 0.05 * detail, green);
            s.smooth *= 1.0 + pebble;
        }
        else if (kind < 12.5) // leaves
        {
            float a = Noise(i.world * float3(1.3, 0.8, 1.3)), vein = Noise(i.world * 24.0);
            c *= (0.72 + 0.50 * a) * (0.86 + 0.28 * vein);
            s.thin = 0.55;
            // None of it right in front of an eye.
            float grain = Hash(float3(floor(i.pos.xy), 1.0));
            clip(saturate((far - 0.30) * 3.0) - grain * 0.98);
        }
        else if (kind < 13.5) // rust
        {
            float a = Fbm(p * 7.0), b = Noise(p * 61.0);
            c *= lerp(float3(0.72, 0.66, 0.62), float3(1.35, 1.12, 0.95), smoothstep(0.32, 0.68, a)) * (0.8 + 0.4 * b);
            s.metal = 0.15;
            high = a * 0.004 + b * 0.0008;
        }
        else if (kind < 14.5) // sheets of tin: runs of rust from the top down
        {
            float run = Fbm(float3(p.x * 9.0, p.y * 0.8, p.z * 9.0)), spot = Fbm(p * 11.0), rust = smoothstep(0.55, 0.72, run * 0.7 + spot * 0.4);
            s.metal = 0.7 * (1.0 - rust);
            s.smooth *= 1.0 - 0.75 * rust;
            c = lerp(c * (0.8 + 0.4 * spot), float3(0.20, 0.078, 0.030) * (0.7 + 0.6 * spot), rust * 0.85);
        }
        else if (kind < 15.5) // not from here: metal without a seam, that swallows and shifts what falls on it
        {
            float a = Fbm(p * 1.9), fine = Noise(p * float3(210.0, 210.0, 210.0));
            float edge = 1.0 - saturate(dot(n, v));
            s.metal = 0.86;
            s.smooth *= 0.86 + 0.16 * a + 0.04 * fine;
            c *= lerp(float3(1.0, 1.0, 1.0), 0.5 + 0.5 * cos(6.283 * (edge * 0.9 + a * 0.5) + float3(0.0, 2.1, 4.2)), 0.22 * edge) * (0.85 + 0.25 * a);
        }
        else // cloth in the player's colour, checked or not
        {
            float weave = Noise(p * 190.0), a = Fbm(p * 8.0);
            c *= Pick(_Team.rgb) * (0.84 + 0.30 * a) * (0.88 + 0.24 * weave * detail + 0.12 * (1.0 - detail));
            if (kind > 16.5) c *= lerp(1.0, 0.16, (cloth.x + cloth.y) * 0.5);
            high = weave * 0.0004 * detail;
            s.thin = 0.06;
        }
        n = lerp(n, Bumped(n, i.world, high), saturate(1.4 - far / 30.0));

        s.color = min(c * Pick(_Tint.rgb), 0.95);
        s.normal = normalize(n);
        float rim = pow(1.0 - saturate(dot(s.normal, v)), 2.0);
        s.glow += _More.z * (float3(1.0, 0.72, 0.25) * (0.05 + 0.5 * rim) + s.color * 0.4) + _More.w * lerp(Pick(_Team.rgb), float3(1, 1, 1), 0.3) * (0.15 + 1.6 * rim);
        return s;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            float4 frag(v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                Stuff s = Matter(i);
                float4 air = TakenAir(i.world);
                return TakenOut(TakenSeen(TakenLight(s, i.world, shadow) * air.a + air.rgb, s, i.world), 1.0);
            }
            ENDCG
        }

        // The beam and the torch.
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows

            float4 frag(v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(gets, i, i.world);
                if (gets < 0.002 || _TakenEyes.y > 0.999) return 0;
                Stuff s = Matter(i);
                float3 l = normalize(_WorldSpaceLightPos0.xyz - i.world * _WorldSpaceLightPos0.w), light = _LightColor0.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                light = pow(max(light, 0.0), 2.2); // the same as Unity does when it works in linear colour
                #endif
                light *= gets;
                light /= 1.0 + max(0.0, max(light.r, max(light.g, light.b)) - 0.4); // eyes get used to what's right in front of a torch
                float4 air = TakenAir(i.world);
                // What's on screen has been bent already, and light can't be added up that way: only add what's missing.
                float3 was = TakenLight(s, i.world, 0.5) * air.a + air.rgb, more = Shone(s, normalize(_WorldSpaceCameraPos - i.world), l) * light * (air.a * lerp(0.4, 1.0, s.open) * (1.0 - _TakenEyes.y));
                return float4(max(TakenOut(was + more, 0.0).rgb - TakenOut(was, 0.0).rgb, 0.0), 0.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow(appdata v)
            {
                v2s o;
                if (v.made.x > 11.5 && v.made.x < 12.5) v.vertex = mul(unity_WorldToObject, float4(World(v.vertex, v.made.x), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
