// Everything solid in the lab. Its light was baked in Blender (see Crash.cginc); one Unity light adds the shadows of
// whatever moves, and flashes are Unity lights too.
//   colour.rgb = paint; colour.a = how much of _Tint it takes
//   On what can be stabbed, the second and third texture coordinates say where on the body, as it was modelled, a point is:
//   wounds are kept as places on that body, so they stay put however it moves.
Shader "Arena/Crash"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, texture is a picture, shines (1 lamp, 2 screen)", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the building", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Stain ("Colour round a wound; a: 1 wet, 0 dry", Color) = (0.32, 0.012, 0.01, 1)
        _WoundCount ("Wounds", Float) = 0
        _Owner ("Whose body it is: they don't see their own head", Float) = -1
    }

    CGINCLUDE
    #include "Crash.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "UnityPBSLighting.cginc"

    #define WOUNDS 16
    sampler2D _Main, _Bumps;
    half4 _Look, _Tint, _Glow, _Stain;
    float _Still, _WoundCount, _Owner;
    float2 _CrashEyes;         // whose eyes this is being drawn for, and the height (as modelled) their own body stops at
    float4 _Wounds[WOUNDS];    // where, and how far it has soaked
    float4 _WoundWays[WOUNDS]; // the way the blade went in

    struct appdata
    {
        float4 vertex : POSITION;
        float3 normal : NORMAL;
        half4 color : COLOR;
        float2 uv : TEXCOORD0;
        float2 uv1 : TEXCOORD1;
        float2 uv2 : TEXCOORD2;
    };

    struct v2f
    {
        float4 pos : SV_POSITION;
        float4 uv : TEXCOORD0;
        float3 world : TEXCOORD1;
        half3 normal : TEXCOORD2;
        half4 color : COLOR;
        float deep : TEXCOORD4;
        UNITY_SHADOW_COORDS(3)
    };

    v2f vert (appdata v)
    {
        v2f o;
        UNITY_INITIALIZE_OUTPUT(v2f, o);
        o.pos = UnityObjectToClipPos(v.vertex);
        o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.uv = float4(v.uv, v.uv1);
        o.deep = v.uv2.x;
        o.color = half4(Pick(v.color.rgb), v.color.a);
        UNITY_TRANSFER_SHADOW(o, float2(0, 0));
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

    // x: how stained a point of the body is; y: how much of it is the hole itself.
    half2 Wounded(float3 at)
    {
        half stain = 0, hole = 0;
        for (int k = 0; k < WOUNDS; k++)
        {
            if (k >= _WoundCount) break;
            float4 w = _Wounds[k];
            float3 way = _WoundWays[k].xyz, d = at - w.xyz;
            float in_ = dot(d, way);
            if (dot(d, d) > 0.09 || abs(in_) > 0.085) continue;
            d -= way * in_;
            // The slit stands upright, as the blade does.
            float3 up = normalize(float3(0, 1, 0) - way * way.y + 1e-4), across = cross(way, up);
            float2 p = float2(dot(d, across), dot(d, up));
            float r = length(p), turn = atan2(p.y, p.x), rag = 1 + 0.16 * sin(turn * 3 + k * 2.1) + 0.1 * sin(turn * 7 + k * 4.7);
            hole = max(hole, smoothstep(1.25, 0.75, length(p / float2(0.0052, 0.0195))));
            half soak = smoothstep(w.w * rag, w.w * rag * 0.72, r);
            // Wet ones run down.
            float run = w.w * (2.3 + sin(k * 3.7)) * _Stain.a, side = p.x - 0.3 * w.w * sin(k * 5.3);
            half drip = smoothstep(0.0075, 0.004, abs(side + 0.002 * sin(p.y * 90))) * step(p.y, 0) * smoothstep(-run, -run * 0.93, p.y) * _Stain.a;
            stain = max(stain, max(soak, drip));
        }
        return half2(stain, hole);
    }

    // Nobody sees their own head from the inside.
    void Behead(float height) { clip(abs(_Owner - _CrashEyes.x) < 0.5 && height > _CrashEyes.y ? -1 : 1); }

    struct Matter { half3 diff, spec; half smooth, oneMinus; half3 normal; };

    Matter Read(v2f i)
    {
        Matter m;
        half4 tex = tex2D(_Main, i.uv.xy);
        // The textures are painted round mid grey, so that vertex colours come out as they were picked.
        half3 paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
        if (_Still < 0.5) paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
        half metal = _Look.y, smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
        if (_WoundCount > 0.5)
        {
            half2 w = Wounded(float3(i.uv.zw, i.deep));
            half3 stain = Lin(_Stain.rgb);
            paint = lerp(paint, lerp(paint * stain * 2, stain, 0.75), w.x * 0.94);
            smooth = lerp(smooth, 0.3 + 0.5 * _Stain.a, w.x);
            metal *= 1 - w.x;
            paint = lerp(paint, stain * 0.12, w.y);
            smooth *= 1 - w.y * 0.7;
        }
        m.diff = DiffuseAndSpecularFromMetallic(min(paint, 0.95), metal, m.spec, m.oneMinus);
        m.smooth = smooth;
        m.normal = Bumped(i.world, normalize(i.normal), i.uv.xy);
        return m;
    }

    // Everything but flashes. lit: 0 where something keeps the real light off.
    half3 Shaded(v2f i, Matter m, half lit)
    {
        half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), to = _WorldSpaceLightPos0.xyz;
        half3 light;
        half key = saturate(dot(m.normal, to));
        if (_Still > 0.5)
        {
            // The baked light has no direction: pretend it comes from over the middle, just for the bumps.
            light = Stored(tex2D(_CrashLight, i.uv.zw).rgb);
            light *= clamp(1 + dot(m.normal - plain, normalize(float3(0, 4.5, 0) - i.world)) * 1.5, 0.2, 2);
            light *= 1 - _CrashPower.y * 0.62 * (1 - lit) * saturate(dot(plain, to) * 1.6);
        }
        else light = AirLight(i.world, m.normal) + key * lit * _CrashPower.y * 0.62 * half3(1, 0.98, 0.94);

        // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
        half3 bend = fwidth(plain);
        half smooth = m.smooth * saturate(1.1 - dot(bend, bend) * 2);
        half rough = 1 - smooth, facing = saturate(dot(m.normal, view));
        half3 way = reflect(-view, m.normal), mirror = Around(i.world, way, 0.5 + rough * 6);
        // A body stands in the way of its own floor.
        if (_Still < 0.5) mirror *= lerp(0.55, 1, saturate(way.y + 1));
        half3 shine = lerp(m.spec, saturate(smooth + 1 - m.oneMinus), pow(1 - facing, 5)) / (1 + rough * rough * 3);
        half3 c = m.diff * light + mirror * shine;
        half s = saturate(dot(m.normal, normalize(to + view)));
        c += m.spec * pow(s, 6 + 700 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * lit * _CrashPower.y * saturate(key * 4);
        return Calm(c) + Lin(_Glow.rgb);
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            half4 frag (v2f i) : SV_Target
            {
                Behead(i.uv.w);
                if (_Look.w > 1.5) return Out(Lin(tex2D(_Main, i.uv.xy).rgb) * 1.25 * _Glow.a, 1);
                if (_Look.w > 0.5)
                {
                    half3 own = i.color.rgb * (_Still > 0.5 ? half3(1, 1, 1) : lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a));
                    return Out(own * 1.6 * _Glow.a + Lin(_Glow.rgb), 1);
                }
                Matter m = Read(i);
                UNITY_LIGHT_ATTENUATION(lit, i, i.world);
                return Out(Shaded(i, m, lit), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ForwardAdd" }
            Blend One One
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdadd

            half4 frag (v2f i) : SV_Target
            {
                Behead(i.uv.w);
                if (_Look.w > 0.5) return 0;
                Matter m = Read(i);
                UNITY_LIGHT_ATTENUATION(atten, i, i.world);
                half3 c = m.diff * Lin(_LightColor0.rgb) * atten * saturate(dot(m.normal, normalize(UnityWorldSpaceLightDir(i.world))));
                return Over(c / (1 + max(c.r, max(c.g, c.b))), 0, 0.3);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; float height : TEXCOORD5; };

            v2s vertShadow (appdata v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                // This pass also draws how far everything is from the camera, which has perspective; a sun's shadows haven't.
                // The head keeps its shadow, but must not stand in front of its own eyes.
                float4 last = UNITY_MATRIX_VP[3];
                o.height = abs(last.x) + abs(last.y) + abs(last.z) > 0.5 ? v.uv1.y : -1;
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target
            {
                Behead(i.height);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
