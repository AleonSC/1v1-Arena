// Everybody behind the fences, drawn by the dozen: shirts take a colour (u), arms wave (v). They jump to the beat.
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
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half3 color : TEXCOORD2; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 origin = UNITY_ACCESS_INSTANCED_PROP(Props, _Origin), team = UNITY_ACCESS_INSTANCED_PROP(Props, _Team);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                int slot = (int)v.uv.x;
                // Half of them clap on one beat, half on the other, and not all of them quite in time.
                float each = Hash(origin.xz), t = (_StripBeat.x + (each > 0.5 ? 1 : 0) + frac(each * 7.1) * 0.12) * 3.14159, h = o.world.y - origin.y;
                o.world.y += abs(sin(t)) * 0.17 * saturate(origin.w - 0.30) * step(0.30, frac(each * 3.3));
                o.world.xz += float2(sin(t), cos(t * 0.5)) * h * h * 0.020 * (0.35 + origin.w);
                o.world.z += sin(t * 2 + v.uv.y) * 0.18 * v.uv.y * saturate(h - 1.35) * origin.w;
                o.world.y -= (1 - saturate(origin.w * 1.6)) * 0.55 * v.uv.y * saturate(h - 1.38); // arms sink when there's nothing to see
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = saturate(Loud(v.color.rgb * (slot == 9 ? team.rgb : half3(1, 1, 1)), 1.4) * 1.1 + 0.03);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < -0.15) n = -n;
                half light = LitAt(i.world.xz, 3) * 0.55 + 0.22 + 0.24 * n.y - 0.16 * n.x * sign(i.world.x);
                half3 c = Throw(Cel(i.color, light, i.pos.xy), i.color, Moving(i.world, n), i.pos.xy);
                return Print(Air(c, i.world), Key(i.world, n));
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
