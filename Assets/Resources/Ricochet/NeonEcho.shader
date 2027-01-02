// Where a player was a moment ago, as nothing but light: its rim and its strips.
Shader "Arena/Neon Echo"
{
    Properties
    {
        _MainTex ("How far to a strip, made of, open", 2D) = "white" {}
        _Team ("Whose", Vector) = (1, 1, 1, 1)
        _State ("How bright", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One One
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            sampler2D _MainTex;
            float4 _Team, _State;
            float4x4 _Bones[17], _Lies;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 bones : TEXCOORD1; float2 weight : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                int2 which = (int2)floor(v.bones * 32);
                float w = saturate(v.weight.x);
                float4x4 m = _Bones[which.x] * (1 - w) + _Bones[which.y] * w;
                o.world = mul(m, mul(_Lies, v.vertex)).xyz;
                o.normal = mul((float3x3)m, mul((float3x3)_Lies, v.normal));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.uv = v.uv;
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                clip(i.world.y);
                float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world);
                half near = 1 - saturate(abs(dot(n, eye))), lines = step(0.4, frac(i.world.y * 46 - _NeonClock.x * 2));
                float far = (tex2D(_MainTex, i.uv).r - 0.5) * 0.048;
                half3 c = Pick(_Team.rgb) * (near * near * (0.5 + 0.5 * lines) * 0.9 + 0.05 + 1.1 * smoothstep(0.0012, 0, far)) * _State.x;
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
