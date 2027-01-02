// What's inside a portal (_Kind 0) and the black hole (_Kind 1). The mesh's texture coordinates are the spot on the disc.
Shader "Arena/HockeySwirl"
{
    Properties
    {
        _Tint ("Colour", Color) = (1, 0.5, 0.1, 1)
        _Kind ("Portal or black hole", Float) = 0
        _Open ("How far open, 0 to 1", Float) = 1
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
            #include "Hockey.cginc"

            half4 _Tint;
            float _Kind, _Open;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float r = length(i.uv), a = atan2(i.uv.y, i.uv.x), t = _Time.y;
                half3 tint = Lin(_Tint.rgb), c;
                if (_Kind < 0.5)
                {
                    float arms = sin(a * 3 + 9 * r - t * 7) * 0.5 + 0.5, fine = sin(a * 7 - 16 * r - t * 5) * 0.5 + 0.5;
                    float fire = pow(arms, 2.2) * smoothstep(0.05, 0.75, r) + 0.35 * fine * smoothstep(0.35, 0.95, r);
                    c = tint * (0.03 + 1.5 * fire + 1.8 * smoothstep(0.72, 1.0, r)) + 0.7 * pow(arms, 7) * smoothstep(0.3, 0.9, r);
                    c *= smoothstep(1.04 - _Open, 1.1 - _Open, 1 - r * 0.0 - (1 - _Open) * r) ;
                }
                else
                {
                    // Matter going round and in: faster nearer the middle, hidden behind the edge of no return.
                    float w = a + 5.2 / (r + 0.18) - t * 3.2;
                    float bands = sin(w * 2) * 0.5 + 0.5, dust = sin(w * 5 + r * 22) * 0.5 + 0.5;
                    float hot = smoothstep(0.24, 0.34, r) * smoothstep(1.02, 0.42, r);
                    half3 far = tint, near = half3(1, 0.62, 0.22);
                    c = lerp(near, far, smoothstep(0.28, 0.8, r)) * hot * (0.25 + 1.5 * bands * bands + 0.6 * dust * dust);
                    c += half3(1, 0.85, 0.6) * 2.6 * exp(-pow((r - 0.275) * 34, 2));
                    c *= _Open;
                }
                return Out(Calm(c), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
