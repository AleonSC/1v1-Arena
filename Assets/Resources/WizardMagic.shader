// The models that spells are made of (Art/WizardDuel/props.py): barrier, ice, the circle on the floor, the vortex.
// _Kind picks which. Premultiplied: light adds, ice and darkness cover.
Shader "Arena/Wizard Magic"
{
    Properties
    {
        _Kind ("0 barrier, 1 ice, 2 circle on the floor, 3 disc, 4 hole", Float) = 0
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _State ("Age in seconds, how much is left of it, extra light, random", Vector) = (1, 1, 0, 0)
        _Struck ("Where something hit it, and how long ago", Vector) = (0, 0, 0, 99)
        _Stand ("Where it stands, and which way it faces, in radians", Vector) = (0, 0, 0, 0)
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
            #include "WizardSign.cginc"

            float _Kind, _WizTime;
            float4 _Color, _State, _Struck, _Stand;

            struct Vertex { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct Point { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float3 local : TEXCOORD3; float4 color : COLOR; };

            Point vert(Vertex v)
            {
                Point o;
                float3 p = v.vertex.xyz;
                float fall = 0.0;
                if (_Kind < 0.5)
                {
                    // Tiles fly in as it goes up, bulge where they are hit, and out when it breaks.
                    float in_ = saturate((_State.x - v.color.g * 0.13) * 9.0), gone = 1.0 - _State.y;
                    float far = distance(mul(unity_ObjectToWorld, float4(p, 1.0)).xyz, _Struck.xyz), wave = (far - _Struck.w * 5.0) * 4.0;
                    p += v.normal * ((1.0 - in_) * 0.35 - exp(-wave * wave - _Struck.w * 5.0) * 0.10 + gone * (0.2 + v.color.r * 1.1));
                    fall = gone * gone * (0.3 + v.color.r);
                }
                else if (_Kind < 1.5)
                {
                    // Crystals shoot up one after the other.
                    float up = saturate(_State.x * 6.0 - v.color.r * 0.7);
                    p *= lerp(0.55, 1.0, 1.0 - (1.0 - up) * (1.0 - up));
                }
                o.world = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.world.y -= fall;      // here, as the models lie on their backs in their own measures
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

            /// The circle that lifts whoever steps into it.
            float3 Circle(float2 p)
            {
                float r = length(p), left = saturate(_State.y), ready = saturate((_State.x - 0.45) * 12.0);
                float px = max(length(fwidth(p)) * 0.75, 0.0008);
                float2 m = MagicCircle(p, 5.0, _State.x / 0.5, _WizTime + _State.w * 50.0, px);
                float wave = exp(-pow(abs(r - frac(_WizTime * 0.7)) * 9.0, 2.0)) * 0.30 * ready;
                float2 q = p * 2.2; float mist = ArtFbm3(q + float2(_WizTime * 0.25, -_WizTime * 0.18)) * ArtFbm3(q * 1.7 - _WizTime * 0.2);
                float all = left * (0.45 + 0.55 * ready) * (1.0 + _State.z * 2.5);
                float3 c = lerp(_Color.rgb, float3(1.0, 1.0, 1.0), saturate(m.x) * 0.45) * m.x * 1.1;
                return (c + _Color.rgb * (m.y * 0.38 + (wave + mist * 0.5 * ready) * saturate((1.0 - r) * 5.0))) * all;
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
                    // Where on it this is: metres round to the side, and up.
                    float2 off = i.world.xz - _Stand.xz, at; float sy = sin(_Stand.w), cy = cos(_Stand.w);
                    at = float2(atan2(off.x * cy - off.y * sy, off.x * sy + off.y * cy) * 1.45, i.world.y);
                    float px = max(length(fwidth(at)) * 0.75, 0.0008);
                    // Light runs over it like over a soap bubble, a sign glows up in a tile here and there, and a magic circle
                    // turns in all of it.
                    float flow = ArtFbm3(at * 2.3 + float2(_WizTime * 0.35, -_WizTime * 0.5)), bands = 0.5 + 0.5 * sin(flow * 16.0 + at.y * 3.0 - _WizTime * 1.8);
                    float2 tile = float2(0.3290897, 0.285), cell = at - float2(0.0, 0.14); float row = floor(cell.y / tile.y + 0.5), odd = abs(fmod(row, 2.0));
                    cell = float2(cell.x - (floor(cell.x / tile.x - 0.5 * odd + 0.5) + 0.5 * odd) * tile.x, cell.y - row * tile.y);
                    float sign_ = Sign(cell / 0.082, floor(i.color.r * 977.0), px / 0.082) * smoothstep(0.52, 0.8, own + hit * 0.4 + flash);
                    float2 m = MagicCircle((at - float2(0.0, 1.2)) / 1.32, 3.0, _State.x * 3.0, _WizTime, px / 1.32);
                    float all = 0.035 + 0.50 * edge * (0.35 + 0.65 * bands) + bands * bands * 0.07 + sign_ * 0.6 + (1.0 - nv) * (1.0 - nv) * 0.30;
                    all += (m.x * 0.5 + m.y * 0.12) * (0.55 + 0.6 * hit);
                    all = all * (1.0 - 0.35 * smoothstep(0.75, 1.0, i.color.g)) + hit * (0.35 + edge) + flash * (0.35 + edge);
                    // Worn out, tiles go dark here and there.
                    all *= lerp(1.0, step(i.color.r, 1.0 - _State.z * 0.65) * 0.8 + 0.2, step(0.01, _State.z));
                    all *= in_ * left * (gone > 0.0 ? step(gone, i.color.r * 0.7 + 0.4) : 1.0);
                    // The colour shifts a little with the angle, as on glass.
                    float3 hue = lerp(_Color.rgb, _Color.gbr, 0.22 * bands * (1.0 - nv) + 0.10 * flow);
                    light = lerp(hue, float3(1.0, 1.0, 1.0), saturate(hit * 0.4 + edge * 0.15 + (sign_ + m.x) * 0.25 + flash * 0.3)) * all;
                    cover = (0.05 + 0.25 * saturate(all)) * in_ * left;
                }
                else if (_Kind < 1.5)
                {
                    // Milky at the root, clear at the top, cracks inside, and a hard gleam.
                    float crack = ArtFbm3(i.local.xy * 7.0 + i.local.z * 5.0 + i.color.r * 40.0), vein = pow(saturate(1.0 - abs(crack - 0.5) * 7.0), 4.0);
                    float rim = pow(1.0 - nv, 2.5), milk = saturate(0.62 - i.color.g * 0.55 + (crack - 0.5) * 0.7);
                    float3 lit = Lamps(i.world, n, v, 0.16, 0.45), room = tex2D(_WizAir, float2(i.world.x / (WizWall * 2.0) + 0.5, i.world.z / 23.2 + 0.5)).rgb;
                    room.rg *= room.rg * 4.0;
                    lit += _WizMoon.rgb * (room.r * 0.8 + WizMoonlit(i.world) * 0.8) + _WizCandle.rgb * room.g * 0.7 + float3(0.02, 0.035, 0.06);
                    lit /= 1.0 + 1.3 * max(lit.r, max(lit.g, lit.b));      // or it's all white next to a lamp
                    float3 ice = lerp(float3(0.16, 0.36, 0.52), float3(0.62, 0.82, 0.95), milk + rim * 0.5);
                    light = ice * lit * (0.35 + milk * 0.6 + rim * 0.9) + _Color.rgb * (0.05 + 0.26 * rim + 0.30 * vein + _State.z) * (0.6 + 0.4 * i.color.g);
                    cover = saturate(0.20 + milk * 0.5 + rim * 0.4 + vein * 0.2);
                    light *= 0.62 * left; cover = lerp(0.3, 1.0, cover) * left;
                }
                else if (_Kind < 2.5) light = Circle(i.uv);
                else if (_Kind < 3.5)
                {
                    // What falls in: round and round, faster the closer it gets, and brighter on the side that comes this way.
                    float r = 0.32 + 0.68 * i.uv.y, a = i.uv.x * 6.2831853, wind = a + 2.6 * log(r) + _WizTime * 2.6;
                    float arms = 0.5 + 0.5 * sin(wind * 3.0 + 5.0 * ArtNoise(float2(r * 7.0, _WizTime * 0.7)));
                    float2 q = float2(sin(wind), cos(wind)) * (1.5 + r * 3.0);
                    float dust = ArtFbm3(q * 1.3 + r * 5.0), rings = 0.5 + 0.5 * sin(r * 62.0 - _WizTime * 3.0 + dust * 6.0);
                    float band = pow(saturate(1.0 - i.uv.y), 1.3) * saturate((1.0 - i.uv.y) * 5.0);
                    float side = 0.65 + 0.6 * saturate(dot(normalize(cross(float3(0.0, 1.0, 0.0), i.world - _Struck.xyz)), v) * 0.5 + 0.5);
                    float all = (pow(arms, 3.0) * 0.9 + dust * 0.7 + rings * 0.22 - 0.28) * band * 1.5 * side + exp(-i.uv.y * 24.0) * 1.1;
                    all = max(all, 0.0);
                    light = lerp(lerp(_Color.rgb * float3(0.45, 0.5, 0.9), _Color.rgb, saturate(all * 1.6)), float3(1.0, 0.86, 1.0), smoothstep(0.75, 1.6, all)) * all * left * saturate(_State.x * 4.0);
                    cover = saturate(all) * 0.8 * left;
                }
                else
                {
                    float rim = pow(1.0 - nv, 3.0);
                    light = _Color.rgb * rim * 1.1 + float3(1.0, 0.85, 1.0) * pow(1.0 - nv, 9.0) * 0.9;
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
