// Apex Rush's cars, mines and rockets: lacquered paint that mirrors the lamps, the neon and the sky as they go by.
// CarMesh.cs writes the vertices: colour: paint of plain parts; uv0: u, v, kind, roughness; uv1: metal, how open to the sky
Shader "Arena/Apex Car"
{
    Properties
    {
        _Paint ("Paint", Vector) = (1, 0, 0, 1)
        _Second ("Stripes", Vector) = (1, 1, 1, 1)
        _Glow ("Neon", Vector) = (0, 1, 1, 1)
        _Livery ("Stripes: which kind", Float) = 0
        _At ("Right of the road's middle, above it, along it, half its width", Vector) = (0, 0, 0, 9.5)
        _Right ("The road's right, w: 1 in the tunnel", Vector) = (1, 0, 0, 0)
        _Ahead ("The road's way forward, w: brake", Vector) = (0, 0, 1, 0)
        _State ("Boost, wheel spin, dead engine, hit flash", Vector) = (0, 0, 0, 0)
        _Phase ("Where the car is, w: how far it has glitched out of existence", Vector) = (0, 0, 0, 0)
        _Tunnel ("The end of the wormhole it is in, w: 1 while it is in one", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile _ APEX_INTRO
            #pragma multi_compile _ APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #include "ApexPhase.cginc"
            #include "ApexWorm.cginc"
            #include "AutoLight.cginc"

            float4 _Paint, _Second, _Glow, _At, _State, _Tunnel;
            float _Livery;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float4 more : TEXCOORD3;
                float3 own : TEXCOORD4;
                float3 middle : TEXCOORD5;
                SHADOW_COORDS(6)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexTorn(mul(unity_ObjectToWorld, v.vertex).xyz);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv;
                o.more = v.more;
                o.own = v.vertex.xyz;
                o.middle = o.world - mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Where the second colour goes, in the car's own space.
            float Stripes(float3 p, float w)
            {
                float k = floor(_Livery + 0.5), x = abs(p.x);
                if (k == 1.0) return ApexBand(x, 0.09, 0.30, w) * step(0.4, p.y);                                             // twin racing stripes
                if (k == 2.0) return ApexBand(p.y - 0.10 * p.z, -1.0, 0.46, w);                                                // dark skirts
                if (k == 3.0) return ApexBand(p.z * 0.8 + p.y * 1.6 + x * 0.5, 0.15, 0.55, w) + ApexBand(p.z * 0.8 + p.y * 1.6 + x * 0.5, 0.72, 0.84, w); // slashes
                if (k == 4.0) return ApexBand(p.z + x * 0.35, -9.0, -0.95, w);                                                 // painted tail
                return 0.0;
            }

            float4 frag(v2f i) : SV_Target
            {
                float block = ApexBlock(i.world);
                ApexMissing(block);
                float shadow = SHADOW_ATTENUATION(i);
                float kind = floor(i.uv.z + 0.5), cover = _Right.w, stall = _State.z;
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float nv = saturate(dot(n, v));
                ApexMatter m;
                m.albedo = ApexLinear(i.color.rgb);
                m.normal = n;
                m.rough = i.uv.w;
                m.metal = i.more.x;
                m.open = i.more.y;
                m.glow = 0.0;
                float coat = 0.0; // clear lacquer on top
                float flicker = stall > 0.0 ? step(0.6, ApexHash(float2(floor(_ApexTime * 17.0), 3.0))) : 1.0;

                if (kind == 0.0) // paint, with flakes in it
                {
                    float stripes = saturate(Stripes(i.own, max(fwidth(i.own.x) + fwidth(i.own.z), 0.006)));
                    float3 paint = ApexLinear(lerp(_Paint.rgb, _Second.rgb, stripes));
                    float3 q = i.own * 190.0;
                    float flake = ApexHash(floor(q.xz) + floor(q.y) * 17.0) * saturate(1.0 - fwidth(q.x) * 0.6);
                    m.albedo = paint * (0.55 + 0.45 * nv + 0.35 * flake * flake);
                    m.metal = 0.35;
                    m.rough = 0.36;
                    coat = 1.0;
                }
                else if (kind == 1.0) { m.albedo = float3(0.006, 0.008, 0.012); m.rough = 0.05; coat = 1.0; } // glass
                else if (kind == 3.0) // headlights: u, v across the lens
                {
                    float2 p = i.uv.xy;
                    float bars = ApexBand(frac(p.x * 3.0), 0.14, 0.86, 0.1);
                    m.glow = float3(3.0, 3.2, 3.6) * (0.35 + 0.9 * bars) * flicker;
                    coat = 0.5;
                }
                else if (kind == 4.0) // tail lights
                {
                    float line1 = ApexBand(i.uv.y, 0.30, 0.70, 0.12);
                    m.glow = float3(1.0, 0.018, 0.012) * (0.55 + 2.2 * line1 + _Ahead.w * (2.6 + 3.0 * line1)) * flicker;
                    coat = 0.5;
                }
                else if (kind == 5.0) m.glow = ApexLinear(_Glow.rgb) * 4.2 * flicker; // neon tubes
                else if (kind == 6.0) m.glow = lerp(float3(0.012, 0.004, 0.002), float3(2.2, 3.4, 7.0), _State.x) * i.uv.x; // exhausts
                else if (kind == 7.0) // wheel faces: spokes blur into a disc as they spin up
                {
                    float2 p = i.uv.xy;
                    float r = length(p), angle = atan2(p.y, p.x) / 6.2832;
                    float spokes = ApexBand(abs(frac(angle * 5.0) - 0.5), 0.0, lerp(0.30, 0.16, saturate(r)), 0.05);
                    float disc = lerp(max(spokes, max(step(0.86, r), step(r, 0.22))), 0.42 + 0.4 * step(0.86, r), _State.y);
                    m.albedo = lerp(float3(0.015, 0.015, 0.017), m.albedo, disc);
                    m.rough = lerp(0.5, 0.26, disc);
                    m.metal = 0.9 * disc;
                    m.glow = float3(2.6, 0.55, 0.10) * _Ahead.w * _State.y * ApexBand(r, 0.45, 0.80, 0.06) * (1.0 - spokes * 0.8) * 0.5; // hot brakes
                }
                else if (kind == 8.0) m.glow = m.albedo * i.uv.x * (0.5 + 0.5 * sin(_ApexTime * i.uv.y)); // blinking lamps

                float3 off = i.middle, at = _At.xyz + float3(dot(off, _Right.xyz), 0.0, dot(off, _Ahead.xyz));
                float3 roadUp = normalize(cross(_Ahead.xyz, _Right.xyz));
                at.y += dot(off, roadUp);
                float3 rn = float3(dot(n, _Right.xyz), dot(n, roadUp), dot(n, _Ahead.xyz));
                float3 extra = ApexLamps(at, rn, _At.w, cover) + ApexNeon(_At.w + at.x, _At.w - at.x, at.y) * (0.25 + 0.5 * abs(rn.x)) + ApexFlashes(i.world, n) + ApexFloods(i.world, n) * (1.0 - cover);
                extra += ApexLinear(_Glow.rgb) * exp(-max(at.y - _At.y, 0.0) * 5.0) * 0.30 * flicker;
                // Other cars' headlights.
                for (int k = 0; k < 8; k++)
                {
                    float3 d = i.world - _ApexCar[k].xyz, f = _ApexCarWay[k].xyz;
                    float far = dot(d, d), ahead = dot(d, f);
                    if (far > 1600.0 || ahead < 3.2) continue;
                    float wide = length(d - f * ahead) / (0.8 + ahead * 0.18);
                    extra += float3(0.95, 0.92, 0.80) * exp(-wide * wide) * saturate(-dot(n, f)) * 0.7 * ApexBeamPower / (1.0 + ahead * ahead * 0.004);
                }

                // In a wormhole all there is to see and be lit by is its wall.
                float3 within = i.world - _Tunnel.xyz;
                if (_Tunnel.w > 0.0)
                {
                    m.open = 0.0;
                    extra += ApexWormFrom(within, n, ApexWormRadius, 160.0) * 1.6 + float3(0.16, 0.24, 0.26);
                }

                float3 light = ApexLight(m, v, shadow * (1.0 - cover), extra);
                if (coat > 0.0)
                {
                    float3 look = reflect(-v, n), rl = float3(dot(look, _Right.xyz), dot(look, roadUp), dot(look, _Ahead.xyz));
                    float fresnel = (0.045 + 0.955 * pow(1.0 - nv, 5.0)) * coat;
                    float below = smoothstep(0.02, -0.12, rl.y);
                    float3 seen = ApexAround(look, 0.02) * m.open * (1.0 - cover);
                    seen = lerp(seen, ApexUnder + ApexNeon(_At.w + at.x, _At.w - at.x, 0.0) * 0.05, below);
                    seen += ApexLampGloss(at, rl, 0.03, _At.w, cover) * 1.5 + ApexNeonGloss(_At.w + 0.42 + at.x, _At.w + 0.42 - at.x, at.y, rl, 0.04) * 1.2;
                    if (_Tunnel.w > 0.0) seen = ApexWormFrom(within, look, ApexWormRadius, 12.0) * 2.0;
                    light = light * (1.0 - fresnel) + seen * fresnel;
                    light += ApexSun * shadow * (1.0 - cover) * saturate(dot(n, ApexSunDir)) * ApexGloss(n, v, ApexSunDir, 0.07) * 0.05 * coat;
                }
                // Sparks crawl over a car whose engine is dead.
                if (stall > 0.0)
                {
                    float arc = abs(ApexValue(i.own.xz * 5.0 + floor(_ApexTime * 22.0) * 7.3 + i.own.y * 4.0) - 0.5);
                    light += float3(0.35, 0.55, 1.6) * smoothstep(0.045, 0.0, arc) * 2.6 * saturate(stall * 2.0);
                }
                light = lerp(light, float3(4.0, 2.4, 1.2), _State.w * 0.6);
                // What is left of a phased car is only a picture of it, in the two colours of a broken screen.
                if (_Phase.w > 0.0)
                {
                    float3 ghost = (frac(block * 37.0) < 0.5 ? ApexLeft : ApexRight) * (0.25 + 1.5 * pow(1.0 - nv, 2.0) + 0.5 * ApexGrey(saturate(light)));
                    light = lerp(light, ghost * (0.7 + 0.5 * step(0.5, frac(i.world.y * 14.0))), _Phase.w * 0.85);
                }
                if (_Tunnel.w > 0.0) light /= ApexExposure; // as bright in there wherever it is entered
                return ApexEmerge(float4(ApexOut(ApexHaze(light, i.world)), 1.0), i.world, false);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile _ APEX_INTRO
            #include "ApexPhase.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = ApexTorn(mul(unity_ObjectToWorld, v.vertex).xyz);
                v.vertex = mul(unity_WorldToObject, float4(o.world, 1.0));
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                ApexMissing(ApexBlock(i.world));
                ApexAbsent(i.world);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
