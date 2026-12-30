// Apex Rush's light without substance: trails, flames, beams, shields, item boxes, shockwaves, lamp glare and boost pads.
Shader "Arena/Apex Glow"
{
    Properties
    {
        _Color ("Tint, as an amount of light", Vector) = (1, 1, 1, 1)
        _Kind ("What it is, see below", Float) = 0
        _Power ("How much of it there is", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #pragma multi_compile _ APEX_INTRO
            #include "ApexArt.cginc"

            static const float Trail = 0.0, Flame = 1.0, Beam = 2.0, Shield = 3.0, ItemBox = 4.0, Dome = 5.0, Flare = 6.0, Pad = 7.0, Halo = 8.0;

            float4 _Color;
            float _Kind, _Power;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 uv : TEXCOORD2;
                float3 own : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, n = v.normal;
                if (_Kind == ItemBox) // turns and bobs
                {
                    float3 centre = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz;
                    float a = _ApexTime * 1.7 + centre.x + centre.z, s = sin(a), c = cos(a);
                    p.xz = float2(p.x * c + p.z * s, p.z * c - p.x * s);
                    n.xz = float2(n.x * c + n.z * s, n.z * c - n.x * s);
                    p.y += sin(_ApexTime * 2.3 + centre.x) * 0.10;
                }
                o.world = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.normal = UnityObjectToWorldNormal(n);
                if (_Kind == Flare) // turned to the camera, and never too small to see
                {
                    float3 to = _WorldSpaceCameraPos - o.world;
                    float far = length(to);
                    to /= far;
                    float3 right = normalize(cross(to, float3(0.0, 1.0, 0.0))), up = cross(right, to);
                    float size = v.more.x * (1.0 + far * 0.006);
                    o.world += to * min(v.more.y, far * 0.5) + (right * v.uv.x + up * v.uv.y) * size;
                }
                o.world = ApexLift(o.world);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.color = v.color;
                o.uv = v.uv;
                o.own = v.vertex.xyz;
                return o;
            }

            float Hexagons(float2 p)
            {
                p *= float2(1.0, 0.57735);
                float2 a = abs(frac(p) - 0.5), b = abs(frac(p + 0.5) - 0.5);
                a.y *= 1.73205; b.y *= 1.73205;
                float da = max(a.x, a.x * 0.5 + a.y * 0.8660), db = max(b.x, b.x * 0.5 + b.y * 0.8660);
                return min(da, db);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos - i.world, light = _Color.rgb * ApexLinear(i.color.rgb);
                float far = length(v), mask = i.color.a * _Power, solid = 0.0;
                v /= far;
                float facing = abs(dot(normalize(i.normal), v));
                float2 uv = i.uv.xy;
                if (_Kind == Trail) { float side = uv.y * 2.0 - 1.0; mask *= 1.0 - side * side; }
                else if (_Kind == Flame) // v: 0 at the nozzle, 1 at the tip
                {
                    float lick = tex2Dlod(_ApexNoise, float4(uv.x * 0.5, uv.y * 0.35 - _ApexTime * 1.9, 0, 1)).g;
                    float burn = saturate(1.25 - uv.y * 1.25 + (lick - 0.5) * 1.1);
                    float rings = 0.75 + 0.45 * sin(uv.y * 26.0) * (1.0 - uv.y);
                    light = lerp(light * 0.8, light * 0.9 + 0.55, saturate(burn * 1.4 - 0.75) * facing);
                    mask *= burn * smoothstep(0.0, 0.55, facing) * rings;
                }
                else if (_Kind == Beam) mask *= pow(1.0 - uv.y, 1.6) * facing * facing * smoothstep(0.0, 0.06, uv.y) * min(ApexBeamPower, 1.4);
                else if (_Kind == Shield)
                {
                    float rim = pow(1.0 - facing, 2.2);
                    float hex = smoothstep(0.42, 0.49, Hexagons(float2(atan2(i.own.x, i.own.z) * 3.2, i.own.y * 4.2 + _ApexTime * 0.25)));
                    float sweep = pow(saturate(sin(i.own.y * 3.0 - _ApexTime * 5.0)), 12.0);
                    mask *= rim * 0.55 + hex * (0.20 + 0.7 * sweep) + 0.03;
                }
                else if (_Kind == ItemBox)
                {
                    if (i.uv.z > 0.5) light *= 1.3; // the mark inside
                    else
                    {
                        float2 e = 0.5 - abs(uv - 0.5);
                        float edge = min(e.x, e.y), frame = smoothstep(0.075, 0.05, edge) + 0.35 * smoothstep(0.2, 0.0, edge);
                        float3 rainbow = 0.5 + 0.5 * cos(6.283 * (float3(0.0, 0.33, 0.67) + i.own.y * 0.35 + _ApexTime * 0.22 + i.world.x * 0.01));
                        light *= rainbow * rainbow * rainbow + 0.015;
                        mask *= frame * 0.8 + 0.10 + 0.10 * step(0.5, frac(uv.y * 9.0 - _ApexTime * 1.2));
                    }
                }
                else if (_Kind == Dome) mask *= 0.35 * pow(1.0 - facing, 3.0) + 0.55 * smoothstep(0.45, 0.5, Hexagons(i.own.xz * 5.0 + i.own.y * 3.0));
                else if (_Kind == Flare)
                {
                    float r = length(uv);
                    float near = saturate(far * 0.12 - 0.5);
                    mask *= (pow(saturate(1.0 - r), 3.0) * 0.55 + pow(saturate(1.0 - abs(uv.y) * 14.0), 2.0) * pow(saturate(1.0 - abs(uv.x)), 3.0) * 0.30) * near;
                }
                else if (_Kind == Pad)
                {
                    float move = frac(uv.y * 0.5 + abs(uv.x - 0.5) * 0.8 - _ApexTime * 1.7), rim = min(min(uv.x, 1.0 - uv.x) * 4.0, 1.0);
                    float arrow = smoothstep(0.0, 0.06, move) * smoothstep(0.52, 0.10, move);
                    mask *= arrow * 0.95 + 0.10 + 0.8 * smoothstep(0.93, 0.98, abs(uv.x * 2.0 - 1.0));
                    solid = 0.4;
                    light *= 0.5 + rim;
                }
                else if (_Kind == Halo) mask *= pow(saturate(1.0 - length(uv)), 2.0);
                #ifdef APEX_COUNTRY
                float air = exp(-far * far * 0.00000056 - far * 0.0004); // clearer than in the city
                #else
                float air = exp(-far * far * 0.0000016 - far * 0.0004);
                #endif
                mask = saturate(mask) * air;
                return ApexEmerge(float4(ApexOut(light) * mask, solid * mask), i.world, true);
            }
            ENDCG
        }
    }
    Fallback Off
}
