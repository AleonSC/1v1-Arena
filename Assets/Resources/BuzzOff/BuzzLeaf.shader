// What is cut out of a picture: fir needles, dust and wadding; and the rug, whose pile is a stack of sheets with holes.
Shader "Arena/BuzzLeaf"
{
    Properties
    {
        _Main ("Picture, or the rug's pattern", 2D) = "gray" {}
        _Cut ("The rug: how high every thread is", 2D) = "white" {}
        _Light ("The rug: the light on it", 2D) = "white" {}
        _Look ("0 needles, 1 fluff, 2 the rug", Vector) = (0, 0, 0, 0)
        _Team ("Colour", Color) = (1, 1, 1, 1)
        _Spot ("Its place in the light of the air, if it moves", Vector) = (-1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Buzz.cginc"

            sampler2D _Main, _Cut, _Light;
            half4 _Look, _Team;
            float4 _Spot;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half3 fog : TEXCOORD3; half4 color : COLOR; half3 light : TEXCOORD4; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                // Needles tremble where the rotors blow, and stir a little by themselves.
                if (_Look.x < 0.5)
                {
                    float3 stir = sin(_BuzzMood.y * 1.3 + o.world * 1.7) * 0.012;
                    for (int k = 0; k < 2; k++)
                    {
                        float3 to = o.world - _BuzzBall[k].xyz; float far = dot(to, to);
                        stir += (to * rsqrt(far + 1e-4) * 0.10 + sin(_BuzzMood.y * 34 + o.world.yzx * 9) * 0.035) * saturate(1 - far * 0.28);
                    }
                    o.world += stir * v.uv.y;
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.uv, v.uv1);
                o.color = half4(Pick(v.color.rgb) * Pick(_Team.rgb), v.color.a);
                float3 to = _WorldSpaceCameraPos - o.world;
                o.fog = Fog(-to);
                // Light gets through needles: what counts is what comes from all round, and most from above.
                float u = _Spot.x < 0 ? v.uv1.x : _Spot.x;
                float3 n = dot(o.normal, to) < 0 ? -o.normal : o.normal;
                o.light = _Look.x < 1.5 ? AirAt(u, normalize(n + float3(0, 0.6, 0))) * 0.75 + AirAt(u, float3(0.577, 0.577, 0.577)) * 0.2 + AirAt(u, float3(-0.577, -0.577, -0.577)) * 0.2 : 0;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 tex = tex2D(_Main, i.uv.xy);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal), paint, light;
                if (dot(n, view) < 0) n = -n;
                if (_Look.x > 1.5)
                {
                    float2 at = i.world.xz / 1.6;
                    half4 pile = tex2D(_Cut, at);
                    float up = i.color.a;
                    // Where a drone hovers, the pile lies down.
                    float press = 0;
                    for (int k = 0; k < 2; k++) { float3 to = i.world - _BuzzBall[k].xyz; press += saturate(1 - dot(to.xz, to.xz) * 0.9) * saturate(1.6 - to.y * -1.1); }
                    clip(up < 0.05 ? 1 : pile.a - up * (0.82 + press * 0.5) - 0.04);
                    paint = Lin(tex.rgb) * (0.55 + 0.9 * Lin(pile.rgb).g * 2);
                    light = Light(tex2D(_Light, i.uv.xy)) * lerp(0.35, 1.12, up);
                    n = float3(0, 1, 0);
                }
                else
                {
                    clip(tex.a - 0.42);
                    paint = Lin(tex.rgb) * i.color.rgb * (_Look.x > 0.5 ? 1 : 1.25);
                    light = i.light;
                }
                half3 glint, lamps = Lamps(i.world, n, view, half2(0.3, 0.1), glint);
                light *= Shade(i.world, n);
                return Out(Calm(Air(paint * (light + lamps * 0.9) + glint * 0.2, i.world, i.fog)), 1);
            }
            ENDCG
        }
    }
    Fallback "Transparent/Cutout/VertexLit"
}
