// Everything solid in the lair, and everybody in it. The light on it comes from pictures baked in Blender (see
// Lair.cginc); only flashes, beams and explosions are Unity lights.
//   colour.rgb = paint; colour.a = how much of _Tint it takes
Shader "Arena/Lair"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, is a screen, is a lamp", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the building", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Rim ("Light round the edges", Float) = 0
        _Soot ("Burnt", Float) = 0
        _Key ("The light a star brings along", Color) = (0, 0, 0, 0)
    }

    CGINCLUDE
    #include "Lair.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "UnityPBSLighting.cginc"

    sampler2D _Main, _Bumps;
    half4 _Look, _Tint, _Glow, _Key;
    float _Still, _Rim, _Soot;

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

    struct Matter { half3 diff, spec; half smooth, oneMinus; half3 normal; };

    Matter Read(v2f i)
    {
        Matter m;
        half4 tex = tex2D(_Main, i.uv.xy);
        // The textures are painted round mid grey, so that vertex colours come out as they were picked.
        half3 paint = Lin(tex.rgb) * 4.6 * i.color.rgb;
        if (_Still < 0.5) paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
        paint = lerp(paint, 0.012, _Soot * 0.92);
        m.diff = DiffuseAndSpecularFromMetallic(min(paint, 0.95), _Look.y, m.spec, m.oneMinus);
        m.smooth = saturate(_Look.x * (0.55 + 0.9 * tex.a)) * (1 - _Soot * 0.7);
        m.normal = Bumped(i.world, normalize(i.normal), i.uv.xy);
        return m;
    }

    // Everything but flashes.
    half3 Baked(v2f i, Matter m)
    {
        half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
        half facing = saturate(dot(m.normal, view));
        half3 lamp = half3(0.22, 0.82, -0.53); // where most of the light comes from, or as good as
        half3 light, gloss;
        if (_Still > 0.5)
        {
            // The baked light has no direction: pretend it does, just for the bumps.
            light = Stored(tex2D(_LairLight, i.uv.zw).rgb) * clamp(1 + dot(m.normal - plain, lamp) * 1.5, 0.25, 2);
            gloss = Stored(tex2D(_LairGloss, i.uv.zw).rgb);
        }
        else
        {
            half3 air = AirLight(i.world);
            light = air * (0.60 + 0.52 * dot(m.normal, lamp) + 0.10 * m.normal.x);
            half3 away = reflect(-view, m.normal);
            half shine = exp2(m.smooth * 9 + 1);
            gloss = air * (0.45 + 0.75 * away.y + pow(saturate(dot(m.normal, normalize(lamp + view))), shine) * (0.5 + shine * 0.05));
            light += air * pow(1 - facing, 3) * saturate(0.4 + m.normal.y) * _Rim;
            // Over the camera's left shoulder, whoever's camera it is: nobody in a film has a dark face.
            half3 left = normalize(cross(half3(0, 1, 0), view));
            half3 star = normalize(view + left * 0.55 + half3(0, 0.6, 0));
            light += _Key.rgb * saturate(dot(m.normal, star) * 0.85 + 0.15);
            gloss += _Key.rgb * pow(saturate(dot(m.normal, normalize(star + view))), shine) * (0.3 + shine * 0.03);
        }
        half3 red = Alarm(i.world, m.normal);
        half3 fire = _LairPower.yzw * saturate(0.55 - 0.45 * m.normal.z + 0.3 * m.normal.x);
        light += red + fire;
        gloss += red + fire;

        half rough = 1 - m.smooth, reflectivity = 1 - m.oneMinus;
        half3 shine = lerp(m.spec, saturate(m.smooth + reflectivity) * 0.8, pow(1 - facing, 4)) / (1 + rough * rough * 3);
        return Calm(m.diff * light + max(gloss, 0) * shine) + Lin(_Glow.rgb);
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
                if (_Look.w > 0.5) // a lamp, or the sky
                    return Out(i.color.rgb * lerp(half3(1, 1, 1), Lin(_Tint.rgb), _Still > 0.5 ? 0 : i.color.a) * _Glow.a + Lin(_Glow.rgb), 1);
                if (_Look.z > 0.5) // a screen: lines, and a bar that rolls down it
                {
                    half3 c = Lin(tex2D(_Main, i.uv.xy).rgb) * Lin(_Tint.rgb) * _Glow.a;
                    c *= 0.86 + 0.14 * sin(i.uv.y * 420);
                    c *= 1 + 0.12 * smoothstep(0.9, 1, frac(i.uv.y + _Time.y * 0.23));
                    return Out(c + 0.01, 1);
                }
                return Out(Baked(i, Read(i)), 1);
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
                if (_Look.w > 0.5 || _Look.z > 0.5) return 0;
                Matter m = Read(i);
                UNITY_LIGHT_ATTENUATION(atten, i, i.world);
                UnityLight light;
                light.color = Lin(_LightColor0.rgb) * atten;
                light.dir = normalize(UnityWorldSpaceLightDir(i.world));
                UnityIndirect none;
                none.diffuse = none.specular = 0;
                half3 c = max(UNITY_BRDF_PBS(m.diff, m.spec, m.oneMinus, m.smooth, m.normal, normalize(_WorldSpaceCameraPos - i.world), light, none).rgb, 0);
                c /= 1 + max(c.r, max(c.g, c.b));
                #ifdef UNITY_COLORSPACE_GAMMA
                // What's on screen already has its gamma, and light can't be added up that way: only add what's missing.
                half3 was = Baked(i, m);
                return half4(max(Out(was + c, 0).rgb - Out(was, 0).rgb, 0), 0);
                #else
                return half4(c, 0);
                #endif
            }
            ENDCG
        }
    }
    Fallback Off
}
