// Everything solid in Last Train: rock, sand, plants, the train, smoke and the two people. It says how light everything is and which
// ink it takes; TrainPage makes a print of that. See Train.cginc. The model's own colour only decides between two inks, and
// colour.a is whether the sun gets there.
Shader "Arena/Train Solid"
{
    Properties
    {
        _Row ("Which ink: a row of TrainInk.cs", Float) = 23
        _Goes ("0: with the land. 1: with the train. 2: turns about", Float) = 0
        _Slice ("Whether it is cut open for the camera beside the train", Float) = 0
        _Person ("One of the two", Float) = 0
        _Lit ("As light as can be, wherever the sun is", Float) = 0
        _Flash ("Hit just now", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Cull Off // cloth, leaves and rock that is cut open

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Train.cginc"

            float _Row, _Goes, _Slice, _Person, _Lit, _Flash;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 world : TEXCOORD0; // w: how far in front of the camera
                half3 normal : TEXCOORD1;
                half4 color : COLOR;
                float3 spot : TEXCOORD2; // where on the thing itself, for its grain
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.spot = world + float3(0, 0, _Goes < 0.5 ? _TrainRide.x : -unity_ObjectToWorld._m23);
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.world = float4(world, o.pos.w);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                return o;
            }

            float4 Key(half light, float row, float deep, half3 n)
            {
                half3 seen = mul((float3x3)UNITY_MATRIX_V, n);
                float2 steps = floor(saturate(seen.xy * 0.5 + 0.5) * 31 + 0.5);
                return float4(light, row, log2(max(deep, 0.01)), steps.x + steps.y * 32);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 to = _WorldSpaceCameraPos - i.world.xyz;
                float far = length(to);
                half3 view = to / max(far, 1e-3), n = normalize(i.normal);
                if (_Person > 0.5) clip(far - 0.6); // not right in front of the eye
                int row = (int)(_Row + 0.5);
                bool behind = dot(n, view) < 0;
                if (_Slice > 0.5 && _TrainRide.y > 0.5)
                {
                    clip(_TrainRide.z - i.world.x);
                    // Beams and lanterns on this side, below the ceiling: nothing in front of the two
                    if (row != ROCK && i.world.y < 1.2) clip(0.3 - i.world.x);
                    if (behind && row == ROCK) return Key(0.5, CAVE, i.world.w, view); // the inside of the mountain
                }
                if (behind) n = -n;

                half value = dot(i.color.rgb, half3(0.30, 0.59, 0.11));
                if ((row == CLOTH || row == LEATHER) && value < 0.30) row = MURK;
                if (row == PAINT && i.color.r < i.color.g * 1.25) row = GREEN;

                half dark = Under(i.world.xyz), lit = i.color.a * (1 - dark), close = 1;
                if (_Goes > 0.5 && _Goes < 1.5 && i.world.y > -1.5) { half2 s = Shadows(i.world.xyz + n * 0.004); lit *= s.x; close = 0.4 + 0.6 * s.y; }
                half light = 0.20 + 0.74 * saturate(dot(n, _TrainSun.xyz)) * lit + 0.34 * ((0.5 + 0.5 * n.y) * close - 0.35);
                light += (_Person > 0.5 ? 0.20 : -0.12) * dark; // the two have to be seen in there, too

                // What the light falls on isn't even.
                float3 p = i.spot;
                if (row == ROCK) // beds of stone
                {
                    float bed = Noise(float3(p.x * 0.05, (p.y + Noise(p * 0.11) * 3) * 0.55, p.z * 0.05));
                    light += (bed - 0.5) * 0.34 + (Rough(p * float3(0.5, 1.4, 0.5)) - 0.5) * 0.22;
                }
                else if (row == SAND) light += (Rough(float3(p.x, p.y, p.z * 0.16) * 0.5) - 0.5) * 0.34; // it goes by fast: longer than it's wide
                else if (row == WOOD && _Goes > 0.5 && _Goes < 1.5) light += (Rough(abs(n.y) > 0.6 ? p * float3(9, 2, 0.9) : p * float3(7, 0.9, 7)) - 0.5) * 0.20;

                else if (row == SMOKE) light = 0.22 + 0.85 * light;

                float3 shot = _TrainFlash.xyz - i.world.xyz;
                float away = dot(shot, shot);
                light += 0.8 * _TrainFlash.w * saturate(dot(n, shot) / sqrt(max(away, 1e-4)) * 0.7 + 0.3) / (0.35 + away);
                if (_Lit > 0.5) light = 1;
                if (_Flash > 0.5) { light = 1; row = FLASH; }
                return Key(saturate(light), row + (_Person > 0.5 ? PERSON : 0), i.world.w, n);
            }
            ENDCG
        }
    }
    Fallback Off
}
