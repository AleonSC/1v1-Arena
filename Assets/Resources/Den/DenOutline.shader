// The golden line round what somebody can use in the living room. Driven by DenOutline.cs, which switches itself off if this can't run.
//   0: what of it can be seen, as a flat shape. Things that were baked into a larger part of the room are cut out of that by a box.
//   1: the line round that shape, on top of the finished picture
Shader "Hidden/Arena/DenOutline"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "black" {}
        _Gold ("The line", Color) = (1, 0.847, 0.290, 1)
    }

    CGINCLUDE
    #include "UnityCG.cginc"
    ENDCG

    SubShader
    {
        ZWrite Off ZTest Always

        Pass
        {
            Cull Back
            BlendOp Max
            Blend One One

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4x4 _DenLineInto;               // from the scene to where the box was measured
            float4 _DenLineMid, _DenLineHalf;    // the box, or if w is 1 a disc that's x wide and y high
            float4 _DenLineWhich;                // red: what they stand at, green: what they point at

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 at : TEXCOORD0; // w: how far ahead of the camera
            };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.at.xyz = mul(_DenLineInto, float4(mul(unity_ObjectToWorld, v.vertex).xyz, 1)).xyz;
                o.at.w = o.pos.w;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float steep = fwidth(i.at.w); // seen from the side, one dot of it is a long way deep
                float3 off = abs(i.at.xyz - _DenLineMid.xyz);
                if (_DenLineHalf.w > 0.5) clip(min(_DenLineHalf.x - length(off.xz), _DenLineHalf.y - off.y));
                else clip(_DenLineHalf.xyz - off);
                // Something may be in front of it. Both pictures are the same way up, whichever way that is, so its own dot is the one to look at.
                float seen = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.pos.xy / _ScreenParams.xy));
                clip(seen + 0.010 + 0.004 * i.at.w + min(steep * 1.5, 0.15) - i.at.w);
                return _DenLineWhich;
            }
            ENDCG
        }

        Pass
        {
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag

            sampler2D _MainTex, _DenLineShape;
            float4 _MainTex_TexelSize;
            half4 _Gold;
            float4 _DenLineOn; // how far each of the two has come up, 0 to 1

            half4 frag (v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
                #endif
                half4 c = tex2D(_MainTex, i.uv);
                half2 inside = tex2Dlod(_DenLineShape, float4(uv, 0, 0)).rg, on = _DenLineOn.xy, lines = 0;
                float2 dot1 = abs(_MainTex_TexelSize.xy) * (_MainTex_TexelSize.w / 900.0); // it's as thick on every screen
                for (int r = 1; r <= 5; r++)
                {
                    float far = r * 0.95;
                    half2 most = saturate(on * 1.5) * (1 - smoothstep(1.3 + 1.9 * on, 2.9 + 1.9 * on, far));
                    for (int k = 0; k < 16; k++)
                    {
                        float a = (k + 0.5 * (r % 2)) * 0.39269908;
                        lines = max(lines, tex2Dlod(_DenLineShape, float4(uv + float2(cos(a), sin(a)) * far * dot1, 0, 0)).rg * most);
                    }
                }
                // A crack with the thing on both sides of it is no edge.
                float2 near = dot1 * 2.0;
                for (int n = 0; n < 4; n++)
                {
                    float a = n * 0.78539816;
                    float2 to = float2(cos(a), sin(a)) * near;
                    inside = max(inside, min(tex2Dlod(_DenLineShape, float4(uv + to, 0, 0)).rg, tex2Dlod(_DenLineShape, float4(uv - to, 0, 0)).rg));
                }
                lines *= 1 - inside;
                return half4(lerp(c.rgb, _Gold.rgb, max(lines.x, lines.y)), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
