// The duelists in hard mode: SaberLit.shader, plus limbs that come off, cuts, and blood that soaks into what they wear.
// Scripts/Scenarios/SaberDuel/SaberGore.cs gives every point the place it has in the model at rest, so that all of it stays
// where it is on them however they move.
Shader "Arena/Saber Gore"
{
    Properties
    {
        [NoScaleOffset] _MapA ("Colour and roughness", 2D) = "gray" {}
        [NoScaleOffset] _MapB ("Bumps, dirt and holes", 2D) = "gray" {}
        _Skin ("Tiling, bumps, metal, thinness", Vector) = (1, 1, 0, 0)
        _Look ("Kind (1: lamp), roughness, patchiness", Vector) = (0, 0, 0, 0)
        _Cull ("Cull", Float) = 2
        _Burn ("Just struck: colour, strength", Vector) = (0, 0, 0, 0)
        _Blood ("Limbs gone (bits), which limb this is (0: the rest), wounds, spatter", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #ifndef UNITY_COLORSPACE_GAMMA
            #define ARENA_LINEAR_TARGET
            #endif
            #include "ArenaArt.cginc"
            #include "SaberLit.cginc"
            #include "SaberBlood.cginc"

            float4 _Blood;
            float4 _CutAt[6];       // per limb, 1 to 5. xyz: where it comes off, w: how hot that still is (0..1)
            float4 _CutOut[6];      // xyz: which way the end of the limb is from there
            float4 _WoundA[6];      // xyz: one end of a cut, w: how far blood has soaked from it
            float4 _WoundB[6];      // xyz: the other end, w: how hot it still is. Below 0: only the blood

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 tangent : TANGENT;
                float2 uv : TEXCOORD0;
                float3 still : TEXCOORD2; // the normal of the model at rest
                float4 rest : TEXCOORD3; // xyz: where it is in the model at rest, w: which limb (10 and up: the raw end of one, and xyz as BloodFlesh wants it)
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 along : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float3 rest : TEXCOORD4;
                float3 still : TEXCOORD5;
                float4 color : COLOR;
                nointerpolation float limb : TEXCOORD6; // last, or Direct3D won't have it next to VFACE
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.along = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
                o.uv = v.uv;
                o.rest = v.rest.xyz;
                o.still = v.still;
                o.limb = v.rest.w;
                o.color = v.color;
                return o;
            }

            bool Gone(int bit) { return fmod(floor(_Blood.x / bit + 0.001), 2.0) > 0.5; }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float front = facing > 0.0 ? 1.0 : -1.0;
                float3 r = i.rest, v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal * front);
                int limb = (int)(i.limb + 0.5), piece = (int)(_Blood.y + 0.5);
                ArtMatter m = SaberMatter(n, i.along, i.uv, i.color);

                if (limb >= 10) // the raw end of something
                {
                    limb -= 10;
                    float a = BloodFbm(float3(r.xy * 90.0, 1.0));
                    float3 x = normalize(cross(n, float3(0.3, 0.9, 0.2))), y = cross(n, x);
                    m.albedo = BloodFlesh(r.xy, r.z, limb);
                    m.normal = normalize(n + (x * (a - BloodFbm(float3(r.xy * 90.0 + float2(0.4, 0.0), 1.0))) + y * (a - BloodFbm(float3(r.xy * 90.0 + float2(0.0, 0.4), 1.0)))) * 1.4);
                    m.rough = 0.17; m.metal = 0.0; m.ao = 1.0; m.thin = 0.0;
                    m.glow = m.albedo * 0.12;
                    return float4(ArtOut(SaberShine(m, i.world, v, n, 1.0)), 1.0);
                }

                // How far it is to where something came off, along a ragged line. Below 0: it is gone.
                float ragged = (BloodNoise(r * 90.0) - 0.5) * 0.007 + (BloodNoise(r * 31.0) - 0.5) * 0.008, edge = 9.0;
                int cut = limb;
                if (limb > 0)
                {
                    float beyond = dot(r - _CutAt[limb].xyz, _CutOut[limb].xyz) + ragged;
                    if (piece > 0) edge = limb == piece ? beyond : -1.0;
                    else if (Gone(1 << (limb - 1))) edge = -beyond;
                }
                else if (piece > 0) edge = -1.0;
                else if (r.y < 0.62 && r.z > -0.13 && (Gone(4) || Gone(8))) // the hem of the robe goes with a leg
                {
                    bool left = Gone(4), right = Gone(8);
                    float high = 0.43 + 0.05 * sin(r.x * 40.0) + ragged * 2.0 - r.y;
                    edge = -(left && right ? high : min(high, ((right ? r.x : -r.x) + 0.02) * 3.0));
                    cut = left ? 3 : 4;
                }
                clip(edge);
                if (_Look.x > 0.5) return float4(ArtOut(ArtLinear(i.color.rgb) * 2.6), 1.0);

                float big = BloodFbm(r * 17.0), small = BloodNoise(r * 85.0), soak = 0.0;
                int wounds = (int)(_Blood.z + 0.5);
                for (int w = 0; w < wounds; w++)
                {
                    float3 a = _WoundA[w].xyz, along = _WoundB[w].xyz - a;
                    float3 off = r - a - along * saturate(dot(r - a, along) / max(dot(along, along), 0.00001));
                    float far = length(off), wide = _WoundA[w].w;
                    if (far > 0.1 && dot(i.still, off) < -0.5 * far) continue; // round the back
                    float run = smoothstep(0.55, 0.75, BloodNoise(float3(r.x * 52.0, 3.0, r.z * 52.0))) * smoothstep(0.0, -0.05, off.y); // runs down
                    float reach = wide * (0.62 + 0.75 * big) + run * wide * 0.45;
                    float3 drawn = float3(off.x, off.y * (off.y < 0.0 ? 0.42 : 1.25), off.z);
                    soak = max(soak, smoothstep(reach, reach * 0.72, length(drawn) + (small - 0.5) * 0.012));
                    if (_WoundB[w].w < 0.0) continue;
                    float open = smoothstep(0.0105, 0.006, far + (small - 0.5) * 0.005);
                    m.albedo = lerp(m.albedo, float3(0.36, 0.012, 0.012), open);
                    m.rough = lerp(m.rough, 0.25, open);
                    m.metal *= 1.0 - open;
                    m.glow += float3(1.0, 0.24, 0.04) * (exp(-far * 120.0) * _WoundB[w].w * 3.0);
                }
                if (edge < 8.0) // singed, and wet through
                {
                    soak = max(soak, smoothstep(0.11, 0.03, edge + (big - 0.5) * 0.05));
                    m.albedo = lerp(m.albedo, float3(0.012, 0.012, 0.012), 0.55 * smoothstep(0.012, 0.0, edge + (small - 0.5) * 0.012));
                    m.glow += float3(1.0, 0.3, 0.05) * (exp(-edge * 95.0) * 0.35 * _CutAt[cut].w * (0.4 + small));
                }
                if (_Blood.w > 0.0) // what flew at them: fine spots all over, bigger ones on the front
                {
                    float3 g = r * 34.0, c = floor(g);
                    float h = BloodHash(c + 5.0), d = length(g - c - 0.5 - (float3(BloodHash(c), BloodHash(c + 1.0), BloodHash(c + 2.0)) - 0.5) * 0.5);
                    float spots = step(1.0 - _Blood.w * 0.33, h) * smoothstep(0.34 * frac(h * 31.0) + 0.08, 0.05, d) * step(-0.05, i.still.z);
                    g = r * 11.0; c = floor(g);
                    d = length(g - c - 0.5) + (small - 0.5) * 0.35;
                    soak = max(soak, max(spots, step(1.0 - _Blood.w * 0.16, BloodHash(c + 9.0)) * smoothstep(0.36, 0.25, d) * step(0.0, i.still.z)));
                }
                soak = saturate(soak);
                float3 red = lerp(float3(0.13, 0.003, 0.0035), float3(0.045, 0.001, 0.0018), smoothstep(0.3, 0.75, big)) * (m.metal > 0.5 ? 1.4 : 1.0);
                m.albedo = lerp(m.albedo, red, soak * 0.94);
                m.rough = lerp(m.rough, 0.34 + 0.2 * small, soak);
                m.metal *= 1.0 - soak * 0.8;
                m.glow += soak * float3(0.006, 0.0001, 0.0002);
                return float4(ArtOut(SaberShine(m, i.world, v, n, front)), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
