// The fog, on three sheets that stand across the bridge: behind it, behind the players, and before them. What a lamp or the gold lights up
// in it is worked out along each line of sight. Drawn over whatever is there already: colour as it is, alpha is what it covers.
Shader "Arena/BridgeAir"
{
    Properties
    {
        [NoScaleOffset] _Fog ("Clouds", 2D) = "gray" {}
        _Sheet ("0 behind the bridge, 1 behind the players, 2 before them", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Bridge.cginc"

            sampler2D _Fog;
            float _Sheet;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert(appdata_base v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            // Two clouds that pass each other.
            half Clouds(float2 p, float size, float drift)
            {
                float2 uv = p / size;
                half a = tex2D(_Fog, uv + float2(_BridgeNow.x * drift, 0.1)).r, b = tex2D(_Fog, uv * 1.7 + float2(-_BridgeNow.x * drift * 0.6, _BridgeNow.x * drift * 0.25)).g;
                return a * 0.6 + b * 0.4;
            }

            // Beams that turn slowly, out of an open case with gold in it.
            half Beams(float2 off)
            {
                float turn = atan2(off.x, off.y);
                half a = tex2Dlod(_Fog, float4(turn * 0.55 + _BridgeNow.x * 0.013, 0.37, 0, 0)).r, b = tex2Dlod(_Fog, float4(turn * 0.9 - _BridgeNow.x * 0.021, 0.81, 0, 0)).g;
                return smoothstep(0.42, 0.75, a * 0.55 + b * 0.45) * smoothstep(1.35, 0.35, abs(turn));
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, way = i.world - eye;
                float here = length(way);
                way /= here;
                float per = 1 / max(way.z, 0.05), low = saturate(1 - i.world.y / 1.5), from, to, thick, glow;
                if (_Sheet < 0.5)
                {
                    half c = Clouds(i.world.xy * float2(1, 1.7), 9, 0.010);
                    thick = lerp(0.10, 0.62, smoothstep(0.25, 0.85, c)) * smoothstep(5.5, 0.5, abs(i.world.y - 0.4));
                    from = here; to = here + 20; glow = 0.010;
                }
                else if (_Sheet < 1.5)
                {
                    half c = Clouds(i.world.xy * float2(1, 2.1), 4.5, 0.020);
                    thick = 0.05 + 0.30 * smoothstep(0.40, 0.9, c) * (0.35 + 0.65 * low);
                    from = here; to = here + 2.5 * per; glow = 0.016;
                }
                else
                {
                    // They come out of it from both sides.
                    float x = abs(eye.x + way.x * per * -eye.z);
                    half c = Clouds(i.world.xy * float2(1, 1.8), 3.4, 0.032);
                    thick = 1 - exp(-max(0, x - 1.50 - 0.50 * c) * 1.25);
                    thick = max(thick, 0.20 * smoothstep(0.45, 0.95, c) * low);
                    from = 0; to = -eye.z * per; glow = 0.016;
                }
                half3 haze = HAZE * (1.05 + 0.25 * way.y);
                half3 light = 0;
                for (int k = 0; k < 3; k++)
                {
                    // Lit from inside, and what stands in the lamp's light glows as a whole.
                    float3 off = LAMPS[k] - i.world;
                    light += WARM * _BridgeNow.y * (Hang(eye, way, LAMPS[k], from, to) * glow + thick * 0.17 / (0.8 + dot(off, off)));
                }
                if (_Sheet > 1.5)
                    for (int g = 0; g < 2; g++)
                    {
                        float power = _BridgeGold[g].w;
                        if (power < 0.001) continue;
                        float3 off = _BridgeGold[g].xyz - eye;
                        float along = dot(off, way);
                        float3 miss = eye + way * along - _BridgeGold[g].xyz;
                        float far = length(miss);
                        light += GOLD * power * (0.018 / (far + 0.12) * smoothstep(-0.35, 0.15, miss.y) * exp(-far * 1.1) + 0.27 * Beams(miss.xy) * smoothstep(0.02, 0.2, far) * exp(-far * 1.9));
                    }
                return Over(haze * thick + light, thick);
            }
            ENDCG
        }
    }
}
