// Asteroids. The mesh is made in ClaimRocks.cs: red says whether a corner stands out from what is right next to it (above 0.5) or
// lies in a crack, green the same for wide hollows. _Look = how warm its grey is, how dark, whether it is part of the far belt,
// which asteroid it is.
Shader "Arena/Claim Rock"
{
    Properties { _MainTex ("Rock", 2D) = "gray" {} _Look ("Look", Vector) = (0.5, 0.5, 0, -1) }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Claim.cginc"
            sampler2D _MainTex;
            float4 _Look;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 own : TEXCOORD0; float3 normal : TEXCOORD1; float3 world : TEXCOORD2; float2 hollow : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.own = v.vertex.xyz; o.normal = v.normal; o.hollow = v.color.rg;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float far = length(i.world - _WorldSpaceCameraPos), size = lerp(0.105, 0.02, _Look.z);
                float3 n = normalize(i.normal);
                float4 broad = Sides(_MainTex, i.own * size + _Look.xyx, n);
                float close = saturate(1.4 - far / 46) * (1 - _Look.z);
                float4 fine = Sides(_MainTex, i.own * 0.47, n);
                n = normalize(n - broad.xyz * 0.95 - fine.xyz * 0.75 * close);
                float3 world = normalize(mul((float3x3)unity_ObjectToWorld, n)), eye = normalize(_WorldSpaceCameraPos - i.world);

                half bright = lerp(broad.w, broad.w * 0.55 + fine.w * 0.45, close), stands = i.hollow.x * 2 - 1, wide = i.hollow.y * 2 - 1;
                half3 grey = lerp(half3(0.215, 0.235, 0.275), half3(0.36, 0.265, 0.195), _Look.x) * lerp(1.18, 0.74, _Look.y);
                half3 c = grey * lerp(0.42, 1.55, bright);
                c = lerp(c, half3(0.46, 0.40, 0.335) * (0.6 + 0.7 * bright), saturate(stands * 1.3) * 0.65);     // worn edges are paler
                c = lerp(c, half3(0.21, 0.105, 0.06) * (0.6 + 0.8 * bright), saturate(-wide * 1.6) * 0.5);       // rust gathers in hollows
                half open = saturate(1 + stands * 0.9) * saturate(1 + wide * 0.8);

                half sunny = _Look.z > 0.5 ? 1 : Sunny(i.world, _Look.w), lit = saturate(dot(world, _ClaimSun.xyz)) * sunny;
                half3 light = SUNLIGHT * 0.86 * lit * lerp(0.7, 1, open) + (Around(world) + Lamps(i.world, world)) * lerp(0.35, 1, open);
                half rim = pow(1 - saturate(dot(world, eye)), 4);
                half3 shown = c * light + Shine(world, eye, c, 0.10 + 0.16 * bright, 0, lit) * open * 0.45 + half3(0.10, 0.12, 0.16) * rim * open * 0.5;
                return Out(Dust(Tame(shown), i.world, lerp(1, 0.62, _Look.z)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
