// The columns, the cliffs and the rubble. colour.rgb = the stone, colour.a = how wet it is.
Shader "Arena/Sunder Rock"
{
    Properties
    {
        _Thin ("Gone nearer than x to the eye, whole beyond y. For falling stone, which mustn't hide the fight", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Sunder.cginc"

            float4 _Thin;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                if (_Thin.y > 0) // in a fine grain of holes, so that nothing has to be drawn in order
                    clip(smoothstep(_Thin.x, _Thin.y, distance(_WorldSpaceCameraPos, i.world)) - 0.004 - 0.99 * frac(52.9829189 * frac(dot(i.pos.xy, float2(0.06711056, 0.00583715)))));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float2 across = abs(n.y) > 0.6 ? i.world.xz : float2(dot(i.world.xz, float2(-n.z, n.x)), i.world.y);
                half grain = Clouds(across * float2(2.1, 0.55)) * 0.7 + Noise(across * 9) * 0.3;
                half3 stone = i.color.rgb * (0.62 + 0.76 * grain);
                half wet = saturate(i.color.a + 0.5 * smoothstep(1.1, 0.1, i.world.y));
                stone *= lerp(1, 0.55, smoothstep(0.9, 0.0, i.world.y)); // dark where the water laps at it
                half sun = saturate(dot(n, _SunderSun.xyz));
                half lit = sun > 0 ? Sunlit(i.world + n * 0.05) : 0;
                half3 c = stone * (SUNLIGHT * 1.25 * sun * lit + Around(n) + Lamps(i.world, n) * 1.2);
                half3 half_ = normalize(view + _SunderSun.xyz);
                c += SUNLIGHT * lit * pow(saturate(dot(n, half_)), 40) * wet * 0.35 * grain;
                c += Dusk(reflect(-view, n)) * pow(1 - saturate(dot(n, view)), 4) * wet * 0.35;
                return Out(Stage(Haze(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
