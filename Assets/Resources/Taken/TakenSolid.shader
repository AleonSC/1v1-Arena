// Everything solid in Taken, from the ground to the corn and the ship. What a spot is made of, how much it shines and how much light
// gets there come with the model (Art/Taken/yard.py); how light, shade and the strokes of the pen fall on it is worked out here.
Shader "Taken/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how warm it is", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, and in w how bright its lamps are", Vector) = (1, 1, 1, 1)
        _More ("The lens of the beam, which cow it is, picked out warm or in the player's colour", Vector) = (0, 0, 0, 0)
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
        o.at = float3(v.vertex.x, v.vertex.z, -v.vertex.y) * length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))); // the files have z up
        o.uv = float4(v.uv, v.made);
        o.color = v.color;
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
        return o;
    }

    // 1 or 0 by turns, every `wide` metres, without crawling far away.
    float Stripe(float x, float wide)
    {
        float w = max(fwidth(x) / wide, 1e-4), t = abs(frac(x / (2.0 * wide)) * 2.0 - 1.0);
        return lerp(saturate((t - 0.5) / w + 0.5), 0.5, saturate(w * 1.5 - 0.5));
    }

    // Short dashes of a pen, here and there: `size` is one's length and width in metres, `some` how many of the places have one.
    float Dashes(float2 q, float2 size, float some)
    {
        q /= size * 2.0; float row = floor(q.y); q.x += Hash(float3(row, 3.0, 7.0)) * 7.0;
        float2 cell = floor(q), f = q - cell - 0.5; float luck = Hash(float3(cell, 5.0)), w = max(max(fwidth(q.x) * size.x / size.y, fwidth(q.y)), 1e-4);
        f.y += (luck - 0.5) * 0.5 + f.x * f.x * (luck - 0.5) * 1.5;
        float d = 0.17 * saturate(1.0 - f.x * f.x * 5.0) - abs(f.y);
        return saturate(d / w + 0.5) * step(luck, some) * step(0.001, 1.0 - abs(f.x) * 2.2) * saturate(1.6 - w * 5.0);
    }

    Stuff Matter(v2f i)
    {
        float3 n = normalize(i.normal), p = i.at, c = i.color.rgb, v = normalize(_WorldSpaceCameraPos - i.world);
        float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), pen = 0.0;
        float2 cloth = float2(Stripe(i.uv.x, 0.026), Stripe(i.uv.y, 0.026)); // up here, since inside an `if` it couldn't tell how far away it is
        // So must these be: the patches on a cow, and where grass ends and dirt begins.
        float3 q = p * 1.55 + _More.y * float3(7.3, 3.1, 5.7), w = i.world;
        float patches = Crisp(Noise(q) * 0.72 + Noise(q * 2.1 + 5.0) * 0.28, 0.5);
        float green = Crisp(i.color.r + 0.34 * (Noise(w * float3(1.1, 0.0, 1.1)) - 0.5) + 0.16 * (Noise(w * float3(4.3, 0.0, 4.3)) - 0.5), 0.42), light = Crisp(Noise(w * float3(0.23, 0.0, 0.23) + 5.0) + 0.25 * Noise(w * float3(1.9, 0.0, 1.9)), 0.72);
        // Where wood, straw and grass have their strokes: along walls and floors, whichever way those lie.
        float3 side = abs(n);
        float2 on = side.y > 0.65 ? p.zx : float2(p.y, side.x > side.z ? p.z : p.x), over = i.world.xz;
        float grain = Dashes(on, float2(0.26, 0.022), 0.17), straws = Dashes(float2(on.x + on.y * 0.7, on.y - on.x * 0.5), float2(0.075, 0.015), 0.34), other = Dashes(float2(on.x - on.y * 0.9, on.y + on.x * 0.8), float2(0.065, 0.015), 0.26);
        float blades = Dashes(over.yx, float2(0.11, 0.034), 0.11), crumbs = Dashes(over, float2(0.07, 0.034), 0.05), rivets = Dashes(on, float2(0.03, 0.02), 0.012);
        Stuff s;
        s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.glows = 0.0; s.thin = 0.0; s.heat = _Tint.w; s.cover = 0.85;

        if (kind < 0.5) s.cover = 0.9; // plastic, leather, anything plain
        else if (kind < 1.5) { s.metal = 0.8; s.cover = 0.85; } // iron
        else if (kind < 2.5) pen = grain * 0.7 * step(0.0, n.y * -20.0 + 19.0); // paint
        else if (kind < 3.5) pen = grain; // wood
        else if (kind < 4.5) { pen = max(straws, other); s.thin = 0.1; } // straw
        else if (kind < 5.5) s.thin = 0.05; // cloth
        else if (kind < 6.5) s.thin = 0.15; // skin, theirs or the other kind
        else if (kind < 7.5) c = lerp(c, Ink(3, 3, 2), patches); // a cow: no two have the same patches
        else if (kind < 8.5) { s.metal = 0.5; s.smooth = 1.0; } // window glass, eyes
        else if (kind < 9.5) // lamps
        {
            float3 look = i.color.rgb;
            s.glows = 1.0;
            if (look.r > 0.9 && look.g < 0.1 && look.b > 0.9) s.glow = lerp(Shade(_Team.rgb), lerp(Hue(_Team.rgb * _Team.rgb), 1.0, 0.35), saturate(_Team.w * 1.4 - 0.2)); // the player's own colour
            else if (look.r < 0.1 && look.g > 0.9 && look.b > 0.9) s.glow = lerp(lerp(Hue(_Team.rgb * _Team.rgb), 0.0, 0.3), 1.0, saturate(_More.x)); // the lens of the beam
            else if (max(look.r, max(look.g, look.b)) < 0.02) // the television
            {
                float t = floor(_TakenMoon.w * 12.0), snow = Hash(float3(floor(p.xy * 60.0), t));
                s.glow = lerp(Ink(4, 4, 3), snow > 0.55 ? Ink(0, 0, 0) : Ink(2, 0, 0), step(0.5, _TakenSky.y));
            }
            else s.glow = lerp(Ink(0, 1, 3), Ink(0, 0, 1), 0.5 * step(0.9, look.r) + 0.5 * step(0.8, look.g));
            s.heat = max(s.heat, 0.55);
        }
        else if (kind < 10.5) pen = rivets; // stone
        else if (kind < 11.5) // the ground: grass where it's painted green, dirt where it isn't
        {
            c = lerp(lerp(Ink(0, 1, 2), Ink(0, 2, 2), light), lerp(Ink(3, 0, 4), Ink(2, 0, 3), light), green);
            pen = lerp(crumbs, blades, green); s.cover = 0.55; s.open = lerp(s.open, 1.0, 0.5);
        }
        else if (kind < 12.5) // leaves
        {
            s.thin = 0.5; s.cover = 0.75;
            // None of it right in front of an eye.
            clip(saturate((far - 0.30) * 3.0) - Hash(float3(floor(i.pos.xy), 1.0)) * 0.98);
        }
        else if (kind < 13.5) pen = rivets; // rust
        else if (kind < 14.5) s.metal = 0.6; // sheets of tin
        else if (kind < 15.5) { s.metal = 1.0; s.cover = 0.75; } // not from here: metal without a seam
        else // cloth in the player's colour, checked or not
        {
            float3 own = Hue(_Team.rgb * _Team.rgb);
            c = kind > 16.5 ? lerp(Ink(0, 0, 0), own, (cloth.x + cloth.y) * 0.5) : own;
            s.thin = 0.05;
        }

        s.normal = n;
        s.color = lerp(c, Shade(Shade(c)), pen * saturate(1.6 - far / 11.0)); // pen strokes only where there's room for them
        // What the lines go by: far off only outlines count, and leaves have hardly any.
        float facing = dot(n, float3(0.42, 0.71, 0.56)) * 0.5 + 0.5, made = frac(dot(floor(i.color.rgb * 4.0 + 0.5), float3(0.37, 0.61, 0.83)) + kind * 0.29);
        s.key = kind > 10.5 && kind < 12.5 ? (kind < 11.5 ? 0.12 : 0.07) : 0.22 + 0.42 * lerp(0.5, facing, saturate(1.5 - far / 20.0)) + 0.32 * made;
        return s;
    }

    // Something shining: a hard white shape where the light mirrors, and on real metal the sky over the horizon.
    float3 Shiny(float3 c, Stuff s, float3 p, float3 l, float gets)
    {
        float3 v = normalize(_WorldSpaceCameraPos - p), h = normalize(v + l), r = reflect(-v, s.normal);
        float spot = pow(saturate(dot(s.normal, h)), lerp(6.0, 90.0, s.smooth * s.smooth));
        c = lerp(c, lerp(c, 1.0, 0.8), Crisp(spot * gets, 0.42) * step(0.3, s.smooth));
        return c;
    }

    // What it's printed in, by all but the beam and the torch.
    float3 Printed(Stuff s, float3 p, float3 at, float shadow)
    {
        Light l = TakenLight(s, p, shadow);
        float rag = 0.07 * (Noise(at * 9.0) - 0.5) + 0.05 * (Noise(at * 2.3) - 0.5);
        float3 v = normalize(_WorldSpaceCameraPos - p), shade = Shade(s.color), c = lerp(shade, s.color, Crisp(l.moon + rag, 0.30));
        if (_TakenMoonLook.w > 0.5) c = lerp(shade, Lit(s.color, float3(1.0, 0.78, 0.30)), Crisp(l.moon + rag, 0.30));
        if (s.metal > 0.9)
        {
            // Chrome, as anybody draws it: the sky above, a black line, the ground below.
            float3 r = reflect(-v, s.normal); float y = r.y + 0.10 * (Noise(at * 1.3) - 0.5) + 0.03 * sin(atan2(r.x, r.z) * 9.0);
            c = lerp(c, s.color, Crisp(y, 0.32)); c = lerp(c, lerp(s.color, 1.0, 0.7), Crisp(y, 0.62) * Crisp(-y, -0.80));
            c = lerp(c, Shade(shade), Crisp(-abs(y + 0.02), -0.07));
        }
        float3 deep = Shade(shade), ink = 0.0;
        float dark = TakenDark(s, l, at);
        // First strokes, then all black.
        float run = dot(at, float3(0.55, 0.62, 0.56));
        c = lerp(c, ink, Strokes(run + 0.03 * Noise(at * 5.0), saturate((dark - 0.50) * 2.6) * 0.85, 8.5));
        c = lerp(c, ink, Crisp(dark + rag, 0.86));
        // Lamps
        float warm = l.lamp + rag;
        c = lerp(c, Lit(s.color, l.hue), Crisp(warm, 0.36)); c = lerp(c, Lit(lerp(s.color, 1.0, 0.25), lerp(l.hue, float3(1.0, 1.0, 0.55), 0.55)), Crisp(warm, 0.92));
        float3 ship = Hue(_TakenShipLook.rgb * _TakenShipLook.rgb);
        c = lerp(c, Lit(s.color, lerp(ship, 1.0, 0.2)), Crisp(l.ship + rag, 0.44));
        c = lerp(c, Lit(lerp(s.color, 1.0, 0.4), lerp(Hue(_TakenFlashLook.rgb * _TakenFlashLook.rgb), 1.0, 0.4)), Crisp(l.flash + rag, 0.40));
        c = Shiny(c, s, p, _TakenMoon.xyz, shadow * _TakenMoonLook.x * step(0.5, s.open));
        return lerp(c, s.glow, s.glows);
    }

    // Picked out, for whoever could get their hands on it: warm, or in their own colour.
    float3 Picked(float3 c, Stuff s, float3 p)
    {
        float rim = 1.0 - saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - p))), much = _More.z + _More.w;
        if (much < 0.01) return c;
        float3 hue = lerp(Ink(0, 0, 3), lerp(Hue(_Team.rgb * _Team.rgb), 1.0, 0.35), step(_More.z, _More.w));
        c = lerp(c, hue, 0.35 + 0.35 * saturate(much * 3.0));
        return lerp(c, lerp(hue, 1.0, 0.6), Crisp(rim, 0.62));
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
                return TakenOut(TakenSeen(TakenFar(Picked(Printed(s, i.world, i.at, shadow), s, i.world), i.world), s, i.world), s.key);
            }
            ENDCG
        }

        // The beam and the torch. Where one of them gets to, it's printed over: nothing is added up.
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows

            float4 frag(v2f i) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(gets, i, i.world);
                Stuff s = Matter(i);
                float3 to = _WorldSpaceLightPos0.xyz - i.world * _WorldSpaceLightPos0.w, l = normalize(to), light = _LightColor0.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                light = pow(max(light, 0.0), 2.2); // the same as Unity does when it works in linear colour
                #endif
                float strong = max(light.r, max(light.g, light.b)), nl = dot(s.normal, l), much = sqrt(max(gets, 0.0) * strong) * (saturate(nl) * 0.75 + 0.25 * step(0.0, nl) + s.thin * saturate(-nl)) * lerp(0.6, 1.0, s.open);
                much += 0.05 * (Noise(i.at * 9.0) - 0.5) + 0.04 * (Noise(i.at * 2.3) - 0.5);
                float3 hue = Hue(light), pale = lerp(s.color, 1.0, 0.18);
                // Nearly white light shows things as they are, coloured light in its own colour.
                float own = saturate((1.0 - min(hue.r, min(hue.g, hue.b))) * 2.2 - 0.8);
                float3 c = lerp(pale, Lit(s.color, hue), own), more = lerp(lerp(pale, 1.0, 0.35), Lit(lerp(s.color, 1.0, 0.5), lerp(hue, 1.0, 0.45)), own);
                float on = Crisp(much, 0.24); c = lerp(c, more, Crisp(much, 1.05));
                c = Shiny(c, s, i.world, l, saturate(much * 2.0));
                c = lerp(c, 0.0, Strokes(dot(i.at, float3(0.55, 0.62, 0.56)), saturate(0.62 - s.open) * 1.4, 8.5));
                c = TakenSeen(TakenFar(Picked(c, s, i.world), i.world), s, i.world);
                return TakenOut(c, on * (1.0 - s.glows) * (1.0 - step(0.5, _TakenEyes.y)));
            }
            ENDCG
        }

        // Its depth, for shadows and for the lines round everything.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; float near : TEXCOORD1; };

            v2s vertShadow(appdata v)
            {
                v2s o;
                bool leaf = v.made.x > 11.5 && v.made.x < 12.5;
                float3 world = World(v.vertex, v.made.x);
                if (leaf) v.vertex = mul(unity_WorldToObject, float4(world, 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.near = leaf ? saturate((length(_WorldSpaceCameraPos - world) - 0.30) * 3.0) : 1.0;
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target
            {
                clip(i.near - 0.5); // leaves right in front of an eye aren't there
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
