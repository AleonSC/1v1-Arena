// Eye Spy, first half: how much of each of the four inks goes where (yellow, pink, blue, dark), and next to it which way
// everything faces and how near it is, for the lines. SpyPrint.shader then prints it. Art/EyeSpy/print.html does the same outside Unity.
Shader "Hidden/Spy/Ink"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4x4 _SpyView, _SpyPicture, _SpyMap;
            sampler2D_float _SpySun;
            float4 _SpyWay; // towards the sun; w: whether the shadows are there yet
            float4 _Stamp;  // whose it is, once it has been found

            struct Corner { float4 at : POSITION; float3 facing : NORMAL; float4 ink : COLOR; };
            struct Way { float4 pos : SV_POSITION; float3 facing : TEXCOORD0; float3 world : TEXCOORD1; float4 seen : TEXCOORD2; float4 ink : COLOR; };
            struct Both { float4 ink : SV_Target0; float4 shape : SV_Target1; };

            Way vert(Corner v)
            {
                Way o;
                float4 w = mul(unity_ObjectToWorld, v.at);
                o.world = w.xyz;
                o.facing = normalize(mul((float3x3)unity_ObjectToWorld, v.facing));
                o.seen = float4(mul((float3x3)_SpyView, o.facing), -mul(_SpyView, w).z);
                o.ink = v.ink;
                o.pos = mul(_SpyPicture, w);
                return o;
            }

            /// How much of the sun gets there.
            float Sunny(float3 at)
            {
                float3 m = mul(_SpyMap, float4(at, 1)).xyz;
                float s = 0;
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                        s += step(m.z - 0.066, tex2Dlod(_SpySun, float4(m.xy + float2(x, y) / 1536.0, 0, 0)).r);
                return s / 9;
            }

            Both frag(Way i)
            {
                float3 n = normalize(i.facing);
                float l = dot(n, _SpyWay.xyz);
                float sun = _SpyWay.w > 0.5 ? Sunny(i.world + n * 0.03) : 1;
                float shade = l <= 0 ? 1 : 1 - smoothstep(0.05, 0.42, l) * sun;
                shade = shade * 0.85 + 0.15 * (1 - smoothstep(-0.6, 0.3, n.y));
                Both o;
                o.ink = float4(i.ink.rg, i.ink.b + (1 - i.ink.b) * shade * 0.26, min(0.85, i.ink.a + (1 - i.ink.a) * shade * 0.30));
                if (_Stamp.a > 0.5) o.ink = float4(_Stamp.rgb * (1 - 0.35 * shade), 1);
                o.shape = float4(normalize(i.seen.xyz), 90 - i.seen.w); // so that nothing at all is far away
                return o;
            }
            ENDCG
        }
    }
}
