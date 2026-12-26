// Whatever is seen through: smoke, steam and spray (sort 0), rubber and oil on the road (1, 2), the shade under a car (3), rain (4).
// uv from -1 to 1 across it, uv2.x which sort, uv2.y a number of its own. Smoke and rain turn to the camera: see Facing and Streak.
Shader "Getaway/Haze"
{
    Properties { _Tint ("Colour", Vector) = (1, 1, 1, 1) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            float4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 made : TEXCOORD1; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 uv : TEXCOORD1; float4 color : COLOR; float3 light : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                float3 mid = o.world;
                if (v.made.x < 0.5) o.world = Facing(mid, v.normal, v.uv);
                else if (v.made.x > 3.5) o.world = Streak(mid, v.normal, v.made.y, v.uv);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.uv = float4(v.uv, v.made);
                o.color = v.color;
                o.light = HazeLight(mid);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = i.uv.xy;
                float kind = floor(i.uv.z + 0.5), own = i.uv.w, r = length(q), a = 0.0, far = length(i.world - _WorldSpaceCameraPos);
                float3 c = Pick(i.color.rgb) * Pick(_Tint.rgb), light = i.light;
                if (kind < 0.5)
                {
                    float puff = Fbm(float3(q * 1.5 + own * 17.0, own * 9.0 + _GetTime.x * 0.12));
                    a = smoothstep(1.0, 0.25, r + (puff - 0.5) * 0.9) * (0.55 + 0.6 * puff);
                    light *= 0.75 + 0.5 * puff - 0.25 * q.y;
                    a *= saturate((far - 0.8) * 0.7);
                }
                else if (kind < 1.5) { a = smoothstep(1.0, 0.55, abs(q.x)) * (0.65 + 0.5 * Noise(i.world * 3.0)); light = light * 0.5 + 0.02; }
                else if (kind < 2.5) // oil: black, with colours in it
                {
                    float edge = r + (Noise(float3(q * 2.6 + own * 11.0, own)) - 0.5) * 0.55;
                    a = smoothstep(0.98, 0.86, edge) * 0.94;
                    float3 v = normalize(_WorldSpaceCameraPos - i.world), rv = reflect(-v, normalize(float3((Noise(float3(q * 4.0, own)) - 0.5) * 0.14, 1.0, (Noise(float3(q * 4.0, own + 5.0)) - 0.5) * 0.14)));
                    float bands = Noise(float3(q * 2.2, own * 3.0)) * 3.0 + edge * 2.0;
                    float3 film = 0.5 + 0.5 * cos(6.28318 * (bands + float3(0.0, 0.33, 0.67)));
                    c = float3(1.0, 1.0, 1.0); light = float3(0.004, 0.004, 0.006) + (Heaven(rv) + StreetLight(i.world.xz + rv.xz * 9.0).rgb * 0.35) * (0.10 + 0.9 * pow(1.0 - saturate(v.y), 4.0)) + film * (0.05 + 0.10 * StreetLight(i.world.xz).rgb) * smoothstep(0.25, 0.8, edge);
                }
                else if (kind < 3.5) { float2 d = max(abs(q) - float2(0.45, 0.62), 0.0) / float2(0.55, 0.38); a = saturate(1.0 - length(d)); a = a * a * (3.0 - 2.0 * a); c = float3(0.0, 0.0, 0.0); }
                else { a = saturate(1.0 - abs(q.x)) * saturate(1.0 - abs(q.y)) * saturate((far - 1.0) * 0.5); light = light * 1.2 + 0.05; }
                a *= i.color.a * _Tint.a;
                float4 air = kind > 0.5 && kind < 3.5 ? Air(i.world) : float4(0.0, 0.0, 0.0, 1.0);
                float3 seen = GetOut(c * light * air.a + air.rgb, 1.0).rgb;
                return float4(seen * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
