// All planets of Big Crunch in one mesh of squares that always look at the camera. Where each of them is and what colour it has comes in two
// pictures with one dot per planet (CrunchView.cs), so the mesh itself never changes.
// TEXCOORD0: which corner, and which dot. TEXCOORD1: how large it is, and a number of its own.
Shader "Arena/Crunch/Ball"
{
    Properties
    {
        _At ("Where, and how hot", 2D) = "black" {}
        _Tone ("Colour", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "Queue" = "AlphaTest" "RenderType" = "TransparentCutout" }
        Cull Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Crunch.cginc"

            sampler2D _At, _Tone;
            float4 _Lens; // 1 / tan of half the camera's angle, and how many dots high the film is

            struct appdata { float4 vertex : POSITION; float4 corner : TEXCOORD0; float4 own : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 at : TEXCOORD0; float4 color : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 at = tex2Dlod(_At, float4(v.corner.zw, 0.0, 0.0));
                float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                float away = mul(UNITY_MATRIX_VP, float4(at.xyz, 1.0)).w, dot1 = 2.0 * away / (_Lens.x * _Lens.y); // a dot of the film, there
                float size = max(v.own.x, dot1 * 0.8), wide = size + dot1 * 0.7;
                o.pos = mul(UNITY_MATRIX_VP, float4(at.xyz + (right * v.corner.x + up * v.corner.y) * wide, 1.0));
                if (at.y < -500.0) o.pos = float4(9.0, 9.0, 9.0, 1.0); // inside a black hole
                o.at = float4(v.corner.xy * wide / size, v.own.y, size / dot1);
                o.color = float4(tex2Dlod(_Tone, float4(v.corner.zw, 0.0, 0.0)).rgb, at.w);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 p = i.at.xy;
                float r = length(p), a = saturate((1.0 - r) * i.at.w + 0.5), seed = i.at.z;
                clip(a - 0.03);
                float3 n = float3(p, sqrt(saturate(1.0 - r * r)));
                float l = max(0.0, dot(n, normalize(float3(-0.45, 0.7, 0.55)))), b = Noise(float2(p.y * 5.0 + seed * 40.0, p.x * 1.5 + seed * 9.0));
                float3 k = i.color.rgb * i.color.rgb * 0.75 + i.color.rgb * 0.25;
                float3 c = k * 1.55 * (0.75 + 0.5 * b) * (l * 1.15 + 0.16) + k * pow(1.0 - n.z, 2.5) * 0.4;
                return float4(c * (1.0 + i.color.a * 1.6) * a, a);
            }
            ENDCG
        }
    }
}
