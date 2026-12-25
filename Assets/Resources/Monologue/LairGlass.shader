// The glass of the tubes, and the water at the bottom of it all.
Shader "Arena/LairGlass"
{
    Properties { _Water ("Is water", Float) = 0 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Lair.cginc"
            float _Water;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half3 color : COLOR; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = Pick(v.color.rgb);
                return o;
            }
            float Waves(float2 p, float t) { return sin(p.x * 2.1 + t) + sin(p.y * 2.7 - t * 1.2 + p.x) + sin((p.x + p.y) * 4.3 + t * 1.7) * 0.5; }
            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 air = AirLight(i.world);
                half a;
                half3 c;
                if (_Water > 0.5)
                {
                    float t = _Time.y;
                    bool top = n.y > 0.5;
                    float2 at = top ? i.world.xz : i.world.xy * float2(1, 1.6);
                    float w = Waves(at, t * 1.4), web = pow(saturate(1 - abs(w) * 0.55), 5); // the net of light one sees in pools
                    float deep = top ? 0 : saturate((-0.9 - i.world.y) / 2.8);
                    c = i.color * (air * 0.5 + 0.10) * lerp(1, 0.25, deep) + half3(0.35, 0.9, 1) * web * (top ? 0.20 : 0.10 * (1 - deep));
                    a = top ? 0.55 : lerp(0.42, 0.80, deep);
                    if (!top) c += half3(0.5, 0.95, 1) * smoothstep(-1.0, -0.9, i.world.y + 0.02 * w) * 0.35; // its edge
                    c = c * a + pow(1 - abs(dot(n, view)), 4) * 0.15;
                }
                else
                {
                    // Glass shows mostly at its sides, and where a lamp is in it.
                    half edge = pow(1 - abs(dot(n, view)), 2.5);
                    half streak = smoothstep(0.985, 1, dot(reflect(-view, n), normalize(half3(0.5, 0.25, -0.8)))) + 0.4 * smoothstep(0.97, 1, dot(reflect(-view, n), normalize(half3(-0.62, 0.1, -0.77))));
                    c = (air * 0.5 + 0.06) * (half3(0.75, 0.95, 1) * edge * 0.75 + streak * 0.35);
                    a = edge * 0.35 + 0.03;
                }
                return Out(Calm(c), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
