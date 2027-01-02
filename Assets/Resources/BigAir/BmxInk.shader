// Big Air, first half: what is where. One picture has the paint and whose it is, the other which way everything faces, how much sun gets
// there and how far away it is. BmxPage.shader draws the doodle from those two. Second pass: how far everything is from the sun.
Shader "Hidden/Bmx/Ink"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        CGINCLUDE
        #include "UnityCG.cginc"
        #pragma target 3.0
        // The sun's two maps: the park, once, and the riders, every time. x and y: where on it, z: how far from the sun, all 0 to 1
        float4x4 _BmxStill, _BmxMoving;
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            sampler2D_float _BmxStillMap, _BmxMovingMap;
            float4x4 _BmxSee, _BmxPicture;
            float4 _BmxSun;
            float4 _BmxGold; // x: which spot is the gold one, as in Spot; y: how gold it is right now
            float _Whose;    // as in Ink

            struct Corner { float4 at : POSITION; float3 facing : NORMAL; float4 paint : COLOR; };
            struct Way { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 facing : TEXCOORD1; float far : TEXCOORD2; float4 paint : COLOR; };
            struct Both { float4 paint : SV_Target0; float4 shape : SV_Target1; };

            Way vert(Corner v)
            {
                Way o;
                float4 w = mul(unity_ObjectToWorld, float4(v.at.xyz, 1));
                o.world = w.xyz;
                o.facing = mul((float3x3)unity_ObjectToWorld, v.facing);
                o.far = -mul(_BmxSee, w).z;
                o.paint = v.paint;
                o.pos = mul(_BmxPicture, w);
                return o;
            }

            float Lit(sampler2D_float map, float4x4 to, float3 at, float slack, float wide)
            {
                float3 m = mul(to, float4(at, 1)).xyz;
                if (any(m < 0.002) || any(m > 0.998)) return 1;
                float s = 0;
                for (int k = 0; k < 4; k++) s += step(m.z - slack, tex2Dlod(map, float4(m.xy + (float2(k % 2, k / 2) - 0.5) * wide, 0, 0)).r);
                return s * 0.25;
            }

            float2 Fold(float3 n)
            {
                n /= abs(n.x) + abs(n.y) + abs(n.z);
                float2 e = n.z >= 0 ? n.xy : (1 - abs(n.yx)) * float2(n.x < 0 ? -1 : 1, n.y < 0 ? -1 : 1);
                return e * 0.5 + 0.5;
            }

            /// Whether this belongs to the gold spot. The same places as in Park.cs.
            bool Golden(float3 p)
            {
                int spot = (int)round(_BmxGold.x);
                float2 q = abs(p.xz) - float2(20, 10);
                float inside = 11 - length(max(q, 0)) - min(max(q.x, q.y), 0);
                float3 a = abs(p);
                if (spot == 0) return a.x < 8.5 && a.z < 6.5 && p.y > 0.03 && p.y < 1.84;
                if (spot == 1) return abs(p.x + 17.5) < 5.5 && a.z < 9 && p.y > 0.03 && p.y < 2.5 && inside > 4.2;
                if (spot == 2) return length(p.xz - float2(17.5, 0)) < 6 && p.y > 0.03 && inside > 4.2;
                if (spot == 3) return p.y > 0.03 && p.y < 1.14 && (length(max(abs(p.xz - float2(-7.5, -11.5)) - float2(3, 3.4), 0)) < 0.6 || length(max(abs(p.xz - float2(7.5, 11.5)) - float2(3, 3.4), 0)) < 0.6);
                if (spot == 4) return abs(p.z - 3.3) < 0.12 && p.y > 1.84;
                if (spot == 5) return abs(p.z + 3.3) < 0.1 && p.y > 0.6 && a.x < 7.1 && p.y > 0.66 + 0.4 * (7 - a.x) * step(3, a.x) + 1.6 * step(a.x, 3) || p.y > 0.5 && p.y < 0.75 && a.x > 2.8 && a.x < 14.2 && abs(p.z + sign(p.x) * 11.5) < 0.1;
                if (inside > 4.1 || inside < -0.1 || p.y < 0.03) return false;
                // The four walls: whichever way is in. In the corners that is the way to the middle of the round
                float2 way = q.x > 0 && q.y > 0 ? q : q.x > q.y ? float2(1, 0) : float2(0, 1);
                bool sides = way.x > way.y;
                if (spot == 6) return !sides && p.z > 0;
                if (spot == 7) return !sides && p.z < 0;
                if (spot == 8) return sides && p.x > 0;
                return spot == 9 && sides && p.x < 0;
            }

            Both frag(Way i)
            {
                Both o;
                float3 n = normalize(i.facing), at = i.world + n * 0.05;
                float sun = max(dot(n, _BmxSun.xyz), 0);
                sun *= Lit(_BmxStillMap, _BmxStill, at, 0.0007, 0.0008) * Lit(_BmxMovingMap, _BmxMoving, at, 0.0012, 0.002);
                float3 paint = i.paint.rgb;
                float whose = round(_Whose), made = floor(i.paint.a * 5 + 0.5);
                // Loose lines and stars right in front of the eye are only in the way
                clip((whose == 3 || whose >= 6) && i.far < (whose == 6 ? 4.2 : 3.5) ? -1 : 1);
                if (whose == 1 && _BmxGold.x > -0.5 && Golden(i.world)) { paint = lerp(paint, float3(1, 0.86, 0.06), _BmxGold.y); made = 0; }
                o.paint = float4(paint, (whose * 8 + made) / 255);
                o.shape = float4(Fold(n), sun, i.far);
                return o;
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4x4 _BmxPicture, _BmxMap;
            struct Way { float4 pos : SV_POSITION; float far : TEXCOORD0; };

            Way vert(float4 at : POSITION)
            {
                Way o;
                float4 w = mul(unity_ObjectToWorld, float4(at.xyz, 1));
                o.pos = mul(_BmxPicture, w);
                o.far = mul(_BmxMap, w).z;
                return o;
            }

            float4 frag(Way i) : SV_Target { return i.far; }
            ENDCG
        }
    }
}
