// A blade spinning too fast to see: the shell its teeth sweep over, in what its colours come to. export.py works both out: a
// vertex colour is the paint as in RipSolid, uv.x how much of the way round there is something at that spot.
Shader "Arena/Ripcord Spin"
{
    Properties
    {
        _Tint ("The player's colour", Color) = (1, 1, 1, 1)
        _Spin ("How fast it looks 0..1, where the streaks are, how many, the light on it", Vector) = (1, 0, 6, 1)
        _Edge ("Light round the rim", Color) = (0, 0, 0, 0)
        _Flash ("Light over all of it", Color) = (1, 1, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Rip.cginc"

            half4 _Tint, _Edge, _Flash;
            float4 _Spin;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 local : TEXCOORD2; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.local = float4(v.vertex.xy, v.uv);
                o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                half3 base = Pick(i.color.rgb) * lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.color.a);
                float turn = atan2(i.local.y, i.local.x), out_ = i.local.w;
                float streak = 0.5 + 0.5 * sin(turn * _Spin.z + out_ * 5 - _Spin.y), fine = Noise(float2(turn * 6 - _Spin.y * 1.7, out_ * 22));
                half3 c = Lit(base * (0.82 + 0.36 * streak * (0.4 + 0.6 * fine)), 0.62, 0.35, i.world, n, view, 1);
                half rim = smoothstep(0.86, 1.0, out_);
                c += Lin(_Edge.rgb) * (_Edge.a * (rim * (0.6 + 0.6 * streak) + 0.05));
                c = lerp(c, Lin(_Flash.rgb) * 1.6, _Flash.a * 0.8);
                half there = i.local.z;
                half a = saturate(there * (0.72 + 0.4 * streak) + 0.10) * _Spin.x;
                return Out(lerp(c, Stage(c), 0.3), a);
            }
            ENDCG
        }
    }
    Fallback Off
}
