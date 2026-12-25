// Sails and flags. The models are flat sheets that only say which piece a point belongs to (red) and where on it (uv);
// where that hangs is worked out here, from how much sail is set and how the wind stands. Art/Broadside/ship.py makes them.
Shader "Broadside/Sail"
{
    Properties
    {
        [NoScaleOffset] _Main ("Cloth", 2D) = "gray" {}
        [NoScaleOffset] _Bumps ("Bumps", 2D) = "bump" {}
        _Tint ("Tint", Vector) = (1, 1, 1, 1)
        _Sail ("Set, how full, flag, own time", Vector) = (1, 1, 0, 0)
        _RipCount ("Rips", Float) = 0
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Ships.cginc"
    #include "AutoLight.cginc"

    sampler2D _Main, _Bumps;
    float4 _Tint, _Sail;
    float4x4 _FromShip;
    float4 _Rips[5]; // across and up
    float _RipCount;

    #define HEAD 8.7
    #define FOOT 3.9

    /// u, v: 0..1 across and down. kind: 0 the square sail, 1 the small one at the bow, 2 and 3 the ropes at its lower corners.
    float3 Hang(float u, float v, float kind)
    {
        float set = _Sail.x, full = _Sail.y, t = _ShipsSea.x + _Sail.w;
        if (_Sail.z > 0.5) // a flag, streaming aft
        {
            float along = u * 1.9, k = saturate(u * 1.6);
            float wave = sin(along * 4.2 - t * 7.5 + v * 0.9) * 0.16 * k + sin(along * 7.7 - t * 11.0) * 0.05 * k;
            return float3(wave, 4.62 - v * 1.15 - u * u * 0.22 + sin(along * 3.0 - t * 5.0) * 0.04 * k, -7.5 - along * 0.95);
        }
        float drop = lerp(HEAD - 0.62, FOOT, set), side = u * 2.0 - 1.0;
        if (kind < 0.5)
        {
            float belly = sin(3.1416 * saturate(v * 0.86 + 0.1)) * (1.0 - side * side * 0.75);
            float flutter = (sin(t * 5.3 + v * 7.0 + side * 3.0) * 0.03 + sin(t * 2.1 + v * 3.0) * 0.05) * v;
            float3 p;
            p.x = side * 3.0 * (1.0 + 0.05 * v - 0.05 * full * belly);
            p.y = lerp(HEAD, drop, v) + v * v * (1.0 - side * side) * 0.42 * set;
            p.z = 1.27 + belly * full * 1.25 * set + flutter + (1.0 - set) * (0.10 + 0.12 * abs(sin(v * 9.42 + side * 2.0))) * saturate(v * 4.0);
            return p;
        }
        if (kind < 1.5)
        {
            float3 tack = float3(0.0, 2.95, 8.9), head = lerp(float3(0.0, 3.3, 8.4), float3(0.0, 8.15, 1.62), set), clew = lerp(float3(0.1, 3.0, 7.4), float3(0.45, 2.75, 3.1), set);
            float3 p = lerp(lerp(head, tack, v), lerp(head, clew, v), u);
            p.x += sin(3.1416 * u) * sin(3.1416 * saturate(v)) * full * 0.75 * set + sin(t * 4.3 + v * 6.0) * 0.03 * u;
            return p;
        }
        float hand = kind < 2.5 ? -1.0 : 1.0;
        float3 corner = float3(hand * 3.12, drop + 0.02, 1.3), cleat = float3(hand * 2.36, 1.22, -3.1);
        float3 q = lerp(corner, cleat, v);
        q.y -= sin(3.1416 * v) * 0.25;
        return q + float3(0.7, 0.0, 0.7) * (u - 0.5) * 0.05;
    }

    struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };

    /// Cuts out what the shots tore. Returns how near the edge of a tear is.
    float Tear(float3 s, float kind)
    {
        float edge = 9.0;
        if (kind > 0.5 || _RipCount < 0.5) return edge;
        for (int i = 0; i < 5; i++)
        {
            if (i >= _RipCount) break;
            float2 d = s.xy - _Rips[i].xy;
            edge = min(edge, ShipTorn(d * float2(1.0, d.y < 0.0 ? 0.55 : 1.0), 0.27, i * 2.3 + _Rips[i].x)); // it runs on downwards
        }
        clip(edge);
        return edge;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 uv : TEXCOORD2; float3 ship : TEXCOORD4; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float kind = floor(v.color.r * 4.0 + 0.5) * step(_Sail.z, 0.5), down = 1.0 - v.uv.y;
                float3 s = Hang(v.uv.x, down, kind), a = Hang(v.uv.x + 0.02, down, kind) - Hang(v.uv.x - 0.02, down, kind), b = Hang(v.uv.x, down + 0.02, kind) - Hang(v.uv.x, down - 0.02, kind);
                o.ship = s;
                o.world = mul(_FromShip, float4(s, 1.0)).xyz;
                v.vertex = mul(unity_WorldToObject, float4(o.world, 1.0));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                float3 n = cross(b, a);
                o.normal = mul((float3x3)_FromShip, n / max(length(n), 1e-5));
                o.uv = float4(v.uv.x, down, kind, 0.0);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = i.uv.z, edge = Tear(i.ship, kind);
                bool flag = _Sail.z > 0.5, rope = kind > 1.5;
                float2 uv = flag ? i.uv.xy * float2(9.5, 5.7) : kind < 0.5 ? float2(i.uv.x * 4.0, i.uv.y * 3.2) : float2(i.uv.x * 3.0, i.uv.y * 4.0);
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                if (dot(n, v) < 0.0) n = -n;
                float4 tex = tex2D(_Main, uv);
                float3 cloth = ShipTex(tex.rgb) * 4.6, team = ArtLinear(_Tint.rgb);
                if (flag) cloth *= ArtLinear(i.color.rgb) * lerp(float3(1.0, 1.0, 1.0), team, i.color.a);
                else if (rope) cloth *= float3(0.16, 0.12, 0.07);
                else
                {
                    cloth *= float3(0.74, 0.66, 0.52) * lerp(1.0, 0.8, i.uv.y * i.uv.y);
                    if (kind < 0.5)
                    {
                        // The player's mark: a disc with a ring round it, painted on and worn thin.
                        float2 c = float2((i.uv.x - 0.5) * 6.0, (i.uv.y - 0.44) * 4.8);
                        float r = length(c), mark = max(smoothstep(0.86, 0.84, r), smoothstep(0.1, 0.085, abs(r - 1.14)));
                        cloth = lerp(cloth, cloth * team * 1.35, mark * (0.78 + 0.22 * tex.g) * _Sail.x);
                    }
                    float hem = min(min(i.uv.x, 1.0 - i.uv.x) * 6.0, min(i.uv.y, 1.0 - i.uv.y) * 4.8);
                    cloth *= lerp(0.78, 1.0, smoothstep(0.05, 0.065, hem));
                    cloth *= lerp(0.45, 1.0, smoothstep(0.0, 0.3, edge));
                }
                ArtMatter m;
                m.albedo = min(cloth, float3(0.9, 0.9, 0.9));
                m.normal = rope ? n : ShipBumps(_Bumps, i.world, n, uv, 0.9);
                m.rough = 0.92; m.metal = 0.0; m.ao = 1.0;
                m.glow = float3(0.0, 0.0, 0.0);
                m.thin = rope ? 0.0 : 0.85;
                return ShipOut(ArtLight(m, i.world, v, SHADOW_ATTENUATION(i)), i.world, 1.0);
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

            struct v2f { V2F_SHADOW_CASTER; float4 ship : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float kind = floor(v.color.r * 4.0 + 0.5) * step(_Sail.z, 0.5);
                o.ship = float4(Hang(v.uv.x, 1.0 - v.uv.y, kind), kind);
                v.vertex = mul(unity_WorldToObject, mul(_FromShip, float4(o.ship.xyz, 1.0)));
                TRANSFER_SHADOW_CASTER(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                Tear(i.ship.xyz, i.ship.w);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
