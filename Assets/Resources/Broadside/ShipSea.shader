// The sea. Its mesh is a flat wheel of rings that follows whichever camera is drawing; the waves are the ones the rules use.
// It stays out of the ships' hulls, foams along whatever stands in it, and mirrors the sky, the ships and the rocks.
Shader "Broadside/Sea"
{
    CGINCLUDE
    #pragma target 3.5
    #include "Ships.cginc"
    #include "AutoLight.cginc"

    sampler2D _ShipsWakes; // the foam that ships leave behind, as a map of the sea
    float _ShipsWide;      // how many metres of it the map shows

    struct appdata { float4 vertex : POSITION; };

    /// x, z: which way from the middle; y: how far.
    float3 Raise(float4 vertex)
    {
        float2 p = _WorldSpaceCameraPos.xz + vertex.xz * vertex.y;
        return float3(p.x, SeaHeight(p) * saturate(1.4 - vertex.y / 420.0), p.y);
    }

    void StayOut(float3 world, out float3 one, out float3 two)
    {
        one = mul(_ShipsIn[0], float4(world, 1.0)).xyz;
        two = mul(_ShipsIn[1], float4(world, 1.0)).xyz;
        if (_ShipsState[0].w > 0.5 && InHull(one) || _ShipsState[1].w > 0.5 && InHull(two)) discard;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+20" "IgnoreProjector" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; SHADOW_COORDS(1) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = Raise(v.vertex);
                v.vertex = mul(unity_WorldToObject, float4(o.world, 1.0));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                TRANSFER_SHADOW(o)
                return o;
            }

            /// Foam a ship makes along its sides and off the bow. What it leaves behind is in _ShipsWakes.
            float Churn(float3 q, float4 state)
            {
                if (state.w < 0.5 || abs(q.x) > 14.0 || abs(q.z) > 24.0) return 0.0;
                float z = clamp(q.z, -6.9, 6.3), half_ = HullHalf(z, 0.0), off = abs(q.x) - half_;
                float ends = abs(q.z - z), d = length(float2(max(off, 0.0), ends)), fast = state.x;
                float side = smoothstep(0.55 + fast * 0.5, 0.0, d) * (0.45 + 0.4 * fast);
                // Two arms that open out behind the bow.
                float back = 6.6 - q.z, arm = back * 0.34 + 0.35;
                float crest = smoothstep(0.75 + back * 0.05, 0.0, abs(abs(q.x) - arm)) * step(0.0, back) * smoothstep(17.0, 2.0, back) * fast;
                return max(side, crest * 0.95);
            }

            /// What a ship puts in the mirror: rgb, and how much of it.
            float4 Mirrored(float3 q, float3 r, float4 state, float3 light)
            {
                if (state.w < 0.5) return float4(0.0, 0.0, 0.0, 0.0);
                float3 inv = 1.0 / (abs(r) < 1e-4 ? 1e-4 : r);
                float3 a = (float3(-2.25, 0.0, -6.9) - q) * inv, b = (float3(2.25, 1.5, 6.3) - q) * inv;
                float3 lo = min(a, b), hi = max(a, b);
                float near = max(max(lo.x, lo.y), lo.z), far = min(min(hi.x, hi.y), hi.z);
                float hull = smoothstep(-0.2, 0.6, far - max(near, 0.0));
                float t = (1.6 - q.z) * inv.z;
                float2 s = q.xy + r.xy * t;
                float foot = lerp(8.1, 3.9, state.z);
                float sail = t > 0.0 ? smoothstep(3.3, 2.8, abs(s.x)) * smoothstep(foot - 0.3, foot + 0.2, s.y) * smoothstep(9.0, 8.5, s.y) : 0.0;
                float3 c = lerp(float3(0.50, 0.45, 0.36), float3(0.10, 0.06, 0.035), hull) * light;
                return float4(c, max(hull, sail * 0.8));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 one, two;
                StayOut(i.world, one, two);
                float3 eye = _WorldSpaceCameraPos, v = eye - i.world;
                float away = length(v);
                v /= max(away, 0.001);
                float2 p = i.world.xz;
                float foot = max(length(ddx(p)), length(ddy(p))), t = _ShipsSea.x, squall = _ShipsSea.z;

                float2 slope;
                float lost, h = SeaWaves(p, foot, slope, lost);
                // Smaller and smaller ripples on top, drifting at different speeds.
                float4 r1 = tex2D(_ShipsRipples, p * 0.071 + float2(t * 0.021, t * 0.033)), r2 = tex2D(_ShipsRipples, p.yx * 0.19 + float2(-t * 0.043, t * 0.051)), r3 = tex2D(_ShipsRipples, p * 0.53 + float2(t * 0.11, -t * 0.07));
                float2 fine = (r1.rg - 0.5) * 0.62 + (r2.gr - 0.5) * 0.5 + (r3.rg - 0.5) * 0.34;
                fine *= (0.62 + 0.75 * squall) / (1.0 + away * 0.012);
                float3 n = normalize(float3(-slope.x - fine.x, 1.0, -slope.y - fine.y));
                float back = dot(n, v);
                if (back < 0.03) n = normalize(n + v * (0.03 - back)); // the far side of a small wave can't be seen

                float shadow = SHADOW_ATTENUATION(i);
                float3 l = _ArtSunDir.xyz, sky = lerp(_ArtHorizon.rgb, _ArtZenith.rgb, 0.55);
                // Into the water: dark, but the light comes through where a crest is thin.
                float thin = saturate(h / (0.8 * _ShipsSea.y) * 0.5 + 0.35 + (r1.b - 0.5) * 0.5);
                float through = pow(saturate(dot(v, -normalize(float3(l.x, 0.15, l.z))) * 0.5 + 0.5), 2.0);
                float3 body = float3(0.010, 0.052, 0.062) * (sky * 1.6 + _ArtSun.rgb * 0.16);
                body += float3(0.012, 0.105, 0.085) * thin * thin * (sky * 0.6 + _ArtSun.rgb * (0.15 + 0.75 * through) * lerp(0.5, 1.0, shadow));

                // Off the water.
                float nv = max(dot(n, v), 0.02), rough = saturate(0.10 + lost * 1.4 + away * 0.0011 + squall * 0.08);
                float edge = 0.02 + 0.98 * pow(1.0 - nv, 5.0) * (1.0 - rough * 0.35);
                float3 r = reflect(-v, n);
                r.y = abs(r.y) + 0.015;
                r = normalize(r);
                float3 seen = ArtSky(normalize(lerp(r, float3(r.x, max(r.y, 0.25), r.z), rough)));
                float3 lit = sky * 0.9 + _ArtSun.rgb * 0.35;
                for (int k = 0; k < 7; k++)
                {
                    float4 rock = _ShipsRocks[k];
                    if (rock.z <= 0.0) continue;
                    float2 to = rock.xy - p;
                    float along = dot(to, r.xz) / max(dot(r.xz, r.xz), 1e-3), up = i.world.y + r.y * along;
                    float miss = length(to - r.xz * along), wide = rock.z * (1.0 - 0.45 * saturate(up / rock.w));
                    float hit = along > 0.0 ? smoothstep(wide + 0.8, wide - 0.8, miss) * smoothstep(rock.w + 0.8, rock.w - 0.8, up) : 0.0;
                    seen = lerp(seen, float3(0.17, 0.155, 0.13) * lit, hit * 0.9);
                }
                float4 a = Mirrored(one, mul((float3x3)_ShipsIn[0], r), _ShipsState[0], lit), b = Mirrored(two, mul((float3x3)_ShipsIn[1], r), _ShipsState[1], lit);
                seen = lerp(lerp(seen, a.rgb, a.a), b.rgb, b.a);
                float3 light = lerp(body, seen, edge);
                light += _ArtSun.rgb * shadow * saturate(l.y * 6.0) * edge * ArtGloss(n, v, l, max(rough, 0.13)) * (1.0 - max(a.a, b.a) * 0.6) * 1.6;

                // Foam: on steep crests, along hulls and rocks, and where something fell in.
                float crest = saturate((h / _ShipsSea.y - 0.30) * 1.6) * saturate(length(slope) * 2.2 - 0.28);
                float foam = crest * (0.55 + 1.1 * squall) + squall * 0.16;
                foam = max(foam, max(Churn(one, _ShipsState[0]), Churn(two, _ShipsState[1])));
                foam = max(foam, tex2D(_ShipsWakes, p / _ShipsWide + 0.5).r * step(max(abs(p.x), abs(p.y)), _ShipsWide * 0.49));
                for (int m = 0; m < 7; m++)
                {
                    float4 rock = _ShipsRocks[m];
                    if (rock.z <= 0.0) continue;
                    float2 to = p - rock.xy;
                    float far = length(to) - rock.z * (1.0 + 0.10 * sin(atan2(to.y, to.x) * 5.0 + m));
                    if (far > 5.0) continue;
                    float lap = 0.5 + 0.5 * sin(t * 1.1 - far * 1.5 + m);
                    foam = max(foam, smoothstep(1.8 + lap * 1.6 + squall * 1.5, 0.0, far) * 0.95);
                }
                for (int j = 0; j < 8; j++)
                {
                    float4 ring = _ShipsRings[j];
                    if (ring.w <= 0.0 || ring.z > 5.0) continue;
                    float out_ = length(p - ring.xy), wide = 0.5 + ring.z * 1.5;
                    foam = max(foam, (smoothstep(0.55, 0.0, abs(out_ - wide)) * 0.8 + smoothstep(wide, wide * 0.3, out_) * 0.75) * saturate(1.0 - ring.z / 5.0) * ring.w);
                }
                float lace = tex2D(_ShipsRipples, p * 0.23 + slope * 0.4 + float2(t * 0.012, 0.0)).a * 0.65 + tex2D(_ShipsRipples, p.yx * 0.61 - float2(0.0, t * 0.02)).a * 0.35;
                lace = lerp(lace, 0.45, saturate(foot * 0.8));
                float white = smoothstep(1.0 - foam, 1.32 - foam, lace + 0.12) * saturate(foam * 3.0);
                float3 froth = float3(0.80, 0.84, 0.84) * (sky * 0.75 + _ArtSun.rgb * (0.12 + 0.5 * saturate(dot(n, l)) * shadow));
                light = lerp(light, froth, white * 0.92);
                light += float3(0.02, 0.09, 0.08) * sky * saturate(foam) * (1.0 - white); // air under the surface

                // Lamps and flashes on the water.
                for (int q = 0; q < 8; q++)
                {
                    float3 to = _ArtLampPos[q].xyz - i.world;
                    float d2 = dot(to, to), reach = d2 * _ArtLampPos[q].w * _ArtLampPos[q].w;
                    if (reach >= 1.0) continue;
                    float fade = (1.0 - reach) * (1.0 - reach) / (d2 + 1.0);
                    to *= rsqrt(max(d2, 1e-4));
                    light += _ArtLampColor[q].rgb * fade * (edge * ArtGloss(n, v, to, 0.22) + white * 0.5 * saturate(to.y + 0.2) + 0.012);
                }
                return ShipOut(light, i.world, 1.0);
            }
            ENDCG
        }

        // Only so that the camera's own depth picture has the sea in it: the sun's shadows are looked up through that.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = Raise(v.vertex);
                v.vertex = mul(unity_WorldToObject, float4(o.world, 1.0));
                TRANSFER_SHADOW_CASTER(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 one, two;
                StayOut(i.world, one, two);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
