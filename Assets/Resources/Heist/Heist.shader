// Everything solid in the museum. The light on it comes from pictures baked in Blender (see Heist.cginc); only torches
// and flashes are Unity lights.
//   colour.rgb = paint; colour.a = how much of _Tint it takes, or on lamps of the building itself what feeds them:
//   0 = always lit, 0.5 = the alarm, 1 = the mains
Shader "Arena/Heist"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, texture is a picture, is a lamp", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the building", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
    }

    CGINCLUDE
    #include "Heist.cginc"
    #include "Lighting.cginc"
    #include "AutoLight.cginc"
    #include "UnityPBSLighting.cginc"

    sampler2D _Main, _Bumps;
    half4 _Look, _Tint, _Glow;
    float _Still;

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
        half3 paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
        if (_Still < 0.5) paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
        m.diff = DiffuseAndSpecularFromMetallic(min(paint, 0.95), _Look.y, m.spec, m.oneMinus);
        m.smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a));
        m.normal = Bumped(i.world, normalize(i.normal), i.uv.xy);
        return m;
    }

    // Everything but torches and flashes.
    half3 Baked(v2f i, Matter m, int room)
    {
        half3 plain = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
        half3 light = _Still > 0.5 ? Mix(tex2D(_HeistLight, i.uv.zw).rgb, room) : AirLight(i.world, m.normal, room);
        // The baked light has no direction: pretend it comes from over the middle of the room, just for the bumps.
        half3 from = normalize(_HeistEyes[room].xyz + float3(0, 2.2, 0) - i.world);
        light *= clamp(1 + dot(m.normal - plain, from) * 1.6, 0.2, 2);

        half rough = 1 - m.smooth, facing = saturate(dot(m.normal, view));
        half3 mirror = Around(i.world, reflect(-view, m.normal), room, rough * 6.5);
        half reflectivity = 1 - m.oneMinus;
        half3 shine = lerp(m.spec, saturate(m.smooth + reflectivity), pow(1 - facing, 5)) / (1 + rough * rough * 3);
        half3 c = m.diff * light + mirror * shine;
        c += m.diff * Watched(i.world, plain, room) * 2.4;
        // Night goggles: everything a little brighter, and edges picked out.
        c += _HeistPower.w * (m.diff * (0.35 + 0.5 * facing) + pow(1 - facing, 3) * 0.12) * half3(0.35, 1, 0.55);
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
                int room = RoomOf(i.world);
                if (_Look.w > 0.5) // a lamp
                {
                    half a = i.color.a;
                    half3 lit = _Still > 0.5
                        ? i.color.rgb * (a > 0.75 ? _HeistPower.y * lerp(half3(1, 1, 1), _HeistLamps[room].rgb, 0.5) * 1.1 : a > 0.25 ? _HeistPower.z * _HeistAlarm.rgb + 0.03 : 1)
                        : i.color.rgb * lerp(half3(1, 1, 1), Lin(_Tint.rgb), a);
                    return Out(lit * _Glow.a + Lin(_Glow.rgb), 1);
                }
                Matter m = Read(i);
                return Out(Baked(i, m, room), 1);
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
            #pragma multi_compile_fwdadd_fullshadows

            half4 frag (v2f i) : SV_Target
            {
                if (_Look.w > 0.5) return 0;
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
                half3 was = Baked(i, m, RoomOf(i.world));
                return half4(max(Out(was + c, 0).rgb - Out(was, 0).rgb, 0), 0);
                #else
                return half4(c, 0);
                #endif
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

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow (appdata_base v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
