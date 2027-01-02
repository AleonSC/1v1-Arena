// A mirror of the truck: what its own little camera sees (ShoulderMirrors.cs), the other way round, on slightly dirty glass.
Shader "Arena/Shoulder Mirror"
{
    Properties { _MainTex ("What it shows", 2D) = "black" {}
        _Used ("1: the driver looks into it. For others it only shines", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            sampler2D _MainTex; float _Used;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv.xy; o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; return o; }
            float4 frag(v2f i) : SV_Target
            {
                if (_Used < 0.5) return Out(Around(i.world, reflect(normalize(i.world - _WorldSpaceCameraPos), float3(0.0, 0.0, -1.0)), 0.1) * 0.8, 1.0);
                float2 uv = i.uv, drop = 0.0;
                float film = Noise(uv * 0.7).r * 0.5 + Noise(uv * 2.3).g * 0.5;
                if (RAIN) { float4 n = Noise(uv * float2(1.9, 1.3) + float2(0.0, _ShNow.x * 0.012)); drop = (n.ba - 0.5) * smoothstep(0.55, 0.75, n.g) * 0.10; }
                float3 c = tex2Dlod(_MainTex, float4(float2(1.0 - uv.x, uv.y) + drop, 0.0, 0.0)).rgb;
                c = c * float3(0.93, 0.96, 0.97) + (RAIN ? float3(0.004, 0.008, 0.01) : float3(0.05, 0.036, 0.026)) * film;
                float2 e = min(uv, 1.0 - uv); c *= smoothstep(0.0, 0.025, min(e.x, e.y)) * 0.5 + 0.5;
                return Out(c, 1.0);
            }
            ENDCG
        }
    }
}
