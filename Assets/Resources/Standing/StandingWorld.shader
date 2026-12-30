// Everything on the street that is made of something: walls, wrecks, sandbags, guns. Dirt climbs the walls, and plaster has come off the bricks.
// Colour: the paint. _How: metres per picture, roughness, metal, how bright. _Dirt: how much mud, 1 where plaster has come off, 0 for what is carried.
Shader "Arena/Standing World"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Brick ("What is under the plaster", 2D) = "white" {}
        _Grime ("Dirt", 2D) = "white" {}
        _How ("See above", Vector) = (1, 0.94, 0, 1.12)
        _Dirt ("See above", Vector) = (0.62, 0, 1, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "Standing.cginc"
            #include "AutoLight.cginc"

            sampler2D _MainTex, _Bumps, _Brick;
            float4 _How, _Dirt;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv.xy / _How.x;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = _WorldSpaceCameraPos - i.world, w = i.world;
                float far = length(v), shade = SHADOW_ATTENUATION(i), rough = _How.y, metal = _How.z;
                v /= far;
                float3 paint = Paint(tex2D(_MainTex, i.uv).rgb) * Paint(i.color.rgb) * _How.w;
                float3 bumps = tex2D(_Bumps, i.uv).rgb;
                if (_Dirt.z > 0.5)
                {
                    float2 g = abs(n.y) > 0.6 ? w.xz : float2(w.x + w.z, w.y);
                    float big = tex2D(_Grime, g * 0.061 + 0.13).r, streak = tex2D(_Grime, float2(g.x * 0.31, g.y * 0.045)).b, fine = tex2D(_Grime, g * 0.47).g;
                    float3 under = Paint(tex2D(_Brick, g / 2.1).rgb) * float3(0.62, 0.5, 0.43);
                    float off = (big * 0.62 + tex2D(_Grime, g * 0.19 + 0.4).r * 0.3 + fine * 0.14) * _Dirt.y;
                    paint = lerp(paint * (1.0 - 0.45 * smoothstep(0.56, 0.62, off)), under * (0.55 + 0.45 * smoothstep(0.635, 0.67, off)), smoothstep(0.62, 0.635, off));
                    paint *= lerp(0.5, 1.08, big) * lerp(0.68, 1.06, streak) * lerp(0.82, 1.08, fine);
                    float mud = smoothstep(1.0, -0.1, w.y + (fine - 0.5) * 0.9 + (big - 0.5) * 0.7);
                    paint = lerp(paint, float3(0.052, 0.04, 0.029), mud * _Dirt.x);
                }
                n = Bumped(n, w, i.uv, bumps);
                return Film(Foggy(Lit(paint, n, v, w, shade, rough, metal), far), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
