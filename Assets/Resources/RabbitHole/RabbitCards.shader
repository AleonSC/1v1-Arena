// A pack of cards that somebody has thrown down the hole, and the streaks of whatever goes by too quickly to be seen.
Shader "Arena/RabbitCards"
{
    Properties { _Near ("1 streaks close by, 0 cards", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "DisableBatching" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rabbit.cginc"

            float _Near, _Falling; // _Falling: metres a second

            // vertex: a corner of a box, -0.5 to 0.5. uv: four dice.
            struct appdata { float4 vertex : POSITION; float4 dice : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 how : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float t = _RabbitNow.x, eye = _RabbitNow.z, a = v.dice.y * TAU + t * 0.1 * (v.dice.z - 0.5), len, d, r;
                float3 q = v.vertex.xyz;
                if (_Near > 0.5)
                {
                    len = 9; d = eye + 0.5 + Mod(v.dice.x * 63 - eye - t * 2, len); r = 3.5 + 6 * sqrt(v.dice.z);
                    q *= float3(0.012, 0.012, 0.3 + _Falling * 0.012);
                }
                else
                {
                    len = 150; d = eye + 8 + Mod(v.dice.x * 1050 - eye * 0.55, len); r = 9.4 * sqrt(v.dice.z);
                    q *= float3(0.34, 0.48, 0.015);
                    float g = t * (1 + v.dice.w * 2) + v.dice.x * 9;
                    q.yz = Turn(q.yz, -g); q.xy = Turn(q.xy, -g * 0.7 - v.dice.y * 6);
                }
                float3 world = float3(q.xy + float2(cos(a), sin(a)) * r + Middle(d), q.z + d - _RabbitNow.y);
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                float away = d - eye;
                o.how = float2(smoothstep(len, len * 0.7, away) * smoothstep(0, _Near > 0.5 ? 1.5 : 4, away) * (_Near > 0.5 ? 0.35 : 0.85), distance(world, _WorldSpaceCameraPos));
                return o;
            }

            half4 frag (v2f i) : SV_Target { return Film(Misty(float3(0.9, 0.82, 0.66), i.how.y), i.how.x); }
            ENDCG
        }
    }
}
