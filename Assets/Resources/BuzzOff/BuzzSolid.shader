// Everything solid in the house, and everything that moves through it. No Unity lights: the house has its light from pictures baked
// in Blender, what moves takes it from the air along the course, and the drones' own lamps come on top (see Buzz.cginc).
Shader "Arena/BuzzSolid"
{
    Properties
    {
        _Main ("Texture round mid grey, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Light ("The light on it", 2D) = "white" {}
        _Look ("Smoothness, metal, kind, 1: it moves", Vector) = (0.5, 0, 0, 0)
        _Team ("Whose it is", Color) = (1, 1, 1, 1)
        _Spot ("Its place in the light of the air, how much it glows, fade", Vector) = (0, 1, 0, 0)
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
            #include "Buzz.cginc"

            sampler2D _Main, _Bumps, _Light;
            half4 _Look;  // smoothness, metal, kind (0 paint on a grey texture, 1 painted: every vertex says how shiny it is, 2 printed, 3 light), moves
            half4 _Team;
            float4 _Spot;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half3 fog : TEXCOORD3; half4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.uv, v.uv1);
                o.color = half4(Pick(v.color.rgb) * Pick(_Team.rgb), v.color.a);
                o.fog = Fog(o.world - _WorldSpaceCameraPos);
                return o;
            }

            half4 frag (v2f i, float face : VFACE) : SV_Target
            {
                float kind = _Look.z;
                if (_Spot.z > 0) clip(1 - _Spot.z - Hash(floor(i.pos.xy))); // coming back, bit by bit
                if (kind > 2.5)
                {
                    if (i.color.a > 0.9) return Out(i.color.rgb, 1); // the sky
                    // It shines by itself. Fairy lights wax and wane in three beats.
                    half beat = i.color.a * 4, k = 1;
                    if (beat > 0.5) k = 0.62 + 0.38 * sin(_BuzzMood.y * 1.9 + floor(beat + 0.5) * 2.094);
                    return Out(Calm(Air(i.color.rgb * 2.4 * k * _Spot.y, i.world, i.fog)), 1);
                }
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                if (dot(n, view) < -0.12) n = -n; // thin things are seen from both sides
                half4 tex = kind > 0.5 && kind < 1.5 ? half4(0.5, 0.5, 0.5, 0.5) : tex2D(_Main, i.uv.xy);
                half metal = _Look.y, smooth = _Look.x;
                half3 paint;
                if (kind > 0.5 && kind < 1.5)
                {
                    metal = step(0.5, i.color.a);
                    smooth = saturate((i.color.a - 0.51 * metal) / 0.48);
                    paint = i.color.rgb;
                }
                else if (kind > 1.5) paint = Lin(tex.rgb) * i.color.rgb;
                else { paint = min(Lin(tex.rgb) * 4.6 * i.color.rgb, 0.95); smooth = saturate(smooth * (0.55 + 0.9 * tex.a)); }

                half3 b = kind > 0.5 ? n : Bumped(UnpackNormal(tex2D(_Bumps, i.uv.xy)), i.world, n, i.uv.xy);
                half3 light;
                if (_Look.w > 0.5) light = AirAt(_Spot.x, b);
                else
                {
                    light = Light(tex2D(_Light, i.uv.zw));
                    // The baked light has no direction: take the one it has in the air round here, just for the bumps.
                    if (kind < 0.5) light *= clamp(1 + dot(b - n, normalize(view + float3(0, 0.8, 0))) * 0.8, 0.45, 1.6);
                }
                half shade = Shade(i.world, n);
                light *= shade;

                half facing = saturate(dot(b, view)), edge = pow(1 - facing, 5), dull = 1 - smooth;
                half3 straight = lerp(half3(0.04, 0.04, 0.04), paint, metal), back = straight + (max(half3(smooth, smooth, smooth) * 0.8, straight) - straight) * edge;
                half3 glint;
                half3 lamps = Lamps(i.world, b, view, half2(smooth, lerp(0.35, 1, metal)), glint);
                half3 c = paint * (1 - metal) * (light + lamps * lerp(1, shade, 0.5));
                // What's reflected comes from a place nearby: make it as dark as it is right here.
                half3 seen = Shine(reflect(-view, b), dull * 1.35 - 0.05), around = Shine(n, 1);
                half here = clamp((Bright(light) + 0.02) / (Bright(around) + 0.02), 0, 1.6);
                c += seen * back * here * lerp(saturate(smooth * 1.6), 1, metal) + glint * lerp(half3(1, 1, 1), paint, metal);
                c += paint * metal * (light * 0.25 + lamps * 0.35);
                return Out(Calm(Air(c, i.world, i.fog)), 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
