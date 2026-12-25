// Everything solid in the garden, from the ground to the owner and the mice. What a spot is made of, how much it shines and how much
// light gets there come with the model (KINDS in Art/Cats/bench.py); the grain of wood, stone and cloth is worked out here.
Shader "Cats/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how much it blows about", Vector) = (1, 1, 1, 0)
        _Team ("What white takes the colour of, and in w how much it glows", Vector) = (1, 1, 1, 0)
        _Eye ("Cats' eyes: their colour, and in w how wide the pupils are", Vector) = (0.8, 0.6, 0.1, 0.4)
        _Look ("Cats' eyes: how far shut from above and below, the colour of the lids", Vector) = (0, 0.3, 0.2, 0.15)
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Cats.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float4 _Tint, _Team, _Eye, _Look;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };

    float3 World(float4 vertex, float2 uv, float kind)
    {
        float3 p = mul(unity_ObjectToWorld, float4(vertex.xyz, 1.0)).xyz;
        if (kind > 11.5 && kind < 12.5) // leaves move with the wind, and out of the way
        {
            float high = saturate(p.y / 1.2);
            float2 w = Wind(p.xz) * (0.012 + 0.020 * high) * high;
            p.xz += w;
            p.y += sin(_CatsSun.w * 3.1 + p.x * 7.0 + p.z * 5.0) * 0.004 * high;
            if (p.y < 1.4) { float3 push = Pushed(p.xz) * (high * 0.10); p += float3(push.x, -push.y * 0.4, push.z); }
        }
        if (_Tint.w > 0.0 && uv.x > 0.0) // the washing: uv.x is how far below the line it hangs
        {
            float2 w = Wind(p.xz * 0.7);
            float k = uv.x * _Tint.w;
            p.z += (w.x * 0.30 + sin(_CatsSun.w * 3.7 + p.x * 3.0 - uv.x * 4.0) * 0.07 * w.x) * k;
            p.y += (1.0 - cos(w.x * 0.35)) * k;
        }
        return p;
    }

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float4 uv : TEXCOORD2;      // uv, what it is made of, how much it shines
        float3 at : TEXCOORD3;      // in the thing's own metres, y up, so that its grain goes along with it
        float4 color : COLOR;
        UNITY_SHADOW_COORDS(4)
    };

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.world = World(v.vertex, v.uv, v.made.x);
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
        o.at = float3(v.vertex.x, v.vertex.z, -v.vertex.y) * length(unity_ObjectToWorld._m00_m10_m20); // the files have z up
        o.uv = float4(v.uv, v.made);
        o.color = v.color;
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
        return o;
    }

    Stuff Matter(v2f i, float side)
    {
        float3 n = normalize(i.normal), p = i.at, c = Pick(i.color.rgb), v = normalize(_WorldSpaceCameraPos - i.world);
        float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), detail = saturate(1.25 - far / 9.0), high = 0.0;
        float2 cloth = float2(Stripe(p.x + 0.4 * p.y, 0.045), Stripe(p.z, 0.045)); // up here, since inside an `if` it couldn't tell how far away it is
        Stuff s;
        s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0; s.fuzz = 0.0;
        if (side < 0.0 && kind != 12.0 && kind != 15.0) n = -n; // leaves and wings look the same from behind

        if (kind < 0.5) // plastic, leather, anything plain
        {
            float w = Fbm(p * 23.0);
            s.smooth *= 0.75 + 0.45 * w;
            c *= 0.92 + 0.16 * w;
        }
        else if (kind < 1.5) // metal
        {
            float w = Fbm(p * 14.0);
            s.metal = 0.75;
            s.smooth *= 0.75 + 0.5 * Noise(p * 40.0);
            c = lerp(c, float3(0.17, 0.066, 0.026), smoothstep(0.62, 0.78, w + (1.0 - s.open) * 0.12) * 0.6);
        }
        else if (kind < 2.5) // paint that has seen some weather
        {
            float a = Fbm(p * 4.0), fine = Noise(p * float3(47.0, 140.0, 47.0)), low = exp(-max(p.y - 0.25, 0.0) * 3.0);
            c *= 0.88 + 0.22 * a;
            c = lerp(c, c * float3(0.62, 0.60, 0.42), low * smoothstep(0.35, 0.7, a) * 0.6); // green near the ground
            s.smooth *= 0.7 + 0.5 * a;
            high = fine * 0.0003 * detail;
        }
        else if (kind < 3.5) // wood: the grain runs down walls and along floors
        {
            float flat_ = step(0.65, abs(n.y));
            float3 run = lerp(float3(55.0, 3.2, 55.0), float3(3.2, 55.0, 55.0), flat_);
            float grain = Noise(p * run + Noise(p * 7.0) * 1.6), ring = Noise(p * run * 0.3 + 4.0), old = Fbm(p * 2.2 + 9.0);
            c *= (0.66 + 0.40 * grain + 0.32 * ring) * (0.85 + 0.30 * old);
            high = (grain * 0.0014 + ring * 0.0010) * detail;
        }
        else if (kind < 4.5) s.glow = c * 2.6; // lamps
        else if (kind < 5.5) // cloth
        {
            float3 q = p * 420.0;
            float weave = sin(q.x + q.z) * sin(q.y + q.z * 0.7);
            c *= (0.88 + 0.24 * Fbm(p * 8.0)) * (1.0 + 0.10 * weave * detail);
            high = weave * 0.0003 * detail;
            s.thin = 0.25; s.fuzz = 0.12;
        }
        else if (kind < 6.5) // skin, and tomatoes
        {
            float a = Fbm(p * 21.0);
            c *= 0.92 + 0.16 * a;
            s.thin = 0.28;
        }
        else if (kind < 7.5) // fur and feathers of the small ones
        {
            float hair = Noise(p * float3(520.0, 520.0, 170.0)), tuft = Noise(p * 90.0);
            c *= 0.72 + 0.36 * hair + 0.20 * tuft;
            high = hair * 0.0008 * detail;
            s.fuzz = 0.8;
        }
        else if (kind < 8.5) { c *= 0.6; } // glass that isn't seen through
        else if (kind < 9.5) // a cat's eye. uv: across it, -1 to 1
        {
            float2 q = i.uv.xy;
            float r = length(q), slit = _Eye.w, w = fwidth(r) + 0.02;
            float edge = abs(q.x) - slit * 0.62 * sqrt(saturate(1.0 - q.y * q.y / 0.72)), pupil = saturate(0.5 - edge / (w * 1.5));
            float ray = Noise(float3(atan2(q.y, q.x) * 9.0, r * 3.0, 1.0));
            float3 iris = Pick(_Eye.rgb) * (0.55 + 0.75 * ray) * lerp(1.35, 0.55, smoothstep(0.35, 1.0, r));
            iris = lerp(iris, iris * float3(0.55, 1.05, 0.50), smoothstep(0.55, 0.15, r)); // greener towards the middle
            c = lerp(iris, float3(0.004, 0.005, 0.006), pupil);
            s.glow = iris * (0.22 * (1.0 - pupil)) + float3(0.10, 0.22, 0.10) * (pupil * pow(saturate(dot(n, v)), 6.0) * 0.35); // something in there shines back
            c = lerp(c, float3(0.02, 0.012, 0.010), smoothstep(0.80, 0.90, r));
            float lid = max(smoothstep(0.0, w * 2.0, q.y - (1.05 - 2.1 * _Look.x) - 0.12 * q.x), smoothstep(0.0, w * 2.0, (-1.05 + 0.5 * _Look.x) - q.y));
            c = lerp(c, Pick(_Look.yzw), lid); s.glow *= 1.0 - lid; s.smooth *= 1.0 - 0.8 * lid;
        }
        else if (kind < 10.5) // stone
        {
            float a = Fbm(p * 3.1), b = Noise(p * 38.0), moss = smoothstep(0.55, 0.75, Fbm(p * 2.3 + 3.0)) * saturate(n.y + 0.2);
            c *= (0.74 + 0.40 * a) * (0.86 + 0.28 * b);
            c = lerp(c, float3(0.105, 0.150, 0.035), moss * 0.55);
            high = (b * 0.0016 + a * 0.004) * detail;
        }
        else if (kind < 11.5) // the ground: grass where it's painted green, dirt where it isn't
        {
            float3 q = i.world;
            float green = saturate((c.g / max(c.r, 1e-3) - 0.90) * 5.0), a = Fbm(q * 1.3), b = Fbm(q * 9.0);
            float3 lawn = Lawn(q.xz, 0.0) * lerp(0.62, 0.95, saturate(far / 14.0)) * (0.80 + 0.4 * b); // darker between the blades
            float pebble = smoothstep(0.76, 0.84, Noise(q * float3(27.0, 9.0, 27.0))) * detail;
            float3 dirt = c * (0.70 + 0.50 * a) * (0.74 + 0.50 * b);
            dirt = lerp(dirt, float3(0.30, 0.26, 0.21) * (0.7 + 0.6 * a), pebble * 0.6);
            c = lerp(dirt, lawn, green);
            high = lerp(b * 0.016 + pebble * 0.006, b * 0.012, green) * detail;
        }
        else if (kind < 12.5) // leaves
        {
            float a = Noise(i.world * float3(1.3, 0.8, 1.3)), vein = Noise(p * 60.0);
            c *= (0.80 + 0.40 * a) * (0.90 + 0.20 * vein);
            s.thin = 0.75;
        }
        else if (kind < 13.5) // checked cloth: a table cloth
        {
            c = lerp(float3(0.80, 0.76, 0.66), c, (cloth.x + cloth.y) * 0.5);
            s.thin = 0.2; s.fuzz = 0.1;
        }
        else if (kind < 14.5) // clay: pots, bricks, tiles
        {
            float a = Fbm(p * 6.0), b = Noise(p * 71.0), salt = smoothstep(0.55, 0.8, Fbm(p * 3.0 + 5.0));
            c *= (0.78 + 0.34 * a) * (0.90 + 0.2 * b);
            c = lerp(c, float3(0.55, 0.50, 0.42), salt * 0.18);
            high = b * 0.0005 * detail;
        }
        else if (kind < 15.5) // wings and fins: the light comes through. White ones take _Team
        {
            float white = step(0.97, min(i.color.r, min(i.color.g, i.color.b)) / max(max(i.color.r, max(i.color.g, i.color.b)), 0.01)) * step(0.5, i.color.r);
            c *= lerp(float3(1, 1, 1), Pick(_Team.rgb), white);
            s.thin = 1.1; s.fuzz = 0.2;
        }
        else if (kind < 16.5) // a fish
        {
            float2 q = float2(p.z * 95.0, p.y * 80.0);
            q.x += 0.5 * step(1.0, fmod(abs(floor(q.y)), 2.0));
            float scale_ = length(frac(q) - float2(0.25, 0.5));
            c *= 0.80 + 0.35 * smoothstep(0.75, 0.25, scale_);
            s.metal = 0.25; s.glow = c * 0.10;
            high = -scale_ * 0.0010 * detail;
        }
        else // in the player's colour: collars, ribbons
        {
            c *= Pick(_Team.rgb);
            s.glow = c * _Team.w; s.thin = 0.15;
        }
        s.color = min(c * Pick(_Tint.rgb), 0.95);
        s.normal = normalize(lerp(n, Bumped(n, i.world, high), saturate(1.4 - far / 16.0)));
        return s;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off // leaves, wings, cloth

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            float4 frag(v2f i, float side : VFACE) : SV_Target
            {
                UNITY_LIGHT_ATTENUATION(shadow, i, i.world);
                Stuff s = Matter(i, side);
                float4 air = CatsAir(i.world);
                return CatsOut(CatsLit(s, i.world, shadow) * air.a + air.rgb, 1.0);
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
                v.vertex = mul(unity_WorldToObject, float4(World(v.vertex, v.uv, v.made.x), 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
