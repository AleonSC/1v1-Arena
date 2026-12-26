// Coins, by the hundred. Coin.png has their two faces: which way the surface looks (red, green), how deep (blue), how worn (alpha).
Shader "Push/Coin"
{
    Properties
    {
        _Main ("Both faces", 2D) = "bump" {}
        _Coin ("Its metal as picked, and how open it lies", Vector) = (1, 0.8, 0.4, 1)
    }

    CGINCLUDE
    #pragma target 3.5
    #pragma multi_compile_instancing
    #include "Push.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main;

    UNITY_INSTANCING_BUFFER_START(Props)
        UNITY_DEFINE_INSTANCED_PROP(float4, _Coin)
    UNITY_INSTANCING_BUFFER_END(Props)

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half3 across : TEXCOORD3; // the coin's own x
                half4 coin : COLOR;
                SHADOW_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.across = normalize(unity_ObjectToWorld._m00_m10_m20);
                o.uv = v.uv;
                float4 c = UNITY_ACCESS_INSTANCED_PROP(Props, _Coin);
                o.coin = half4(Pick(c.rgb), c.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                Stuff s;
                s.metal = 1; s.open = i.coin.a;
                half deep = 1, worn = 0.6;
                if (i.uv.x >= -0.01)
                {
                    half4 t = tex2D(_Main, i.uv);
                    half2 b = t.rg * 2 - 1;
                    bool tails = i.uv.x > 0.5;
                    half3 x = normalize(i.across - n * dot(i.across, n)) * (tails ? -1 : 1), z = cross(x, n) * (tails ? 1 : -1);
                    n = normalize(n * sqrt(saturate(1 - dot(b, b))) + x * b.x + (tails ? -z : z) * b.y);
                    deep = t.b; worn = t.a;
                }
                else
                {
                    // Grooves round the rim, as long as they are wide enough to be seen
                    float a = i.uv.y * 96, wide = fwidth(a);
                    n = normalize(n + cross(n, float3(0, 1, 0)) * sin(a * 6.2832) * 0.35 * saturate(1 - wide * 2));
                    deep = lerp(0.72 + 0.28 * cos(a * 6.2832), 0.8, saturate(wide * 2));
                }
                s.paint = i.coin.rgb * lerp(0.62, 1.10, worn) * lerp(0.45, 1, deep);
                s.smooth = lerp(0.50, 0.76, worn);
                s.open *= deep;
                half3 bend = fwidth(n);
                s.smooth *= saturate(1.0 - dot(bend, bend) * 0.9);
                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                half3 c = Calm(Lit(s, i.world, n, v, shade));
                c += Aimed(i.world) * (0.10 + 0.25 * saturate(n.y)) * s.open * step(i.world.y, 1.4);
                return Out(c, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; };

            v2s vertShadow (appdata v)
            {
                v2s o;
                UNITY_SETUP_INSTANCE_ID(v);
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
