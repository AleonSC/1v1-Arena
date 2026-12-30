// The fire under a lander: strips of tissue paper with a fan and a torch behind them.
Shader "Arena/Lunar Fire"
{
    Properties { _Burn ("How hard, its own number, seconds", Vector) = (1, 0, 0, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Burn;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 color : TEXCOORD0; float2 along : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float t = saturate(-p.y / 3.2), turn = atan2(p.z, p.x), now = _Burn.z;
                p.xz *= 1.0 + 0.20 * t * sin(now * 21.0 + t * 9.0 + turn * 3.0 + _Burn.y);
                p.xz += float2(sin(now * 17.0 + t * 7.0 + turn * 2.0), cos(now * 19.0 + t * 8.0 + turn * 3.0)) * 0.16 * t;
                p.y *= 1.0 + 0.12 * sin(now * 27.0 + turn * 5.0 + _Burn.y);
                o.pos = UnityObjectToClipPos(float4(p, 1.0));
                o.color = v.color;
                o.along = float2(t, turn);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 c = i.color.rgb * i.color.rgb;
                // The torch is at the top
                float torch = exp(-i.along.x * 2.4) * (0.4 + 0.6 * _Burn.x);
                c = c * (0.80 + 1.15 * torch) + float3(1.0, 0.55, 0.18) * c.g * 0.8 * torch;
                c = c * (1.0 + c * 0.06) / (1.0 + c * 0.42);
                c = LinearToGammaSpace(c) * (1.0 + 0.25 * i.color.g * torch);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
