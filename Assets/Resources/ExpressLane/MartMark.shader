// What only the game shows: the spots to pay at, and the signs over what's still on a list. And the fridges' glass.
Shader "Arena/MartMark"
{
    Properties
    {
        _Main ("Pictures", 2D) = "white" {}
        _Cell ("The picture on the sheet: size and place", Vector) = (0.125, 0.1666, 0, 0)
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Kind ("0 a spot on the floor, 1 a badge, 2 a ring on the floor, 3 glass", Float) = 0
        _How ("Seconds, how full or how ready, wide, long", Vector) = (0, 0, 2.7, 2.5)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Main;
            float4 _Cell, _How;
            half4 _Color;
            float _Kind;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 Send(half3 c, half a)
            {
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return half4(c, a);
            }

            half4 frag (v2f i) : SV_Target
            {
                if (_Kind > 2.5)
                {
                    half away = 1 - abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                    half streak = smoothstep(0.55, 0.62, frac(dot(i.world, float3(0.7, 0.45, 0.7)))) * 0.06;
                    return Send(half3(0.88, 0.95, 1), 0.07 + streak + 0.45 * away * away * away);
                }
                float2 p = i.uv * 2 - 1;
                if (_Kind < 0.5)
                {
                    // A frame with arrows running to the counter in it, once there's something to pay for.
                    float2 size = _How.zw * 0.5, q = abs(p * size);
                    float edge = min(size.x - q.x, size.y - q.y), soft = max(fwidth(edge), 0.004);
                    half frame = smoothstep(0.02 - soft, 0.02, edge) * smoothstep(0.10 + soft, 0.10, edge);
                    float run = frac((p.y * size.y - q.x * 0.55) / 0.62 + _How.x * 1.4);
                    half arrows = smoothstep(0.06, 0.06 + soft * 2, run) * smoothstep(0.36 + soft * 2, 0.36, run) * step(0.22, edge) * step(q.x, 0.62);
                    half a = frame * lerp(0.35, 1, _How.y) + (arrows * 0.75 + 0.14) * _How.y * step(0.10, edge);
                    return Send(lerp(half3(1, 1, 1), _Color.rgb, 0.25 + 0.75 * _How.y), saturate(a) * _Color.a * smoothstep(0, 0.02, edge));
                }
                float r = length(p), w = max(fwidth(r), 0.004);
                if (_Kind > 1.5) // a ring round something on the floor
                {
                    half a = smoothstep(0.62, 0.62 + w, r) * smoothstep(1 - w, 1 - 2 * w, r) + 0.18 * step(r, 0.62);
                    return Send(_Color.rgb, a * _Color.a);
                }
                // A badge: the picture on white, a rim in the player's colour, and a tip that points down.
                float2 b = float2(p.x, (p.y - 0.16) / 0.84);
                r = length(b); w = max(fwidth(r), 0.004);
                half disc = smoothstep(1, 1 - w, r), tip = step(p.y, -0.40) * step(abs(p.x), (p.y + 1) * 0.62);
                half4 pic = tex2D(_Main, (b / 1.36 * 0.5 + 0.5) * _Cell.xy + _Cell.zw);
                half inside = smoothstep(0.84, 0.84 - w, r);
                half3 c = lerp(_Color.rgb, lerp(half3(0.99, 0.97, 0.93), pic.rgb, pic.a), inside);
                return Send(c, max(disc, tip) * _Color.a);
            }
            ENDCG
        }
    }
}
