// Everything solid in Probable Cause. What a spot is made of, its colour and how much light gets there come with the model (Art/ProbableCause/layby.py);
// which inks that takes is worked out here.
Shader "Cause/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how much it is picked out for whoever looks at it", Vector) = (1, 1, 1, 0)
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

    // What gets printed on a spot by which light.
    struct Plate { float3 normal, night, red, blue, dim, own, lamp; float glows, grit, open; };

    // The nearest of the few colours that a light can show.
    float3 Own(float3 c)
    {
        const float3 inks[9] = { CREAM, float3(0.941, 0.698, 0.478), float3(0.788, 0.463, 0.247), float3(0.478, 0.263, 0.149), float3(0.227, 0.125, 0.188), RED, BLUE, float3(0.561, 0.627, 0.353), float3(0.784, 0.643, 0.361) };
        if (Lum(c) < 0.20) return float3(0.165, 0.102, 0.188);
        float3 best = inks[0];
        float least = 9.0;
        [unroll] for (int k = 0; k < 9; k++)
        {
            float3 off = c - inks[k];
            float far = dot(off * off, float3(1.0, 1.0, 0.8));
            if (far < least) { least = far; best = inks[k]; }
        }
        return best;
    }

    // moon: 1 where that shines.
    Plate Printed(v2f i, float face, float moon)
    {
        Plate s;
        float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), lit = _Team.w;
        float3 n = normalize(i.normal) * (face < 0.0 ? -1.0 : 1.0), c = i.color.rgb * _Tint.rgb;
        bool team = kind > 12.5 && kind < 13.5, glove = kind > 31.5 && kind < 32.5, goods = kind > 32.5;
        if (team || kind > 23.5 && kind < 24.5) c *= _Team.rgb;
        if (kind > 11.5 && kind < 12.5 && Lum(c) < 0.5) { float2 q = step(0.5, frac(i.at.xz * 5.5)); c *= 0.72 + 0.28 * abs(q.x - q.y) + 0.3 * q.x * q.y; } // a blanket
        float lum = Lum(c);
        s.normal = n; s.open = i.color.a; s.grit = Grit(i.at, far); s.lamp = s.dim = float3(0, 0, 0); s.glows = 0.0;

        // Night: three flat tones, by which way it looks and how pale it is. In the car the moon doesn't matter.
        float inside = Cabin(i.world + n * 0.02), faces = max(n.y * 0.8, dot(n, _CauseMoon.xyz));
        float up = lerp(Cut(faces, 0.45, 0.0) * Cut(moon, 0.5, 0.0), Cut(n.y, 0.55, 0.0), step(0.5, inside)), pale = step(0.42, lum);
        s.night = lerp(lerp(INK, NIGHT, max(up, pale)), DUSK, up * pale);
        s.red = lum > 0.40 ? RED : RED_DARK; s.blue = lum > 0.40 ? BLUE : BLUE_DARK;
        s.own = Own(c);
        if (team)
        {
            // Always a little of the player's own.
            bool warm = _Team.r > _Team.b;
            s.night = lerp(warm ? float3(0.290, 0.060, 0.125) : float3(0.075, 0.145, 0.390), warm ? RED_DARK : float3(0.120, 0.235, 0.610), Cut(n.y, 0.12, 0.0));
        }
        else if (glove || kind < 0.5 && lum > 0.25)
        {
            // Hands can always be seen, and so can the bridge. That gets darker further off, in steps.
            up = glove || inside > 0.5 ? Cut(n.y, 0.12, 0.0) : Cut(faces, 0.10, 0.0) * Cut(moon, 0.5, 0.0);
            s.night = lerp(PALE_DARK, PALE, up);
            if (!glove && inside < 0.5) s.night = lerp(s.night, SKY_LOW, 0.42 * step(62.0, far) + 0.38 * step(130.0, far));
            s.red = glove ? RED_PALE : s.red; s.blue = glove ? BLUE_PALE : s.blue;
        }
        else if (kind > 8.5 && kind < 9.5) s.night = lerp(float3(0.170, 0.196, 0.420), float3(0.290, 0.333, 0.620), Cut(max(faces, n.y), 0.20, 0.0)); // faces a little less well
        else if (goods)
        {
            // The only thing that is this yellow.
            bool letters = lum < 0.20, stamp = c.r > 0.5 && c.b < 0.2;
            s.own = letters ? INK : stamp ? float3(0.627, 0.165, 0.141) : lum > 0.68 ? float3(1.0, 0.890, 0.560) : lum > 0.40 ? YELLOW : float3(0.851, 0.541, 0.071);
            s.night = letters || stamp ? INK : s.own * float3(0.50, 0.44, 0.62);
            s.dim = letters || stamp ? INK : s.own * float3(0.80, 0.70, 0.70);
            s.red = s.blue = s.dim; // whatever lights it
        }
        if (!goods) s.dim = s.own * (glove ? float3(0.90, 0.74, 0.66) : float3(0.62, 0.50, 0.58));

        if (kind > 3.5 && kind < 4.5 && i.world.y < -4.0)
        {
            // The river: a strip of sky, with the moon in pieces on it.
            float3 r = reflect(normalize(i.world - _WorldSpaceCameraPos), normalize(n + float3(0.0, 0.0, 0.16 * (Noise(float3(i.world.x * 0.5, _CauseMoon.w * 0.5, i.world.z * 2.2)) - 0.5))));
            float wave = Noise(float3(i.world.x * 0.22 + _CauseMoon.w * 0.12, 1.0, i.world.z * 1.3));
            s.glows = 1.0;
            s.lamp = lerp(wave > 0.66 ? SKY_LOW : SKY, CREAM, Cut(dot(normalize(float3(r.x, r.y * 0.5, r.z)), normalize(float3(MOON_AT.x, MOON_AT.y * 0.5, MOON_AT.z))), 0.985, 0.0));
        }

        // What shines by itself.
        float most = max(c.r, max(c.g, c.b));
        if (kind > 5.5 && kind < 6.5 || kind > 21.5 && kind < 22.5) { s.glows = 1.0; s.lamp = most > 0.5 && lit > 0.1 ? CREAM : INK; }
        else if (kind > 28.5 && kind < 29.5) { s.glows = 1.0; s.lamp = _CauseStrobe.w > 0.05 ? CREAM : PALE_DARK; }
        else if (kind > 29.5 && kind < 30.5) { s.glows = 1.0; s.lamp = most > 0.5 && _CauseStrobe.z > 0.1 ? CREAM : INK; }
        else if (kind > 19.5 && kind < 20.5) { s.glows = 1.0; s.lamp = _CauseStrobe.x > 0.75 ? CREAM : _CauseStrobe.x > 0.25 ? RED_PALE : RED_DARK; }
        else if (kind > 20.5 && kind < 21.5) { s.glows = 1.0; s.lamp = _CauseStrobe.y > 0.75 ? CREAM : _CauseStrobe.y > 0.25 ? BLUE_PALE : BLUE_DARK; }
        else if (kind > 22.5 && kind < 23.5) { s.glows = 1.0; s.lamp = lit > 0.1 ? RED : RED_DARK; }
        return s;
    }

    // What is picked out for a player: its own colour in any light, and yellow hatching that breathes.
    float3 Picked(Plate s, float3 c, float2 pos)
    {
        if (_Tint.w < 0.02) return c;
        float line_ = abs(frac((pos.x + pos.y) / max(_ScreenParams.y, 1.0) * 46.0) - 0.5) * 2.0;
        return lerp(s.own, YELLOW, saturate((0.62 * min(_Tint.w, 1.0) - line_) * _ScreenParams.y / 92.0 + 0.5));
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
                Plate s = Printed(i, face, shadow);
                float3 light = CauseLamps(i.world, s.normal, s.open);
                float3 c = lerp(s.night, s.red, Cut(light.x, COLOURED, s.grit));
                c = lerp(c, s.blue, Cut(light.y, COLOURED, s.grit));
                c = lerp(c, s.dim, Cut(light.z, SEEN, s.grit));
                c = lerp(c, s.own, Cut(light.z, BRIGHT, s.grit));
                return CauseOut(Picked(s, lerp(c, s.lamp, s.glows), i.pos.xy), 1.0);
            }
            ENDCG
        }

        // The torch and the cruiser's headlights.
        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend SrcAlpha OneMinusSrcAlpha // light doesn't add up here: it prints over what was there
            ZWrite Off
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd_fullshadows

            float4 frag(v2f i, float face : VFACE) : SV_Target
            {
                float shadow = UNITY_SHADOW_ATTENUATION(i, i.world);
                float3 off = _WorldSpaceLightPos0.xyz - _CauseSpot[0].xyz;
                int which = dot(off, off) < 1e-3 ? 0 : 1;
                Plate s = Printed(i, face, 0.0);
                float lamps = CauseLamps(i.world, s.normal, s.open).z, mine = CauseBeam(which, i.world, s.normal, s.open), light = lamps + mine * shadow;
                float seen = Cut(light, SEEN, s.grit), bright = Cut(light, BRIGHT, s.grit);
                // Whichever of the two comes last must not make it darker.
                float other = Cut(lamps + CauseBeam(1 - which, i.world, s.normal, s.open), BRIGHT, s.grit);
                seen *= (1.0 - other * (1.0 - bright)) * (1.0 - s.glows) * step(0.001, mine) * step(_Tint.w, 0.02);
                clip(seen - 0.004);
                return CauseOut(lerp(s.dim, s.own, bright), seen);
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
