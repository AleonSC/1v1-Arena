// Everything that stands still. Its light was worked out in Blender and is in its vertices: colour times light, as sqrt(c / 4).
// Its own colour is in its texture coordinates, 5 bits each, for the light that moves. Alpha: how shiny.
Shader "Arena/StripWorld"
{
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
            #include "Strip.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 lit : TEXCOORD2; half3 own : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.lit = v.color;
                float rg = floor(v.uv.x * 1024);
                half3 own = float3(floor(rg / 32), rg - floor(rg / 32) * 32, floor(v.uv.y * 32)) / 31;
                o.own = own * own;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = _WorldSpaceCameraPos - i.world;
                float far = length(view); view /= far;
                half3 n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                half metal = step(0.5, i.lit.a), smooth = saturate((i.lit.a - 0.51 * metal) / 0.48);
                half3 lit = i.lit.rgb * i.lit.rgb * TOP;
                half3 c = lit * (1 - metal * 0.75) + i.own * Moving(i.world, n);
                if (smooth > 0.2)
                {
                    half3 spec = lerp(half3(0.04, 0.04, 0.04), i.own, metal);
                    half edge = pow(1 - saturate(dot(n, view)), 5);
                    c += Mirrored(i.world, reflect(-view, n), smooth, 0) * lerp(spec, smooth, edge) * smooth;
                }
                return Out(Calm(Air(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
