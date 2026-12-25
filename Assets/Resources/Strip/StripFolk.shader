// Everybody behind the fences, drawn by the dozen: shirts take a colour (u), arms wave (v).
Shader "Arena/StripFolk"
{
    Properties
    {
        _Team ("The colour of the shirt, as picked", Vector) = (1, 1, 1, 1)
        _Origin ("Where they stand; w: how excited they are", Vector) = (0, 0, 0, 0)
    }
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
            #pragma multi_compile_instancing
            #include "Strip.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Team)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Origin)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : TEXCOORD2; half glow : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 origin = UNITY_ACCESS_INSTANCED_PROP(Props, _Origin), team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                int slot = (int)v.uv.x;
                float each = Hash(origin.xz) * 6.283, t = _Time.y * (2.4 + 1.8 * frac(each * 7.1)) + each, h = o.world.y - origin.y;
                o.world.y += abs(sin(t * 1.5)) * 0.10 * saturate(origin.w - 0.45) * step(0.55, frac(each * 3.3));
                o.world.xz += float2(sin(t), cos(t * 0.8)) * h * h * 0.018 * (0.35 + origin.w);
                o.world.z += sin(t * 3.1 + v.uv.y) * 0.20 * v.uv.y * saturate(h - 1.35) * origin.w;
                o.world.y -= (1 - saturate(origin.w * 1.6)) * 0.55 * v.uv.y * saturate(h - 1.38); // arms sink when there's nothing to see
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb) * (slot == 9 ? Pick(team.rgb) : half3(1, 1, 1)), v.color.a);
                o.glow = slot == 4 ? 1 : 0;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < -0.15) n = -n;
                half3 air = LitAt(i.world.xz, 3);
                half3 light = air * (0.66 + 0.40 * n.y) + half3(0.095, 0.080, 0.150) + half3(0.62, 0.17, 0.12) * saturate(n.z * 0.7 + 0.1) + Moving(i.world, n) * 0.6;
                half3 c = i.color.rgb * light;
                half rim = pow(1 - saturate(dot(n, view)), 3);
                c += (i.color.rgb * 0.7 + 0.08) * rim * (half3(1.1, 0.32, 0.20) * saturate(n.z + 0.35) + air * 0.4);
                c += i.glow * half3(0.35, 0.55, 0.9) * 1.6;
                return Out(Calm(Air(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
