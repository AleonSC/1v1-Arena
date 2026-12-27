// Everything solid in Small Town, from the ground to the walls of the room round it. What a spot is made of, how much it shines and how
// much light gets there come with the model (Art/SmallTown/bench.py); bricks, boards, tiles and flock are worked out here.
Shader "SmallTown/Solid"
{
    Properties
    {
        _Tint ("Painted over magenta, and on skin", Vector) = (1, 1, 1, 1)
        _Trim ("Painted over cyan", Vector) = (1, 1, 1, 1)
        _Room ("The house it's in: low x and z, high x and z", Vector) = (0, 0, 0, 0)
        _Lamp ("That house's lamp, and how bright it is", Vector) = (0, 0, 0, 0)
        _More ("How bright its lamps are, a rim of light, how much of it is burnt", Vector) = (1, 0, 0, 0)
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Town.cginc"
    #include "UnityLightingCommon.cginc"
    #include "AutoLight.cginc"

    float4 _Tint, _Trim, _Room, _Lamp, _More;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float3 world : TEXCOORD0;
        float3 normal : TEXCOORD1;
        float4 uv : TEXCOORD2;      // uv in metres, what it is made of, how much it shines
        float3 at : TEXCOORD3;      // in the thing's own metres, y up, so that its grain goes along with it
        float4 color : COLOR;
        UNITY_SHADOW_COORDS(4)
    };

    v2f vert(appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        o.normal = UnityObjectToWorldNormal(v.normal);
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

    // Noise with `f` bumps a metre that turns even where a pixel holds more than one.
    float Fine(float3 p, float f, float pixel) { return lerp(0.5, Noise(p * f), saturate(1.6 - pixel * f * 1.4)); }

    // Courses of bricks, boards or tiles: x: how deep in a joint, y: a number for each.
    float2 Laid(float2 uv, float wide, float high, float joint, float2 pixel)
    {
        float row = floor(uv.y / high), x = uv.x / wide + 0.5 * fmod(abs(row), 2.0);
        float2 in_ = float2(frac(x) * wide, frac(uv.y / high) * high), gap = min(in_, float2(wide, high) - in_);
        float2 edge = 1.0 - smoothstep(joint * 0.5, joint * 0.5 + max(pixel, joint * 0.4), gap);
        float clear_ = saturate(1.8 - max(pixel.x / wide, pixel.y / high) * 3.0);
        return float2(max(edge.x, edge.y) * clear_, lerp(0.5, Hash(float3(floor(x), row, 3.0)), clear_));
    }

    Stuff Matter(v2f i)
    {
        float3 n = normalize(i.normal), p = i.at, paint = i.color.rgb, v = normalize(_WorldSpaceCameraPos - i.world);
        float2 span = fwidth(i.uv.xy);
        float kind = floor(i.uv.z + 0.5), pixel = length(fwidth(p)), high = 0.0, rim = pow(1.0 - saturate(dot(n, v)), 3.0);
        bool one = paint.r > 0.95 && paint.g < 0.05 && paint.b > 0.95, two = paint.r < 0.05 && paint.g > 0.95 && paint.b > 0.95;
        float3 c = Pick(one ? _Tint.rgb : two ? _Trim.rgb : paint);
        Stuff s;
        s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0;
        float broad = Noise(p * 1.7), mid = Fine(p, 9.0, pixel), fine = Fine(p, 47.0, pixel);

        if (kind < 0.5) // plastic and enamel, put on with a brush
        {
            c *= 0.93 + 0.10 * broad + 0.05 * mid;
            s.smooth *= 0.85 + 0.3 * mid;
            high = mid * 0.004;
        }
        else if (kind < 1.5) // metal
        {
            s.metal = 0.75;
            s.smooth *= 0.75 + 0.35 * mid;
            c *= 0.88 + 0.2 * mid;
        }
        else if (kind < 2.5) c *= 0.88 + 0.12 * broad + 0.14 * fine; // card
        else if (kind < 3.5) // wood
        {
            float flat_ = step(0.65, abs(n.y));
            float3 run = lerp(float3(9.0, 0.7, 9.0), float3(0.7, 9.0, 9.0), flat_);
            float grain = Fine(p * run * 0.12 + broad * 0.2, 9.0, pixel), line_ = Fine(p * run * 0.5, 9.0, pixel * 4.0);
            c *= 0.72 + 0.34 * grain + 0.22 * line_;
            high = line_ * 0.006;
        }
        else if (kind < 4.5) // plaster
        {
            c *= 0.90 + 0.10 * broad + 0.10 * fine;
            high = mid * 0.010 + fine * 0.004;
        }
        else if (kind < 5.5) // cloth
        {
            float weave = Fine(p, 90.0, pixel);
            c *= 0.84 + 0.16 * broad + 0.2 * weave;
            high = weave * 0.003;
            s.thin = 0.12;
        }
        else if (kind < 6.5) // skin: painted red where the blood is near
        {
            c *= Pick(_Tint.rgb) * 1.06;
            s.thin = 0.30;
            s.glow += c * float3(0.25, 0.06, 0.03) * rim;
        }
        else if (kind < 7.5) // flock and straw
        {
            c *= 0.62 + 0.35 * mid + 0.45 * fine;
            high = mid * 0.03 + fine * 0.012;
            s.thin = 0.25;
        }
        else if (kind < 8.5) // glass, painted on from behind
        {
            float shine = dot(c, float3(0.3, 0.5, 0.2));
            s.glow += c * (0.55 * smoothstep(0.45, 0.7, shine));
            c *= 0.7;
        }
        else if (kind < 9.5) { s.glow += c * (2.0 * _More.x); c *= 0.2; } // lamps
        else if (kind < 10.5) // stone and tar
        {
            c *= 0.80 + 0.18 * broad + 0.12 * mid + 0.16 * fine;
            high = fine * 0.008 + mid * 0.006;
        }
        else if (kind < 11.5) // the lawn: dyed sawdust
        {
            float3 q = i.world;
            float a = Noise(q * 0.45), b = Fine(q, 4.3, pixel), d = Fine(q, 17.0, pixel), e = Fine(q, 61.0, pixel);
            c *= (0.62 + 0.30 * a + 0.30 * b) * (0.62 + 0.40 * d + 0.42 * e);
            c = lerp(c, c * float3(1.35, 1.08, 0.55), saturate(b * d * 2.0 - 0.5) * 0.6);
            high = b * 0.05 + d * 0.035 + e * 0.014;
            s.thin = 0.2;
        }
        else if (kind < 12.5) // leaves
        {
            c *= 0.60 + 0.34 * mid + 0.40 * Fine(p, 21.0, pixel);
            high = mid * 0.07 + Fine(p, 21.0, pixel) * 0.035;
            s.thin = 0.45;
        }
        else if (kind < 13.5) // bricks
        {
            float2 b = Laid(i.uv.xy, 0.62, 0.22, 0.035, span);
            c = lerp(c * (0.78 + 0.40 * b.y) * (0.90 + 0.2 * fine), c * 0.55 + 0.10, b.x);
            high = -b.x * 0.016 + fine * 0.004;
        }
        else if (kind < 14.5) // boards
        {
            float2 b = Laid(i.uv.xy, 90.0, 0.42, 0.035, span);
            float grain = Fine(float3(i.uv.x * 0.35, i.uv.y * 6.0, 1.0), 3.0, pixel * 3.0);
            c *= (0.86 + 0.16 * b.y) * (0.82 + 0.28 * grain) * (1.0 - 0.62 * b.x);
            high = -b.x * 0.018 + grain * 0.003;
        }
        else if (kind < 15.5) // tiles
        {
            float2 b = Laid(i.uv.xy, 0.62, 0.55, 0.045, span);
            float lap = frac(i.uv.y / 0.55);
            c *= (0.74 + 0.40 * b.y) * (0.86 + 0.18 * mid) * (1.0 - 0.6 * b.x) * lerp(1.0, 0.86 + 0.2 * lap, saturate(1.5 - span.y * 5.0));
            high = -b.x * 0.02 - lap * 0.02;
        }
        else // gems
        {
            float3 r = reflect(-v, n);
            float turn = _TownEye.z;
            float spark = pow(saturate(dot(n, normalize(v + float3(sin(turn * 1.7), 1.0, cos(turn * 1.3))))), 24.0);
            s.smooth = 0.95; s.metal = 0.15; s.open = 1.0;
            s.glow += c * (0.55 + 0.9 * rim + 0.5 * saturate(r.y)) * _More.x + float3(1, 1, 1) * (spark * 1.6);
        }
        if (high != 0.0) n = lerp(n, Bumped(n, i.world, high), saturate(1.3 - pixel * 9.0));

        if (_More.z > 0.0) // black where the fire has been, and glowing where it is
        {
            float eats = Noise(p * 2.3) * 0.65 + Noise(p * 7.0) * 0.35, left = eats - _More.z * 1.3 + 0.15, black = 1.0 - smoothstep(0.0, 0.10, left);
            c = lerp(c, float3(0.018, 0.015, 0.014) * (0.6 + 0.9 * fine), black);
            s.glow *= 1.0 - black; s.smooth *= 1.0 - 0.8 * black; s.metal *= 1.0 - black; s.thin *= 1.0 - black;
            float ember = exp(-abs(left) * 22.0) * step(_More.z, 0.97) + black * 0.35 * pow(saturate(Noise(p * 5.0 + float3(0.0, _TownEye.z * 0.6, 0.0)) * 1.5 - 0.55), 2.0);
            s.glow += float3(3.2, 0.75, 0.10) * ember;
        }
        s.color = min(c, 0.95);
        s.normal = n;
        s.glow += float3(1.0, 0.82, 0.42) * (_More.y * (0.06 + 0.9 * rim));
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
                float3 sun = _LightColor0.rgb;
                #ifdef UNITY_COLORSPACE_GAMMA
                sun = pow(max(sun, 0.0), 2.2); // the same as Unity does when it works in linear colour
                #endif
                float3 c = TownLight(s, i.world, shadow, normalize(_WorldSpaceLightPos0.xyz), sun, _Room, _Lamp);
                return TownOut(TownAir(c, i.world), 1.0);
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
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 fragShadow(v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
