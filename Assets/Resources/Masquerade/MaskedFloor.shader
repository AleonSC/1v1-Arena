// The dance floor: polished wood and brass over the mirrored room (MaskedDeep, MaskedMirror), with everybody's shadow on it.
Shader "Arena/MaskedFloor"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Look ("Smoothness, metal", Vector) = (0.6, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-17" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Offset 0, -2 // only just in front of what MaskedDepth drew, however this machine rounds
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Masked.cginc"

            sampler2D _Main;
            half4 _Look;
            float4 _MaskedFeet[32];   // everybody: x, z, how wide, how dark
            float4 _MaskedShades[32]; // which way their shadow falls, how long it is

            struct appdata { float4 vertex : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = float4(v.uv, v.uv1);
                o.color = Pick(v.color.rgb);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half4 tex = tex2D(_Main, i.uv.xy);
                // Calmer than the texture was painted: the guests have to stand out.
                half3 paint = min(lerp(half3(0.2, 0.2, 0.2), Lin(tex.rgb), 0.62) * 4.6 * i.color, 0.95);
                half metal = _Look.y;
                float2 p = i.world.xz;
                half near = 1, cast = 1;
                for (int k = 0; k < 32; k++)
                {
                    float2 to = p - _MaskedFeet[k].xy;
                    if (dot(to, to) > 11) continue; // too far away to matter: most are
                    float wide = _MaskedFeet[k].z;
                    near *= 1 - _MaskedFeet[k].w * 0.75 * exp(-dot(to, to) / (wide * wide));
                    float t = saturate(dot(to, _MaskedShades[k].xy) / _MaskedShades[k].z);
                    float2 off = to - _MaskedShades[k].xy * _MaskedShades[k].z * t;
                    wide *= 0.75 + 0.55 * t;
                    cast *= 1 - _MaskedFeet[k].w * (0.5 - 0.34 * t) * exp(-dot(off, off) / (wide * wide));
                }
                half3 light = Baked(i.uv.zw, i.world, half3(0, 1, 0)) * max(near * cast, 0.12);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half facing = saturate(view.y);
                half gloss = saturate(_Look.x * (0.55 + 0.9 * tex.a));
                half mirror = (0.05 + 0.13 * gloss + 0.7 * pow(1 - facing, 3)) * (0.5 + 0.5 * near);
                half3 c = paint * light * (1 - 0.6 * metal);
                // Brass: what it mirrors, in its own colour.
                c += metal * paint * Around(i.world, reflect(-view, float3(0, 1, 0)), 3) * 0.8 * near;
                #ifdef UNITY_COLORSPACE_GAMMA
                mirror = pow(mirror, 0.4545) * 0.5;
                #endif
                return Out(Calm(c) * (1 - mirror), 1 - mirror);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
