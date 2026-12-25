// The racers. u of their texture coordinates says what a face is: SLOTS in Art/Strip/base.py. Alpha: how shiny.
Shader "Arena/StripCar"
{
    Properties
    {
        _Team ("The colour of the paint, as picked", Vector) = (1, 0, 0, 1)
        _State ("How bright: tail lights, headlights, the light underneath; and how fast it spins", Vector) = (0.3, 1, 1, 0)
        _Origin ("Where the middle of the car is, and how far it is turned", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Strip.cginc"

            float4 _Team, _State, _Origin;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half4 color : TEXCOORD2; float2 slot : TEXCOORD3; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = half4(Pick(v.color.rgb), v.color.a);
                o.slot = v.uv;
                return o;
            }

            half4 frag (v2f i, half side : VFACE) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < -0.1) n = -n;
                int slot = (int)i.slot.x;
                half metal = step(0.5, i.color.a), smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                half3 own = i.color.rgb, team = Pick(_Team.rgb), shine = 0;
                float2 off = i.world.xz - _Origin.xz; off.x -= off.y * _Origin.w;
                half coat = 0;
                if (slot == 1)
                {
                    own *= team; coat = 1; // corners are already darker
                    // Two stripes from nose to tail, on whatever looks up.
                    half px = max(fwidth(off.x), 1e-4), a = abs(off.x);
                    half stripe = saturate((a - 0.10) / px + 0.5) * saturate((0.33 - a) / px + 0.5) * smoothstep(0.15, 0.35, n.y);
                    own = lerp(own, half3(0.78, 0.76, 0.70) * i.color.rgb, stripe);
                }
                else if (slot == 9) own *= team;
                else if (slot == 3) { shine = half3(1.0, 0.035, 0.018) * (0.25 + 5.5 * _State.x); own = half3(0.35, 0.01, 0.008); }
                else if (slot == 4) { shine = half3(1.0, 0.86, 0.66) * 5 * _State.y; }
                else if (slot == 5) { shine = (team * 0.9 + 0.05) * 5 * _State.z; }
                else if (slot == 7) { own = lerp(own, own * 0.55, _State.w); smooth *= 1 - 0.4 * _State.w; }

                half3 air = LitAt(i.world.xz, 3);
                air = air / (1 + max(air.r, max(air.g, air.b)) * 0.35);
                // Light from the lamps above, off the road, out of the sky, and from where the sun went.
                half3 light = air * (0.60 + 0.45 * n.y) + half3(0.085, 0.075, 0.150) * (0.75 + 0.25 * n.y) + half3(0.62, 0.17, 0.12) * saturate(n.z * 0.7 + 0.15);
                light += Moving(i.world, n) * 0.5;
                light *= lerp(0.30, 1, saturate(i.world.y * 1.7 + n.y * 0.4 + 0.1)); // it is dark underneath
                half facing = saturate(dot(n, view)), rough = 1 - smooth;
                half3 spec = lerp(half3(0.045, 0.045, 0.045), own, metal);
                half3 c = own * (1 - metal) * light;
                half edge = pow(1 - facing, 5);
                c += Mirrored(i.world, reflect(-view, n), smooth, air) * lerp(spec, saturate(smooth + metal), edge * (0.35 + 0.65 * smooth)) * (0.25 + 0.75 * smooth);
                // Metal flakes in the paint.
                c += own * coat * pow(facing, 3) * light * 0.35;
                c += shine;
                return Out(Calm(Air(c, i.world)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
