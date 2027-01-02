// Everything solid in Dumpster Dive, from the walls of the pit to the last paper cup. What a spot is made of, how much it shines and
// how much light gets there all come with the model (Art/DumpsterDive/base.py); the grain of card, bags, rust and dirt is worked out here.
Shader "Dump/Solid"
{
    Properties
    {
        [NoScaleOffset] _Print ("Labels", 2D) = "gray" {}
        _Tint ("Tint, and in w how it is lit up", Vector) = (1, 1, 1, 0)
        _Team ("Player's colour, and in w how lamps glow", Vector) = (1, 1, 1, 1)
    }

    CGINCLUDE
    #pragma target 3.5
    #pragma multi_compile_instancing
    #include "Dump.cginc"
    #include "AutoLight.cginc"

    sampler2D _Print;

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Tint)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Team)
    UNITY_INSTANCING_BUFFER_END(Props)

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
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

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;      // Print.png, what it is made of, how much it shines
                float3 at : TEXCOORD3;      // in the thing's own metres, so that its grain goes along with it
                float4 color : COLOR;
                float4 tint : TEXCOORD5;
                float4 team : TEXCOORD6;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.at = v.vertex.xyz * length(unity_ObjectToWorld._m00_m10_m20);
                o.uv = float4(v.uv, v.made);
                o.color = v.color;
                o.tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Tint);
                o.team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
                TRANSFER_SHADOW(o)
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

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.at, c = Pick(i.color.rgb);
                float kind = floor(i.uv.z + 0.5), far = length(_WorldSpaceCameraPos - i.world), detail = saturate(1.3 - far / 16.0);
                float4 t = tex2D(_Print, i.uv.xy); // up here, since inside an `if` it couldn't tell how far away it is
                Stuff s;
                s.smooth = i.uv.w; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0;
                float high = 0.0;

                if (kind < 0.5) // plastic, scuffed
                {
                    float w = Fbm(p * 23.0);
                    s.smooth *= 0.6 + 0.7 * w;
                    c *= 0.86 + 0.26 * w;
                }
                else if (kind < 1.5) // rubbish bags: creases that run every way
                {
                    float a = Noise(p * 13.0 + 3.0), b = Noise(p * float3(31.0, 17.0, 29.0) + a * 3.0);
                    float crease = 1.0 - abs(b * 2.0 - 1.0), fold = 1.0 - abs(a * 2.0 - 1.0);
                    high = (crease * crease * 0.0035 + fold * fold * 0.007);
                    s.smooth *= 0.85 + 0.2 * a;
                    s.thin = 0.10;
                }
                else if (kind < 2.5) // cardboard
                {
                    float damp = smoothstep(0.52, 0.72, Fbm(p * 5.0 + 11.0)), fibre = Noise(p * float3(210.0, 210.0, 40.0));
                    c *= lerp(0.92 + 0.16 * fibre, 0.62, damp * 0.75);
                    high = fibre * 0.0003;
                }
                else if (kind < 3.5) // metal
                {
                    float worn = Fbm(p * 14.0), rust = smoothstep(0.60, 0.74, worn + (1.0 - s.open) * 0.18);
                    s.metal = 0.75 * (1.0 - rust);
                    s.smooth *= lerp(0.75 + 0.5 * Noise(p * float3(18.0, 190.0, 18.0)), 0.25, rust);
                    c = lerp(c, float3(0.20, 0.075, 0.028), rust * 0.85);
                }
                else if (kind < 4.5) // rust
                {
                    float a = Fbm(p * 7.0), b = Noise(p * 61.0);
                    c *= lerp(float3(0.72, 0.66, 0.62), float3(1.35, 1.12, 0.95), smoothstep(0.32, 0.68, a)) * (0.8 + 0.4 * b);
                    s.metal = 0.15;
                    high = (a * 0.004 + b * 0.0008);
                }
                else if (kind < 5.5) // rubber, with dust on it
                {
                    float dust = smoothstep(0.35, 0.75, Fbm(p * 9.0)) * saturate(n.y * 0.5 + 0.5);
                    c = lerp(c, float3(0.20, 0.165, 0.12), dust * 0.55);
                    s.smooth *= 1.0 - dust * 0.8;
                }
                else if (kind < 6.5) // cloth
                {
                    float3 q = p * 480.0;
                    float weave = sin(q.x + q.z) * sin(q.y + q.z * 0.7);
                    c *= (0.86 + 0.28 * Fbm(p * 8.0)) * (1.0 + 0.14 * weave * detail);
                    high = weave * 0.0003;
                    s.thin = 0.06;
                }
                else if (kind < 7.5) // glass, dirty enough not to need seeing through
                {
                    float3 v = normalize(_WorldSpaceCameraPos - i.world);
                    float edge = 1.0 - saturate(dot(n, v));
                    c *= 0.35 + 0.9 * edge + 0.35 * smoothstep(0.45, 0.7, Fbm(p * 12.0));
                    s.thin = 0.5;
                }
                else if (kind < 8.5) // wood
                {
                    float grain = Noise(float3(p.x * 6.0, p.y * 90.0, p.z * 90.0) + Noise(p * 9.0) * 2.0), ring = Noise(float3(p.x * 2.0, p.y * 26.0, p.z * 26.0));
                    c *= 0.62 + 0.42 * grain + 0.34 * ring;
                    high = grain * 0.0012;
                }
                else if (kind < 9.5) // printed labels
                {
                    #ifdef UNITY_COLORSPACE_GAMMA
                    t.rgb = Pick(t.rgb);
                    #endif
                    c = t.rgb * (0.66 + 0.5 * Fbm(p * 11.0));
                }
                else if (kind < 10.5) // a diver's suit: red says whether it takes the player's colour, green how bright it is
                {
                    float seam = 0.7 + 0.5 * Noise(p * 40.0);
                    c = lerp(float3(0.045, 0.05, 0.058), Pick(i.team.rgb) * 0.92, smoothstep(0.47, 0.53, i.color.r)) * (0.35 + 1.3 * i.color.g);
                    float mud = smoothstep(0.50, 0.70, Fbm(p * 7.0 + 5.0)) * 0.55;
                    c = lerp(c, float3(0.13, 0.095, 0.06), mud);
                    s.smooth *= seam * (1.0 - mud);
                }
                else if (kind < 11.5) s.thin = 0.12; // rubber gloves, faces
                else if (kind < 12.5) // food: spots and bruises
                {
                    float spot = smoothstep(0.66, 0.74, Noise(p * 62.0)) * 0.55;
                    c *= 1.0 - spot * 0.55;
                    s.thin = 0.22;
                }
                else if (kind < 13.5) { s.glow = c * (i.team.w * 5.0); c *= 0.25; } // lamps and fire
                else if (kind < 14.5) // concrete
                {
                    float3 q = i.world;
                    float a = Fbm(q * 0.9), b = Noise(q * 34.0), hole = smoothstep(0.80, 0.86, Noise(q * 9.0));
                    c *= (0.72 + 0.42 * a) * (0.90 + 0.2 * b) * (1.0 - 0.45 * hole);
                    high = b * 0.0012 - hole * 0.004;
                }
                else // packed rubbish: mud with a bit of everything trodden into it
                {
                    float3 q = i.world;
                    float a = Fbm(q * 1.7), b = Fbm(q * 9.0), wet = smoothstep(0.56, 0.70, Noise(q * 0.8 + 5.0));
                    c *= (0.60 + 0.55 * a) * (0.62 + 0.75 * b);
                    float3 cell = floor(q * 15.0 + b * 1.4);
                    float bit = step(0.86, Hash(cell)) * smoothstep(0.35, 0.55, Noise(q * 15.0 + 2.0)) * detail, which = Hash(cell + 17.0);
                    float3 scrap = which < 0.3 ? float3(0.42, 0.40, 0.36) : which < 0.5 ? float3(0.27, 0.18, 0.10) : which < 0.66 ? float3(0.10, 0.20, 0.23) : which < 0.8 ? float3(0.30, 0.09, 0.07) : float3(0.03, 0.03, 0.035);
                    c = lerp(c, scrap, bit * 0.8);
                    c *= lerp(1.0, 0.55, wet);
                    s.smooth = lerp(s.smooth + bit * 0.3, 0.72, wet * 0.85);
                    high = b * 0.020 * (1.0 - wet * 0.8) + bit * 0.006;
                }
                n = lerp(n, Bumped(n, i.world, high), saturate(1.4 - far / 30.0));

                s.color = min(c * Pick(i.tint.rgb), 0.95);
                s.normal = normalize(n);
                float rim = pow(1.0 - saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - i.world))), 2.0);
                s.glow = s.glow * Pick(i.tint.rgb) + i.tint.w * (float3(1.0, 0.72, 0.25) * (0.10 + 0.9 * rim) + s.color * 0.6);
                return DumpOut(DumpHaze(DumpLight(s, i.world, SHADOW_ATTENUATION(i)), i.world), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
