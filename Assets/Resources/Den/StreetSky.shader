// The sky behind the street, the hills and the town further down: Outside.png (Art/Den/outside.py), all the way round. A box that goes along with the street's camera.
Shader "Arena/StreetSky"
{
    Properties { _Main ("All of it", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Street.cginc"

            sampler2D _Main;

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.way = p - _WorldSpaceCameraPos;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 way = float2(atan2(i.way.x, i.way.z), atan2(i.way.y, length(i.way.xz))) * 57.29578;
                float2 at = (way - ROUND.xz) / (ROUND.yw - ROUND.xz);
                half4 tex = tex2Dlod(_Main, float4(at.x, clamp(at.y, 0.002, 0.998), 0, 0));
                // Alpha is how much of it stays as it is. Stars twinkle, and the drive-in flickers.
                float t = _Time.y;
                half star = 0.65 + 0.35 * sin(t * 3.1 + way.x * 9 + way.y * 7), film = 0.74 + 0.26 * sin(t * 6.1 + way.x * 0.3 + 2.4 * sin(t * 2.3 + way.x * 0.2));
                half3 c = Lin(tex.rgb) * lerp(way.y > 2 ? star : film, 1, tex.a);
                return half4(lerp(c, half3(0.0052, 0.0091, 0.0497), smoothstep(ROUND.w - 12, ROUND.w, way.y)), 1); // the picture ends up there
            }
            ENDCG
        }
    }
}
