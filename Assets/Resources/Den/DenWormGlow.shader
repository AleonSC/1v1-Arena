// The light round the wormhole's edge, and the specks that fly about in front of it. While it's shut that's only what gets out through the mail slot.
Shader "Arena/DenWormGlow"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Worm.cginc"

            float4 _WormAxis; // w: how bright it all is
            float4 _WormSlot; // where the mail slot is: its middle, and half its size
            float4 _WormTimes; // how long ago the parcel came out, and how long ago it shut; how much the specks go one way or the other, 1 for in to -1 for out

            // corner: of a speck, or of the sheet if kind is 0. 1: goes round it, 2: flew off with the parcel, 3: as it shut.
            struct appdata { float4 vertex : POSITION; float2 corner : TEXCOORD0; float2 which : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float2 corner : TEXCOORD1; float3 tint : TEXCOORD2; float kind : TEXCOORD3; };

            float Any(float i, float k) { return frac(sin(i * 12.9898 + k * 78.233) * 43758.5453); }

            float3 Round(float i, float k)
            {
                bool gives = _WormTimes.z < 0;
                k = saturate(k);
                if (gives) k = 1 - k;
                float r = _WormHole.y * lerp(2.7 + 1.4 * Any(i, 4), 0.15, pow(k, 0.8)), a = Any(i, 3) * 6.283 + 5.5 * pow(k, 1.5) * (gives ? -1 : 1) + 1.2;
                return _WormAt.xyz + float3(r * cos(a), r * sin(a), -(0.10 + Any(i, 5)) * pow(1 - k, 1.3) - 0.01);
            }

            float3 Flies(float3 way, float s) { return max(_WormAt.xyz + way * ((1 - exp(-2.2 * s)) / 2.2) - float3(0, 1.5 * s * s, 0.03), float3(-9, 0.012, -9)); }

            v2f vert (appdata v)
            {
                v2f o;
                float i = v.which.y;
                o.kind = v.which.x; o.corner = v.corner; o.tint = 0;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (o.kind > 0.5)
                {
                    float3 p = 0, was = 0;
                    float big = 0, fade = 0;
                    if (o.kind < 1.5)
                    {
                        float k = frac(_WormHole.w * (0.55 + 0.5 * Any(i, 1)) + Any(i, 2));
                        p = Round(i, k); was = Round(i, k - 0.022);
                        fade = sin(k * 3.14159) * _WormHole.x * abs(_WormTimes.z) * step(0.1, _WormHole.x);
                        big = 0.0042 + 0.005 * Any(i, 6);
                        o.tint = lerp(_WormIn.rgb, _WormOut.rgb, Any(i, 7)) * 1.8 * fade + 0.25 * fade;
                    }
                    else
                    {
                        bool last = o.kind > 2.5;
                        float s = last ? _WormTimes.y : _WormTimes.x, seed = last ? 23 : 11, a = Any(i, seed) * 6.283;
                        float3 way = float3(cos(a) * 0.75, sin(a) * 0.75 + 0.25, -(0.25 + 0.9 * Any(i, seed + 1))) * ((last ? 1.7 : 3.0) * (0.35 + 0.65 * Any(i, seed + 2)));
                        fade = s > 0 ? pow(max(0, 1 - s / (0.7 + 0.8 * Any(i, 5))), 1.3) : 0;
                        s = max(s, 0);
                        p = Flies(way, s); was = Flies(way, max(0, s - 0.016));
                        big = 0.0036 + 0.004 * Any(i, 6);
                        o.tint = (lerp(_WormIn.rgb, _WormOut.rgb, 0.3 + 0.7 * Any(i, 7)) * 2.2 + 0.4) * fade;
                    }
                    // Drawn out along the way that it flies, and turned to whoever looks.
                    float3 go = p - was;
                    float far = length(go);
                    go = far > 1e-5 ? go / far : float3(1, 0, 0);
                    float3 side = cross(go, p - _WorldSpaceCameraPos);
                    side /= length(side) + 1e-6;
                    if (fade <= 0) big = far = 0;
                    o.world = p + go * (big + min(far, 0.16)) * v.corner.x + side * big * v.corner.y;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                if (i.kind > 0.5)
                {
                    float k = 1 - saturate(length(i.corner));
                    return WormLit(i.tint * (k * k * 1.2 + pow(k, 8) * 4));
                }
                float power = _WormAxis.w, size = _WormHole.x;
                if (power < 0.002) discard;
                float3 inner = _WormIn.rgb, outer = _WormOut.rgb;
                float2 q = (i.world.xy - _WormAt.xy) / _WormHole.yz;
                float r = length(q) + 1e-4, a = atan2(q.y, q.x), off = r - size * WormEdge(a), big = smoothstep(0.02, 0.5, size);
                float arms = WormCloud(a + 1.9 * log(r + 0.12) - _WormTurn.x * 1.5, log(r + 0.1) * 2.0 + _WormTurn.z * 2.4, 7), wisps = pow(smoothstep(0.40, 0.80, arms), 1.6);
                float3 c = (inner * 1.1 + float3(0.30, 0.36, 0.42)) * exp(-abs(off) * 30) * 0.7 * big;
                if (off > 0) c += lerp(inner, outer, arms) * wisps * exp(-off * 4.6) * 1.35 * big + lerp(outer, inner, 0.7) * 0.16 * exp(-off * 2.6) * big;
                // Before it's open, and just after it has shut.
                float3 eye = _WorldSpaceCameraPos, on_ = eye + (i.world - eye) * ((_WormAt.z - eye.z) / (i.world.z - eye.z)); // it's on the door, not on this sheet in front of it
                float s = length(max(abs(on_.xy - _WormSlot.xy) - _WormSlot.zw, 0));
                c += (inner + outer * 0.6 + 0.4) * (exp(-s * 160) * 1.6 + exp(-s * 16) * 0.28) * (1 - big) * min(power * 9, 3);
                return WormLit(c * smoothstep(3.0, 2.0, r) * min(1, 0.4 + power));
            }
            ENDCG
        }
    }
}
