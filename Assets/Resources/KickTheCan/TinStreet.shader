// The street, out of clay. Its light is already in its colours (Art/KickTheCan/street.py); what's added here is what's too small for that: lumps, and the prints of fingers.
Shader "Arena/TinStreet"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Tin.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float4 paint : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz; o.normal = v.normal;
                o.paint = float4(Real(v.color.rgb) * 2.5, floor(v.color.a * 255 / 20 + 0.5));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float kind = floor(i.paint.w + 0.5); float3 c = i.paint.rgb, was = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                if (kind == 4) return half4(Film(c), Sharp(i.world)); // a lit window
                // The road was rolled out, and is bumpier the longer one looks at it
                float lump, high = Lumps(i.world * (kind == 2 ? 0.8 : 0.62), Grain(i.world), lump); float3 n = Dented(was, i.world, high, kind == 2 ? 1.5 : 1.35);
                // Its light was worked out as if it were flat: a bit more of that on what's turned to the lamp, a bit less on what isn't
                float3 lamp = normalize(_TinSun.xyz + float3(0, 0.35, 0) + view * 0.35);
                c *= clamp((dot(n, lamp) + 0.55) / (max(dot(was, lamp), -0.1) + 0.55), 0.45, 1.6) * (0.82 + 0.36 * lump);
                c += c * pow(saturate(dot(n, normalize(view + _TinSun.xyz))), 20) * 0.55;
                return half4(Film(Air(c, i.world)), Sharp(i.world));
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
