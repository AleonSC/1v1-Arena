// SPRAY RUSH as it's being sprayed. The picture says when each spot gets its paint, how thick, and whose word it's in (Letters.cs).
Shader "Spray Intro/Title"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "../../Assets/Resources/Spray/Spray.cginc"

            sampler2D _Letters; // red: when (0 to 1 through its word), green: how thick, blue: 0 red's or 1 blue's, alpha: the shade round it
            float4 _Now;        // how far red's word is and how far blue's, from 0 to 1 and on; z: the beat, w: all of it, 0 to 1
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord.xy; return o; }

            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2D(_Letters, i.uv);
                float who = step(0.5, t.b), age = (who < 0.5 ? _Now.x : _Now.y) - t.r * 1.25;
                float on = smoothstep(0.0, 0.012, age);
                float2 at = i.uv * float2(16.0, 9.0);
                float wide = tex2D(_SprayNoise, at * 0.11).r - 0.5, fine = tex2D(_SprayNoise, at * 0.33 + 0.2).g - 0.5;
                float passes = 0.5 + 0.5 * sin((at.y * 2.3 + at.x * 0.35 + wide * 1.6) * 6.28318);
                float a = saturate(t.g * (1.0 + 0.25 * fine)), hot = saturate(0.10 + 0.16 * passes + 0.55 * wide + 0.25 * saturate(t.g * 1.4 - 0.5));
                float3 paint = who < 0.5 ? lerp(RED, REDHOT, hot * 0.35) : lerp(BLUE, BLUEHOT, hot * 0.45);
                float fresh = exp(-max(age, 0.0) * 16.0);
                float3 c = paint * SHINE * (0.10 + 0.24 * hot + 0.35 * fresh + 0.22 * _Now.z);
                float4 o = SprayOut(c);
                a *= on * _Now.w;
                float dark = t.a * on * _Now.w * 0.62;
                return float4(o.rgb * a, saturate(a + dark * (1.0 - a)));
            }
            ENDCG
        }
    }
    Fallback Off
}
