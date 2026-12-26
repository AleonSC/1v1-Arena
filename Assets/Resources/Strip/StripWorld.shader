// Everything that stands still. Its light was worked out in Blender and is in its vertices: colour times light, as sqrt(c / 4).
// Its own colour is in its texture coordinates, 5 bits each. One by the other is how much light it gets. Alpha: how shiny.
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
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half2 lit : TEXCOORD2; half3 own : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                float rg = floor(v.uv.x * 1024);
                half3 own = float3(floor(rg / 32), rg - floor(rg / 32) * 32, floor(v.uv.y * 32)) / 31;
                half3 lit = v.color.rgb * v.color.rgb * TOP;
                o.lit = half2(sqrt(Grey(lit) / max(Grey(own * own), 0.004)), v.color.a);
                o.own = saturate(Loud(own, 1.55) * 1.12 + 0.03);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                // Which side of it the sun is on shows as well.
                half3 c = Cel(i.own, i.lit.x * 0.78 + 0.16 * n.z + 0.05 * n.y, i.pos.xy);
                c = Throw(c, i.own, Moving(i.world, n), i.pos.xy);
                return Print(Air(c, i.world), Key(i.world, n));
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
