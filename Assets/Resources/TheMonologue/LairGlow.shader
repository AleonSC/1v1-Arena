// Light one can see: beams, cones, the hot ends of things. It is added to what is behind it.
//   _Kind.x: 0 = a beam (u along it, v across), 1 = a round glow, 2 = a cone (u from its tip, v across)
Shader "Arena/LairGlow"
{
    Properties
    {
        _Tint ("Colour, and how strong", Color) = (1, 0.1, 0.05, 1)
        _Kind ("Kind, how hot the middle is, how it flows, -", Vector) = (0, 1, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Lair.cginc"
            half4 _Tint;
            float4 _Kind;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            half4 frag (v2f i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                half3 c = Lin(_Tint.rgb);
                half a;
                if (_Kind.x < 0.5)
                {
                    float v = abs(p.y), wave = 0.88 + 0.12 * sin(i.uv.x * 60 - _Time.y * 70 * _Kind.z);
                    a = exp(-v * v * 9) * (1 - v) * 0.55 * wave;
                    half core = smoothstep(0.24, 0.10, v) * _Kind.y;
                    return Over((c * a + lerp(c, 1, 0.75) * core) * _Tint.a, 0.08);
                }
                if (_Kind.x < 1.5) { a = saturate(1 - length(p)); return Over((c * a * a + _Kind.y * smoothstep(0.75, 1, a)) * _Tint.a, 0.08); }
                a = saturate(1 - i.uv.x) * saturate(1 - abs(p.y) / max(i.uv.x, 0.02));
                return Over(c * a * _Tint.a, 0.08);
            }
            ENDCG
        }
    }
    Fallback Off
}
