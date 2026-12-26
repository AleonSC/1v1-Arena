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
                o.color = v.color;
                o.slot = v.uv;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < -0.1) n = -n;
                float2 at = i.pos.xy;
                int slot = (int)i.slot.x;
                half metal = step(0.5, i.color.a), smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                half3 own = i.color.rgb, team = _Team.rgb;
                // Light from behind the viewer's left shoulder, whatever the lamps do: a hero is always lit well.
                half light = 0.44 + 0.46 * dot(n, half3(-0.38, 0.72, -0.58)) + 0.10 * LitAt(i.world.xz, 3), coat = 0, flat = 0;
                light *= lerp(0.35, 1, saturate(i.world.y * 1.9 + n.y * 0.4 + 0.1)); // it is dark underneath
                if (slot == 1)
                {
                    half worn = Grey(own); light *= 0.45 + 0.55 * worn; coat = 1; own = team; // corners are already darker
                    // Two stripes from nose to tail, on whatever looks up.
                    float2 off = i.world.xz - _Origin.xz; off.x -= off.y * _Origin.w;
                    half px = max(fwidth(off.x), 1e-4), a = abs(off.x);
                    half stripe = saturate((a - 0.10) / px + 0.5) * saturate((0.33 - a) / px + 0.5) * step(0.25, n.y);
                    own = lerp(own, half3(1.0, 0.96, 0.86), stripe);
                }
                else if (slot == 9) own = own * team;
                else own = saturate(Loud(own, 1.2) * 1.15 + 0.02);
                if (slot == 7) light = lerp(light, 0.3, _State.w * 0.7);
                half3 c = Cel(own, light, at);
                float3 r = reflect(-view, n);
                if (metal > 0.5 && smooth > 0.3)
                {
                    // Chrome, the way it has always been drawn: sky, a black horizon, and sand.
                    half y = r.y + 0.10 * r.x, px = max(fwidth(y), 1e-3);
                    half3 up = lerp(half3(0.98, 0.98, 1.0), half3(0.50, 0.66, 0.96), saturate((y - 0.50) / px + 0.5)), down = lerp(half3(0.16, 0.10, 0.26), half3(0.95, 0.66, 0.40), saturate((-0.35 - y) / px + 0.5));
                    c = lerp(down, up, saturate((y - 0.05) / px + 0.5)) * lerp(0.7, 1, saturate(own * 1.4));
                }
                else if (smooth > 0.25)
                {
                    // One hard white patch of shine, and the evening along the far edges.
                    half gleam = dot(r, normalize(half3(-0.46, 0.70, 0.30))), px = max(fwidth(gleam), 1e-3);
                    c = lerp(c, half3(1, 1, 1), saturate((gleam - 0.955) / px + 0.5) * (0.35 + 0.65 * coat));
                    half rim = 1 - saturate(dot(n, view)); px = max(fwidth(rim), 1e-3);
                    c = lerp(c, half3(1.0, 0.66, 0.24), saturate((rim - 0.80) / px + 0.5) * saturate(n.y * 3 + 0.4) * lerp(0.75, 0.30, n.y));
                }
                c = Throw(c, own, Moving(i.world, n) * half4(1, 1, 1, 0.55), at);
                if (slot == 3) c = lerp(half3(0.62, 0.05, 0.09), half3(1.0, 0.30, 0.22), saturate(_State.x * 1.4 - 0.2)) + saturate(_State.x - 0.6) * saturate(dot(n, view) * 2 - 1.2) * half3(0, 0.8, 0.7);
                else if (slot == 4) c = lerp(half3(0.5, 0.5, 0.55), half3(1.0, 0.95, 0.62), _State.y);
                else if (slot == 5) c = saturate(team * 1.1 + 0.18) * lerp(0.4, 1, _State.z);
                return Print(c, Key(i.world, n) + (slot > 1 ? 0.075 : 0.05)); // so that every part of it has its own line round it
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
