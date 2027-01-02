// Everything there is to see in Robbers and Robbers. It doesn't draw it yet: it only says, for every dot of a film that is larger than the
// screen, which colour it has (a place in the table), whether light falls on it and whose, whether it is seen, and what it belongs to.
// RobbersPage makes a picture of that. Colour: which colour; what it belongs to, in two bytes; 1: it shines by itself, and twice the pattern it has (see Pattern).
//   red:   colour * 16 + 8 (a torch or lamp) + 4 (in the shade) + 0 unseen, 1 seen, 2 out of doors, 3 somebody
//   green: what it belongs to * 4 + 0 torch, 1 torch of somebody who is after you, 2 lamp. What belongs to 0 has no line round it
//   blue, alpha: which way it faces
Shader "Arena/Robbers Ink"
{
    Properties
    {
        _Own ("Added to what it belongs to; 0 the house, 1 somebody, 2 a mark on the picture; instead of its colour, or -1; 0", Vector) = (0, 0, -1, 0)
        _Test ("Always (8): walls don't hide it", Float) = 4
    }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"

    float4 _Own;
    float4 _RobbersSun;      // to where the light comes from; w: seconds
    float4 _RobbersEyes[2];  // who looks: where (x, z), and whether there is anybody
    float4 _RobbersTorch[4]; // where, how far it goes, and whether he's after somebody
    float4 _RobbersLamps[4]; // rooms whose light is on: from and to
    float4 _RobbersAll;      // x: everything is seen
    sampler2D _RobbersSight; // how far one sees from there, all the way round: a row for both eyes, and then for each torch

    #define WIDE 2048.0

    float Reach(float row, float2 way)
    {
        float a = atan2(way.y, way.x) / 6.2831853 + 0.5;
        float4 t = tex2Dlod(_RobbersSight, float4((floor(frac(a) * WIDE) + 0.5) / WIDE, (row + 0.5) / 6.0, 0, 0));
        return (t.r + t.g / 255.0) * 64.0;
    }

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            ZTest [_Test]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 kind : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.kind = floor(v.color * 255.0 + 0.5);
                TRANSFER_SHADOW(o)
                return o;
            }

            float Checks(float2 p, float n) { return step(0.5, frac((floor(p.x / n) + floor(p.y / n)) * 0.5)); }

            /// 1 where the second colour of a floor or a wall goes: it stands right behind the first in the table.
            float Pattern(float kind, float3 p)
            {
                float2 q = p.xz + 100.0;
                if (kind == 1.0) return Checks(q, 0.8);
                if (kind == 2.0) return Checks(q, 0.6);
                if (kind == 3.0) { float k = floor(q.y / 0.42); return step(0.5, frac(floor(frac(k * 1.4) * 5.0 + 0.01) * 0.5)); } // boards
                if (kind == 4.0) return step(0.5, frac((floor((q.x + q.y) / 1.1) + floor((q.x - q.y) / 1.1)) * 0.5));
                if (kind == 5.0) return max(step(frac(q.x), 0.05), step(frac(q.y), 0.05));
                return step(frac((q.x + q.y) * 2.0), 0.44); // stripes
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world;
                float c = floor(i.kind.x + 0.5), id = floor(i.kind.y + 0.5) + floor(i.kind.z + 0.5) * 256.0;
                float more = floor(i.kind.w + 0.5), glows = fmod(more, 2.0);
                if (more > 1.5) c += Pattern(floor(more * 0.5), p);
                if (_Own.z >= 0.0) c = _Own.z;
                float2 face = n.xz / (1.0 + abs(n.y)); // enough to tell an edge by
                if (_Own.y > 1.5) return float4(c * 16.0 + 3.0, 0.0, face);
                id = fmod(id + _Own.x, 499.0) + 1.0;

                float shade = (dot(n, _RobbersSun.xyz) < 0.12 || SHADOW_ATTENUATION(i) < 0.5) && glows < 0.5 ? 1.0 : 0.0;
                if (_Own.y > 0.5) return float4(c * 16.0 + shade * 4.0 + 3.0, id * 4.0, face);

                // Walls are seen from the room they face
                bool up = abs(n.y) > 0.7;
                float2 at = p.xz + (up ? float2(0.0, 0.0) : n.xz * 0.14);
                float soft = up ? 0.16 : 0.03, state = 0.0, lit = 0.0, whose = 0.0;
                bool inside = abs(p.x) < 12.13 && abs(p.z) < 8.13;
                if (!inside) state = 2.0;
                else if (_RobbersAll.x > 0.5) state = 1.0;
                else for (int e = 0; e < 2; e++)
                {
                    float2 off = at - _RobbersEyes[e].xy;
                    if (_RobbersEyes[e].z > 0.5 && length(off) <= Reach(e, off) + soft) state = 1.0;
                }
                if (inside)
                {
                    for (int l = 0; l < 4; l++)
                    {
                        float4 r = _RobbersLamps[l];
                        if (r.z > r.x && at.x > r.x && at.y > r.y && at.x < r.z && at.y < r.w) { state = 1.0; lit = 8.0; whose = 2.0; }
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        float4 t = _RobbersTorch[k];
                        float2 off = at - t.xy;
                        float far = length(off);
                        if (t.z > 0.0 && far < t.z && far <= Reach(2.0 + k, off) + soft) { lit = 8.0; whose = t.w > 0.5 ? 1.0 : 0.0; }
                    }
                }
                return float4(c * 16.0 + lit + shade * 4.0 + state, id * 4.0 + whose, face);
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
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
