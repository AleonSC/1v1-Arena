// Whoever and whatever moves, the way a PlayStation did it: light only at the corners, corners that jump from pixel to pixel, and textures that don't know
// about distance. On the film are amounts of light, whatever colour space the project has.
Shader "Hidden/Arena/Manor/Cast"
{
    Properties
    {
        _Skin ("Skin", 2D) = "white" {}
        _Tint ("Tint, and how much of it is there", Vector) = (1, 1, 1, 1)
        _Add ("Light of its own", Vector) = (0, 0, 0, 0)
        _Flat ("1: a big flat thing, that keeps to the rules of perspective", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"

            sampler2D _Skin;
            float4 _Tint, _Add;
            float _Flat;
            float4 _ManorAt[5], _ManorGlow[5], _ManorEven; // five lights: where, and how far they go. The evenness, and half of how many pixels there are
            float4 _ManorHalf;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 texcoord : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; float3 lit : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 w = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz, n = normalize(mul((float3x3)unity_ObjectToWorld, v.normal) + float3(0.0, 1e-5, 0.0));
                float3 c = _ManorEven.rgb * (1.0 + 0.35 * n.y);
                for (int i = 0; i < 5; i++)
                {
                    float3 d = _ManorAt[i].xyz - w;
                    float l = max(length(d), 0.001), q = l / _ManorAt[i].w, f = max(0.0, 1.0 - q * q * q * q);
                    c += _ManorGlow[i].rgb * (f * f / (l * l + 0.6) * (0.25 + 0.75 * max(0.0, dot(n, d / l))));
                }
                o.lit = c;
                float4 p = UnityObjectToClipPos(v.vertex);
                if (_Flat < 0.5 && p.w > 0.0) p.xy = floor(p.xy / p.w * _ManorHalf.xy + 0.5) / _ManorHalf.xy * p.w;
                float k = _Flat > 0.5 ? 1.0 : max(p.w, 0.01);
                o.pos = p;
                o.uv = float3(v.texcoord.xy * k, k);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float4 t = tex2Dlod(_Skin, float4(i.uv.xy / i.uv.z, 0.0, 0.0));
                if (t.a < 0.5) discard;
                float2 q = fmod(floor(i.pos.xy), 4.0);
                if (fmod(q.x * 2.0 + q.y * 3.0 + fmod(q.x + q.y, 2.0) * 4.0, 8.0) / 8.0 >= _Tint.w) discard;
                return float4(pow(t.rgb, 2.2) * i.lit * _Tint.rgb + _Add.rgb, 1.0);
            }
            ENDCG
        }
    }
}
