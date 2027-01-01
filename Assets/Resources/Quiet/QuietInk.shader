// Words on the floor: the rings round every sound, what it says on a board that creaks, and the spot where a throw will land.
Shader "Arena/Quiet Ink"
{
    Properties
    {
        _Words ("Words", 2D) = "black" {}
        _Ink ("Ink, and how much of it", Vector) = (1, 1, 1, 1)
        _Word ("Which, how often, 1 if it needs light", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -4, -4
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Quiet.cginc"
            sampler2D _Words;
            float4 _Ink, _Word;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = float2(v.uv.x * _Word.y, (31.0 - _Word.x + 0.02 + 0.96 * v.uv.y) / 32.0); // the first word is the topmost
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float a = tex2D(_Words, i.uv).r;
                float3 c = _Ink.rgb;
                if (_Word.z > 0.5) c *= QuietLit(i.world, float3(0.0, 1.0, 0.0), -1.0) + QuietHeard(i.world);
                return QuietOut(c, min(1.0, a * _Ink.a * 1.3));
            }
            ENDCG
        }
    }
}
