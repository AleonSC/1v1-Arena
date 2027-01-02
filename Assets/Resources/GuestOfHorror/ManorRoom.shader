// The room as its locked camera sees it, out of five pictures that lie on top of each other in one file (Art/GuestOfHorror/pack.js): four kinds of light, which are added
// up here, and how far away everything is, so that whoever walks behind the piano is behind the piano.
Shader "Hidden/Arena/Manor/Room"
{
    Properties
    {
        _Room ("Room", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off ZWrite On ZTest Always

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _Room;
            float4 _Light;  // the evenness, the lamps, the fires, the moon
            float4 _Own;    // 1: the fires burn green, how much brighter a shot makes it, how far away this quad is, how far the depth goes
            float4 _Flame;  // the guest's lighter, and how bright it is

            #define MOST 4.0
            #define ROOT 2.2

            struct appdata { float4 vertex : POSITION; float4 texcoord : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 way : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.way = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz - _WorldSpaceCameraPos;
                return o;
            }

            float3 Sheet(float2 u, float n) { return tex2Dlod(_Room, float4(u.x, (4.0 - n + u.y) * 0.2, 0.0, 0.0)).rgb; }
            float3 Lit(float2 u, float n) { return pow(Sheet(u, n), ROOT) * MOST; }

            struct pixel { float4 color : SV_Target; float depth : SV_Depth; };

            pixel frag(v2f i)
            {
                float2 u = (floor(clamp(i.uv, 0.0005, 0.9995) * float2(427.0, 240.0)) + 0.5) / float2(427.0, 240.0);
                float3 even = Lit(u, 0.0), fire = Lit(u, 2.0);
                fire = lerp(fire, fire.r * float3(0.084, 1.0, 0.254), _Own.x);
                float3 c = even * _Light.x + Lit(u, 1.0) * _Light.y + fire * _Light.z + Lit(u, 3.0) * _Light.w;

                float2 d = Sheet(u, 4.0).rg;
                float far = max(0.1, dot(floor(d * 255.0 + 0.5), float2(256.0, 1.0)) / 65535.0 * _Own.w);
                if (_Flame.w > 0.0)
                {
                    float3 at = i.way * (far / _Own.z), to = _Flame.xyz - (_WorldSpaceCameraPos + at), n = cross(ddy(at), ddx(at));
                    n *= (dot(n, at) > 0.0 ? -1.0 : 1.0) / max(length(n), 1e-6);
                    float l = length(to), q = l / 6.0, cut = saturate(1.0 - q * q * q * q);
                    c += even * float3(13.0, 5.6, 1.5) * (_Flame.w * cut * cut / (pow(l, 1.8) + 0.3) * (0.25 + 0.75 * saturate(dot(n, to) / max(l, 0.01))));
                }
                pixel o;
                o.color = float4(c * _Own.y, 1.0);
                o.depth = saturate((1.0 / far - _ZBufferParams.w) / _ZBufferParams.z);
                return o;
            }
            ENDCG
        }
    }
}
