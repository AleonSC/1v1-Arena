// Everything solid in Blockfall: walls, blocks, runners. What a spot is made of, how much it shines and how much light gets there
// come with the model (Art/Blockfall/stuff.py); scratches, cracks, stains and weave are worked out here.
Shader "Blockfall/Solid"
{
    Properties
    {
        _Tint ("Tint, and in w how it is lit up", Vector) = (1, 1, 1, 0)
        _Team ("Blocks: cracked, grain. Clothes: the player's colour. w: how lamps glow", Vector) = (0, 0, 0, 1)
    }

    CGINCLUDE
    #pragma target 3.5
    #pragma multi_compile_instancing
    #include "Fall.cginc"
    #include "AutoLight.cginc"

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
                float2 made : TEXCOORD2;    // what it is made of, how much it shines
                float3 at : TEXCOORD3;      // in the thing's own metres, so that its scratches go along with it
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
                o.made = v.made;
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

            // Cracks that run from kick to kick: the walls between cells of noise.
            float Cracks(float3 p, float much)
            {
                float a = abs(Noise(p * 2.3) - 0.5) + 0.35 * abs(Noise(p * 5.7 + 9.0) - 0.5), where = Noise(p * 0.9 + 4.0);
                return saturate(1.0 - a / (0.012 + 0.05 * much)) * smoothstep(1.05 - much, 1.25 - much, where + 0.45);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.at, c = Pick(i.color.rgb), tint = Pick(i.tint.rgb);
                float kind = floor(i.made.x + 0.5), far = length(_WorldSpaceCameraPos - i.world), detail = saturate(1.3 - far / 18.0);
                Stuff s;
                s.smooth = i.made.y; s.metal = 0.0; s.open = i.color.a; s.glow = float3(0, 0, 0); s.thin = 0.0;
                float high = 0.0, warm = i.tint.w;

                if (kind < 0.5) // paint on steel, knocked off along the edges
                {
                    float3 q = p + i.team.y * 3.7, e = abs(p);
                    float edge = max(min(max(e.x, e.y), max(e.y, e.z)), min(max(e.x, e.y), max(e.x, e.z)));
                    edge = min(edge, max(min(max(e.x, e.z), max(e.y, e.z)), min(max(e.x, e.z), max(e.x, e.y))));
                    float a = Fbm(q * 1.9), b = Noise(q * 23.0), scratch = Noise(q * float3(3.0, 61.0, 5.0) + a * 4.0), fine = Fbm(q * 13.0);
                    float worn = smoothstep(0.955, 0.985, edge + (a - 0.5) * 0.20 + (fine - 0.5) * 0.19) + smoothstep(0.80, 0.86, scratch * 0.6 + a * 0.55) * 0.35 * detail;
                    worn = saturate(worn) * lerp(0.6, 1.0, detail);
                    float dirt = smoothstep(0.35, 0.75, Fbm(q * 0.8 + 3.0)) * 0.30 + (1.0 - s.open) * 0.35;
                    c *= tint * (0.80 + 0.34 * a);
                    c = lerp(c, c * float3(0.42, 0.38, 0.34), dirt * (0.7 + 0.6 * fine));
                    float3 bare = lerp(float3(0.23, 0.23, 0.24), float3(0.17, 0.075, 0.040), smoothstep(0.38, 0.62, Noise(q * 6.0) * 0.6 + fine * 0.4));
                    c = lerp(c, bare, worn * 0.85);
                    s.metal = worn * 0.5; s.smooth *= lerp(0.75 + 0.5 * a, 0.7, worn);
                    high = -worn * 0.0025 + b * 0.0004;
                    float crack = i.team.x > 0.01 ? Cracks(q, i.team.x) : 0.0;
                    c *= 1.0 - 0.93 * crack; high -= crack * 0.02; s.metal *= 1.0 - crack;
                }
                else if (kind < 1.5) // concrete: cast, stained by water that runs down it
                {
                    float3 q = i.world + float3(0, 0, 0) + (i.team.y > 0.5 ? i.team.y * 2.9 : 0.0);
                    if (i.team.y > 0.5) q = p + i.team.y * 2.9;
                    float a = Fbm(q * 0.7), b = Noise(q * 31.0), hole = smoothstep(0.86, 0.92, Noise(q * 13.0)) * detail, run = Fbm(float3(q.x * 1.6, q.y * 0.10, q.z * 1.6) + 5.0);
                    float grain = Noise(float3(q.x * 0.9, q.y * 11.0, q.z * 0.9)); // the boards it was cast in
                    c *= tint * (0.72 + 0.46 * a) * (0.90 + 0.2 * b) * (1.0 - 0.28 * hole) * lerp(1.0, 0.62, smoothstep(0.50, 0.78, run) * saturate(1.0 - abs(n.y) * 1.4)) * (0.93 + 0.14 * grain);
                    s.smooth += 0.16 * smoothstep(0.55, 0.75, run);
                    high = b * 0.0014 - hole * 0.003 + grain * 0.003;
                    float crack = i.team.x > 0.01 && i.team.y > 0.5 ? Cracks(q, i.team.x) : 0.0;
                    c *= 1.0 - 0.9 * crack; high -= crack * 0.02;
                }
                else if (kind < 2.5) // metal
                {
                    float worn = Fbm(p * 9.0), rust = smoothstep(0.62, 0.76, worn + (1.0 - s.open) * 0.16);
                    s.metal = 0.75 * (1.0 - rust);
                    s.smooth *= lerp(0.75 + 0.5 * Noise(p * float3(18.0, 150.0, 18.0)), 0.25, rust);
                    c = lerp(c, float3(0.20, 0.080, 0.032), rust * 0.8);
                }
                else if (kind < 3.5) // rubber and leather
                {
                    float dust = smoothstep(0.40, 0.75, Fbm(p * 11.0));
                    c = lerp(c, float3(0.22, 0.21, 0.20), dust * 0.25);
                    s.smooth *= 1.0 - dust * 0.6;
                }
                else if (kind < 4.5) // clothes: red says whether it takes the player's colour, green how bright it is, blue where the bright strips are
                {
                    float3 q = p * 520.0;
                    float weave = sin(q.x + q.z) * sin(q.y + q.z * 0.7), strip = smoothstep(0.47, 0.53, i.color.b), hard = step(0.6, s.smooth);
                    c = lerp(float3(0.050, 0.055, 0.066), Pick(i.team.rgb) * 0.72, smoothstep(0.47, 0.53, i.color.r)) * (0.30 + 1.4 * i.color.g);
                    c *= (0.74 + 0.5 * Fbm(p * 14.0)) * (1.0 + 0.10 * weave * saturate(1.0 - far / 1.2) * (1.0 - hard));
                    // The strips throw light back to where it comes from.
                    c = lerp(c, float3(0.62, 0.66, 0.62), strip);
                    s.glow = strip * float3(0.16, 0.18, 0.17);
                    s.smooth = lerp(s.smooth, 0.5, strip);
                    high = (weave * 0.00012 + Fbm(p * 21.0) * 0.009) * (1.0 - hard) * saturate(1.5 - far * 0.5);
                    s.thin = 0.04;
                    // A little of their own colour, so that the two are never lost in the shade.
                    float rim = pow(1.0 - saturate(dot(n, normalize(_WorldSpaceCameraPos - i.world))), 2.5);
                    s.glow += Pick(i.team.rgb) * (0.05 + 0.32 * rim) * smoothstep(0.47, 0.53, i.color.r) * i.team.w;
                }
                else if (kind < 5.5) s.thin = 0.15; // skin
                else if (kind < 6.5) // lamps: those in the walls keep time by themselves, the others are told
                {
                    float3 lamp = i.team.x > 0.5 ? Pick(_FallLamp.rgb) * (LampPulse(i.world.y) * 1.5) : tint;
                    s.glow = c * lamp * (i.team.w * 3.4);
                    c *= 0.2;
                }
                else if (kind < 7.5) { s.metal = 0.9; s.smooth *= 0.85 + 0.2 * Noise(p * 30.0); s.glow = c * float3(0.30, 0.20, 0.05); } // gold
                n = lerp(n, Bumped(n, i.world, high), saturate(1.4 - far / 30.0));

                s.color = min(c, 0.95);
                s.normal = normalize(n);
                if (warm > 0.0)
                {
                    float rim = pow(1.0 - saturate(dot(s.normal, normalize(_WorldSpaceCameraPos - i.world))), 2.0);
                    s.glow += warm * (lerp(tint, float3(1, 1, 1), 0.45 * saturate(warm)) * (0.35 + 1.1 * rim) + s.color * 1.2) * (0.6 + 1.2 * warm);
                }
                return FallOut(FallHaze(FallLight(s, i.world, SHADOW_ATTENUATION(i)), i.world), 1.0);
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
