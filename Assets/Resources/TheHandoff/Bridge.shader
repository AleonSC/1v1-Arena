// The bridge itself, and what's far behind it.
//   colour.rgb = paint, colour.a = how much of the sky a corner sees (Art/TheHandoff/bridge.py)
Shader "Arena/Bridge"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("What's far away", 2D) = "black" {}
        [NoScaleOffset] _Fog ("Clouds", 2D) = "gray" {}
        _Kind ("0 iron, 1 stone, 2 a lamp's glass, 3 far away", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Bridge.cginc"

            sampler2D _MainTex, _Fog;
            float _Kind;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            // Where a line of sight ends that nothing is in the way of. BridgeView.cs hangs the picture there.
            float2 Distant(float3 p, float3 way)
            {
                float3 at = p + way * ((26 - p.z) / max(way.z, 0.02));
                return float2(at.x / 52 + 0.5, (at.y + 10.8) / 26);
            }

            half4 frag(v2f i) : SV_Target
            {
                float clock = _BridgeNow.x;
                if (_Kind > 2.5)
                {
                    // The water never lies still.
                    float2 uv = i.uv;
                    float deep = saturate((0.45 - uv.y) * 6);
                    uv.x += deep * 0.0016 * sin(uv.y * 260 + clock * 1.3) * sin(uv.y * 71 - clock * 0.8);
                    half3 c = Lin(tex2D(_MainTex, uv).rgb);
                    c *= 1 + deep * 0.25 * sin(uv.y * 190 + clock * 1.1 + sin(uv.x * 60) * 2);
                    return Out(c * 1.15, 1);
                }
                float3 eye = _WorldSpaceCameraPos - i.world;
                half3 view = normalize(eye), n = normalize(i.normal);
                if (_Kind > 1.5) return Out(i.color.rgb * WARM * (2.2 + 1.6 * saturate(dot(n, view))) * _BridgeNow.y, 1);

                half stone = step(0.5, _Kind), flat_ = stone * smoothstep(0.7, 0.95, n.y);
                float2 ground = i.world.xz;
                half grit = tex2D(_Fog, ground * 1.7).r, patch = tex2D(_Fog, ground * 0.23 + 0.3).g;
                half wet = flat_ * smoothstep(0.35, 0.75, patch * 0.8 + grit * 0.25);
                half3 paint = i.color.rgb * lerp(1, 0.72 + 0.56 * grit, stone);
                // The line in the middle: this side is red's, that side is blue's.
                half line_ = flat_ * smoothstep(0.066, 0.058, abs(i.world.x)) * smoothstep(0.10, 0.22, grit);
                paint = lerp(paint, half3(0.66, 0.63, 0.55), line_ * 0.85);
                paint *= 1 - 0.45 * wet; // wet stone is darker

                half see = i.color.a * i.color.a;
                half3 sky = lerp(half3(0.030, 0.034, 0.038), half3(0.085, 0.115, 0.140), n.y * 0.5 + 0.5) * see;
                half3 light = sky + Lamps(i.world, n, 0.15) * 7.5 * lerp(0.35, 1, see) + Golden(i.world, n) * see;
                // Nobody floats.
                half under = flat_ > 0.01 ? Past(i.world + float3(0, 0.03, 0), float3(0, 1, 0), 0.5, 0.5) : 1;
                light *= lerp(1, under, 0.45);
                half3 c = paint * light;

                // What it mirrors: the town, the lamps, and everyone who stands in front of them.
                half3 bent = normalize(n + half3(grit - 0.5, 0, patch - 0.5) * lerp(0.10, 0.03, wet) * stone), r = reflect(-view, bent);
                half facing = saturate(dot(bent, view)), smooth_ = lerp(0.35, lerp(0.45, 1.3, wet), stone), edge = lerp(0.04, 1, pow(1 - facing, 5)) * smooth_;
                half free = flat_ > 0.01 ? Past(i.world + n * 0.02, r, 6, 0.05) : 1;
                half3 mirror = lerp(HAZE * 1.2, Lin(tex2Dlod(_MainTex, float4(Distant(i.world, r), 0, lerp(6, 3, wet))).rgb) * 1.3, step(0.03, r.z) * 0.8);
                for (int k = 0; k < 3; k++)
                {
                    float3 to = LAMPS[k] - i.world;
                    float along = max(dot(to, r), 0), off = length(to - r * along), wide = 0.10 + along * lerp(0.16, 0.05, wet);
                    mirror += WARM * _BridgeNow.y * 3.2 * exp(-off * off / (wide * wide)) * 0.05 / (wide * wide) * step(0.01, along);
                }
                c += mirror * edge * lerp(0.25, 1, free) * see;

                // The further back, the less there is to see.
                float back = max(0, i.world.z - 0.9);
                c = lerp(HAZE, c, exp(-back * 0.16));
                return Out(c, 1);
            }
            ENDCG
        }
    }
}
