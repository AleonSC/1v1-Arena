// The sky, on a dome that goes along with every camera.
Shader "Arena/SkateSky"
{
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + vertex.xyz * 700, 1));
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 way = normalize(i.way);
                // Below the horizon there's only snow, in case there's a gap in it somewhere.
                half3 c = Sky(way, 0);
                // Northern lights come and go in folds, stars don't.
                float along = atan2(way.x, way.z);
                c *= 1 + _SkateUnder.w * saturate(c.g * 6 - c.r * 7) * sin(along * 9 + sin(way.y * 7 + _Time.y * 0.31) * 1.6 - _Time.y * 0.55) * sin(along * 23 + _Time.y * 0.8);
                return Out(Calm(lerp(c, _SkateUnder.rgb, smoothstep(-0.03, -0.12, way.y))), 1);
            }
            ENDCG
        }
    }
}
