// Everybody in the hall, drawn by the dozen. The vertex colour's alpha is how much light gets there in a crowd, uv.x says what may be dyed, and uv.y is 1 for an arm: see Kind in Sim/Venue.cs.
Shader "Arena/ConPeople"
{
    Properties
    {
        _Coat ("The colour of their coat; less than 0: no hair; w: where they stood at first, x", Vector) = (1, 1, 1, 1)
        _Legs ("And of their legs; w: z", Vector) = (1, 1, 1, 1)
        _Walk ("How they walk; see Stride in Cosplay.cginc", Vector) = (0, 0, 0, 0)
        _Lamp ("Where the light comes from, and how much; see Spot in Sim/Venue.cs", Vector) = (0, 1, 0, 0.5)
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
            #include "UnityCG.cginc"
            #include "Cosplay.cginc"

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Coat)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Legs)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Lamp)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Walk)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float open : TEXCOORD3; nointerpolation float4 lamp : TEXCOORD4; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                float4 coat = UNITY_ACCESS_INSTANCED_PROP(Props, _Coat), legs = UNITY_ACCESS_INSTANCED_PROP(Props, _Legs), walk = UNITY_ACCESS_INSTANCED_PROP(Props, _Walk);
                float kind = v.uv.x;
                o.open = v.color.a; o.lamp = UNITY_ACCESS_INSTANCED_PROP(Props, _Lamp);
                o.world = Sway(mul(unity_ObjectToWorld, float4(Stride(v.vertex.xyz, walk, v.uv.y), 1)).xyz, float2(coat.w, legs.w), walk.y);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = float4(v.color.rgb * (kind > 0.5 && kind < 1.5 ? coat.rgb : kind > 1.5 && kind < 2.5 ? legs.rgb : float3(1, 1, 1)), kind > 2.5 && kind < 3.5 ? 1 : 0);
                if (kind > 4.5 && coat.r < 0) o.pos = float4(2, 2, 2, 1); // hair, under a head that hides it: all of it in one spot
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 to = _WorldSpaceCameraPos - i.world, n = normalize(i.normal);
                to = normalize(to);
                if (dot(n, to) < -0.2) n = -n;
                float3 c = PeopleLight(i.color.rgb, n, to, i.open, i.lamp, i.world);
                c = lerp(c, Shining(i.color.rgb, 2.2), step(0.5, i.color.a));
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(c);
                #endif
                return float4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
