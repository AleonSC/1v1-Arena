// Whatever moves: the gods, what they hold, the goose, and the planets with everybody on them.
Shader "Arena/Gods"
{
    Properties
    {
        _Main ("Texture", 2D) = "gray" {}
        _Look ("x: light of its own, y: how much of the room's it gets, z: how much the texture slides, w: stretches with the hallway", Vector) = (0, 1, 0.4, 0)
        _Cell ("Moves the texture: which face they make", Vector) = (0, 0, 0, 0)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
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
            #include "Gods.cginc"

            sampler2D _Main;
            float4 _Look, _Cell;
            half4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; half3 light : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                half3 n = UnityObjectToWorldNormal(v.normal);
                half3 c = Lamps(p, n) * _Look.y + _Look.x + DARK + Suns(p, n);
                if (_Look.w > 0) p = Stretch(p);
                o.pos = Snap(mul(UNITY_MATRIX_VP, float4(p, 1)));
                o.uv = Slide(v.uv + _Cell.xy, o.pos.w, _Look.z);
                // Alpha: 1 is lit like everything else, 0 shines by itself
                o.light = v.color.rgb * _Tint.rgb * lerp(half3(1.25, 1.2, 1.1), c, v.color.a);
                return o;
            }

            half4 frag (v2f i) : SV_Target { return Out(Old(tex2D(_Main, i.uv.xy / i.uv.z).rgb) * i.light, 1); }
            ENDCG
        }
    }
}
