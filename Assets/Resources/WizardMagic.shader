// The models that spells are made of (Art/Wizard/props.py): barrier, ice, the circle on the floor, the vortex.
// _Kind picks which. Premultiplied: light adds, ice and darkness cover.
Shader "Arena/Wizard Magic"
{
    Properties
    {
        _Kind ("0 barrier, 1 ice, 2 circle on the floor, 3 disc, 4 hole", Float) = 0
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _State ("Age in seconds, how much is left of it, extra light, random", Vector) = (1, 1, 0, 0)
        _Struck ("Where something hit it, and how long ago", Vector) = (0, 0, 0, 99)
        _Cull ("Cull", Float) = 0
        _Depth ("Write depth", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull [_Cull]
        ZWrite [_Depth]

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
            #include "WizardLit.cginc"

            float _Kind, _WizTime;
            float4 _Color, _State, _Struck;

            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Point { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float3 local : TEXCOORD3; float4 color : COLOR; };

            Point vert(Vertex v)
            {
                Point o;
                float3 p = v.vertex.xyz;
                if (_Kind < 0.5)
                {
                    // Tiles fly in as it goes up, bulge where they are hit, and out when it breaks.
                    float in_ = saturate((_State.x - v.color.g * 0.13) * 9.0), gone = 1.0 - _State.y;
                    float far = distance(mul(unity_ObjectToWorld, float4(p, 1.0)).xyz, _Struck.xyz), wave = (far - _Struck.w * 5.0) * 4.0;
                    p += v.normal * ((1.0 - in_) * 0.35 - exp(-wave * wave - _Struck.w * 5.0) * 0.10 + gone * (0.2 + v.color.r * 1.1));
                    p.y -= gone * gone * (0.3 + v.color.r);
                }
                else if (_Kind < 1.5)
                {
                    // Crystals shoot up one after the other.
                    float up = saturate(_State.x * 6.0 - v.color.r * 0.7);
                    p *= lerp(0.55, 1.0, 1.0 - (1.0 - up) * (1.0 - up));
                }
                o.world = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.local = v.vertex.xyz;
                o.color = v.color;
                return o;
            }

            /// Light from the spells around, without shadows. Glossy things mostly show the highlights.
            float3 Lamps(float3 p, float3 n, float3 v, float rough, float wrap)
            {
                float3 light = float3(0.0, 0.0, 0.0);
                for (int i = 0; i < WIZ_LAMPS; i++)
                {
                    float3 to = _WizAt[i].xyz - p;
                    float d2 = dot(to, to), fall = 1.0 / (d2 + 0.4 + _WizAt[i].w);
                    if (max(_WizLight[i].r, max(_WizLight[i].g, _WizLight[i].b)) * fall < 0.004) continue;
                    to *= rsqrt(max(d2, 0.0001));
                    float facing = dot(n, to);
                    light += _WizLight[i].rgb * fall * (saturate(facing * (1.0 - wrap) + wrap) + 0.05 * saturate(facing) * ArtGloss(n, v, to, rough));
                }
                return light;
            }

            float Line(float d, float wide) { float soft = max(fwidth(d), 0.0005); return smoothstep(wide + soft, wide - soft * 0.5, abs(d)); }

            /// One sign out of a few strokes, no two the same. p: -1..1
            float Sign(float2 p, float tag, float px)
            {
                float a = ArtHash(float2(tag, 3.7)), b = ArtHash(float2(tag, 9.1)), c = ArtHash(float2(tag, 17.3)), d = 9.0;
                float2 q = abs(p);
                if (a < 0.75) d = max(abs(p.x - (b - 0.5) * 0.7), q.y - 0.75);
                if (b < 0.6) d = min(d, max(abs(p.y - p.x * (a * 1.6 - 0.8) - 0.2), q.x - 0.5));
                if (c < 0.55) d = min(d, abs(length(p - float2(0.0, c - 0.25)) - 0.3 - a * 0.15));
                else d = min(d, max(abs(p.y + p.x * (c * 2.4 - 1.6) + 0.25), q.x - 0.55));
                if (a > 0.6) d = min(d, length(p - float2(0.42, -0.5)) - 0.05);
                return smoothstep(0.1 + px, 0.1 - px * 0.5, d);
            }

            /// The circle: two rings with signs between them, a star with seven points, and a small ring in the middle.
            float3 Circle(float2 p)
            {
                float r = length(p), a = atan2(p.x, p.y), drawn = saturate(_State.x / 0.5), left = saturate(_State.y), t = _WizTime;
                float far = max(fwidth(p.x) + fwidth(p.y), 0.0005);
                // Drawn from the middle outward, sweeping round.
                float sweep = saturate((drawn * 1.35 - frac(a / 6.2831853 + 0.5) - 0.15 * r) * 5.0);
                float light = Line(r - 0.965, 0.011) + Line(r - 0.795, 0.007) + Line(r - 0.33, 0.008) + 0.6 * Line(r - 0.27, 0.004);

                float turn = a / 6.2831853 + t * 0.018, n = 26.0, cell = floor(turn * n), at = frac(turn * n) * 2.0 - 1.0;
                if (abs(r - 0.88) < 0.075) light += Sign(float2(at * 0.85, (r - 0.88) / 0.062), cell - n * floor(cell / n) + _State.w * 50.0, far * 16.0);

                float star = 9.0, spin = -t * 0.11;
                for (int k = 0; k < 7; k++)
                {
                    float g = spin + k * 0.8975979;
                    star = min(star, abs(dot(p, float2(sin(g), cos(g))) - 0.795 * 0.2225209));
                }
                if (r < 0.795 && r > 0.33) light += Line(star, 0.0065) * 0.9;
                turn = a / 6.2831853 - t * 0.05; cell = floor(turn * 5.0); at = frac(turn * 5.0) * 2.0 - 1.0;
                if (abs(r - 0.16) < 0.09) light += Sign(float2(at * 1.1, (r - 0.16) / 0.075), cell - 5.0 * floor(cell / 5.0) + 31.0 + _State.w * 50.0, far * 13.0);

                float haze = exp(-abs(r - 0.88) * 14.0) * 0.30 + exp(-star * 26.0) * 0.12 * step(r, 0.795) + 0.05;
                float ready = saturate((_State.x - 0.45) * 12.0);
                float wave = exp(-pow(abs(r - frac(t * 0.7)) * 9.0, 2.0)) * 0.22 * ready;
                float all = (light * 1.25 + haze + wave) * sweep * (0.35 + 0.65 * ready) * left * (1.0 + _State.z * 3.0) * saturate((1.0 - r) * 40.0);
                return lerp(_Color.rgb, float3(1.0, 1.0, 1.0), saturate(light) * 0.35) * all;
            }

            float4 frag(Point i, fixed facing : VFACE) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal) * (facing > 0.0 ? 1.0 : -1.0);
                float nv = saturate(dot(n, v)), left = saturate(_State.y);
                float3 light;
                float cover = 0.0;
                if (_Kind < 0.5)
                {
                    float in_ = saturate((_State.x - i.color.g * 0.13) * 9.0), gone = 1.0 - left;
                    float flash = saturate(1.0 - _State.x * 2.6);
                    float ripple = (distance(i.world, _Struck.xyz) - _Struck.w * 5.0) * 3.2, hit = exp(-ripple * ripple) * exp(-_Struck.w * 3.6) * 2.6;
                    float edge = i.color.b * i.color.b, own = ArtNoise(float2(i.color.r * 57.0, _WizTime * 1.4 + i.color.r * 9.0));
                    float flow = 0.5 + 0.5 * sin(i.uv.y * 5.0 - _WizTime * 2.6 + i.uv.x * 2.0);
                    float all = 0.05 + 0.55 * edge * (0.45 + 0.55 * flow) + own * own * own * 0.42 + (1.0 - nv) * (1.0 - nv) * 0.30;
                    all = all * (1.0 - 0.45 * smoothstep(0.75, 1.0, i.color.g)) + hit * (0.35 + edge) + flash * (0.5 + edge);
                    // Worn out, tiles go dark here and there.
                    all *= lerp(1.0, step(i.color.r, 1.0 - _State.z * 0.65) * 0.8 + 0.2, step(0.01, _State.z));
                    all *= in_ * left * (gone > 0.0 ? step(gone, i.color.r * 0.7 + 0.4) : 1.0);
                    light = lerp(_Color.rgb, float3(1.0, 1.0, 1.0), saturate(hit * 0.5 + edge * 0.22 + flash * 0.4)) * all;
                    cover = 0.07 * in_ * left;
                }
                else if (_Kind < 1.5)
                {
                    // Milky at the root, clear at the top, cracks inside, and a hard gleam.
                    float crack = ArtFbm3(i.local.xy * 7.0 + i.local.z * 5.0 + i.color.r * 40.0), vein = pow(saturate(1.0 - abs(crack - 0.5) * 7.0), 4.0);
                    float rim = pow(1.0 - nv, 2.5), milk = saturate(0.62 - i.color.g * 0.55 + (crack - 0.5) * 0.7);
                    float3 lit = Lamps(i.world, n, v, 0.16, 0.45), room = tex2D(_WizAir, float2(i.world.x / (WizWall * 2.0) + 0.5, i.world.z / 23.2 + 0.5)).rgb;
                    room.rg *= room.rg * 4.0;
                    lit += _WizMoon.rgb * (room.r * 0.8 + WizMoonlit(i.world) * 0.8) + _WizCandle.rgb * room.g * 0.7 + float3(0.02, 0.035, 0.06);
                    lit /= 1.0 + 0.45 * max(lit.r, max(lit.g, lit.b));     // or it's all white next to a lamp
                    float3 ice = lerp(float3(0.16, 0.36, 0.52), float3(0.62, 0.82, 0.95), milk + rim * 0.5);
                    light = ice * lit * (0.35 + milk * 0.6 + rim * 0.9) + _Color.rgb * (0.05 + 0.26 * rim + 0.30 * vein + _State.z) * (0.6 + 0.4 * i.color.g);
                    cover = saturate(0.20 + milk * 0.5 + rim * 0.4 + vein * 0.2);
                    light *= left; cover *= left;
                }
                else if (_Kind < 2.5) light = Circle(i.uv);
                else if (_Kind < 3.5)
                {
                    // What falls in, faster the closer it gets.
                    float r = length(i.local.xz), a = atan2(i.local.x, i.local.z) + _WizTime * 2.2 + 1.7 / max(r, 0.2);
                    float2 q = float2(sin(a), cos(a)) * r;
                    float arms = ArtFbm3(q * 3.2 + 7.0) * 0.65 + ArtNoise(q * 11.0) * 0.35, band = pow(saturate(1.0 - (r - 0.32) / 0.68), 1.6);
                    float all = saturate(arms * 1.9 - 0.55) * band * 2.2 + exp(-(r - 0.32) * 22.0) * 1.2;
                    light = lerp(_Color.rgb, float3(1.0, 0.82, 1.0), saturate(all - 0.7) * 0.8) * all * left * saturate(_State.x * 4.0);
                    cover = saturate(all) * 0.35 * left;
                }
                else
                {
                    float rim = pow(1.0 - nv, 3.0);
                    light = _Color.rgb * rim * 2.4 + float3(1.0, 0.9, 1.0) * pow(1.0 - nv, 9.0) * 1.5;
                    cover = 1.0;
                }
                // Ice is lit like everything else; the rest is light itself, in screen colours.
                if (_Kind > 0.5 && _Kind < 1.5) light = ArtOut(light);
                #ifndef UNITY_COLORSPACE_GAMMA
                else light = ArtLinear(light);
                #endif
                return float4(light, cover);
            }
            ENDCG
        }
    }
    Fallback Off
}
