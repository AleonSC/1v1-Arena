// Neon signs over the street, and the things that glow by themselves: the EMP's display is ShoulderScreen.
// The picture: red is the tubes, green the light round them. Colour: the letters'. uv.zw: the frame's colour as a turn, how it flickers.
Shader "Arena/Shoulder Neon"
{
    Properties { _MainTex ("Signs", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+30" "DisableBatching" = "True" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            sampler2D _MainTex;
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v) { v2f o; o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz; o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0)); o.color = v.color; o.uv = v.uv; return o; }
            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv.xy);
                float3 c = Paint(i.color.rgb), rim = Paint(saturate(abs(frac(i.uv.z + float3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0));
                float on = i.uv.w > 0.8 ? step(0.35, Noise0(float2(_ShNow.x * 0.31, i.uv.z)).b) : 1.0;
                float3 light = (c * (t.r * 7.5 + t.g * 1.5) + rim * (t.b * 5.0 + t.g * 0.2)) * lerp(0.12, 1.0, on) + saturate(t.r * 2.0 - 1.0) * on * 0.9;
                return Out(Hazy(0.004 + light, i.world), 1.0);
            }
            ENDCG
        }
    }
}
