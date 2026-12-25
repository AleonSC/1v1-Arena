// The glass of an old monitor. _Picture is what CrtPicture draws: how bright each dot of a 320 x 240 screen is, and nothing
// else. The green, the lines, the bulge and the ghosts are added here.
Shader "Arena/DeadAirScreen"
{
    Properties
    {
        _Picture ("Picture", 2D) = "black" {}
        _Phosphor ("Phosphor", Color) = (0.32, 1, 0.5, 1)
        _On ("How bright, how disturbed, roll", Vector) = (1, 0, 0, 0)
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
            #include "DeadAir.cginc"

            sampler2D _Picture;
            half4 _Phosphor;
            float4 _On;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float Noise(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // One dot of the picture is soft across and sharp down, as a beam draws it.
            half Beam(float2 uv)
            {
                float2 dots = float2(320, 240);
                float y = uv.y * dots.y - 0.5, row = floor(y), f = y - row;
                half a = tex2Dlod(_Picture, float4(uv.x, (row + 0.5) / dots.y, 0, 0)).r, b = tex2Dlod(_Picture, float4(uv.x, (row + 1.5) / dots.y, 0, 0)).r;
                // Brighter lines are fatter.
                half wa = 0.42 + 0.22 * a, wb = 0.42 + 0.22 * b;
                return a * exp(-f * f / (wa * wa)) + b * exp(-(1 - f) * (1 - f) / (wb * wb));
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv, off = uv - 0.5;
                uv = 0.5 + off * (1 + dot(off, off) * 0.10) * 1.025; // the picture bulges too
                float t = _Time.y, line_ = floor(uv.y * 240);
                // Trouble: lines torn sideways, snow, and a bar that rolls.
                float tear = _On.y * (Noise(float2(line_, floor(t * 22))) - 0.5) * step(0.55, Noise(float2(floor(uv.y * 14), floor(t * 9)))) * 0.09;
                uv.x += tear + sin(uv.y * 9 + t * 1.7) * 0.0009;
                half inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                uv.y = frac(uv.y + _On.z);

                half v = Beam(uv);
                half halo = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 o; sincos(k * 0.785398, o.y, o.x);
                    halo += tex2Dlod(_Picture, float4(uv + o * float2(0.0075, 0.01), 0, 0)).r + tex2Dlod(_Picture, float4(uv + o * float2(0.018, 0.024), 0, 0)).r * 0.6;
                }
                halo /= 12.8;
                float bar = frac(uv.y * 0.9 + t * 0.11);
                half snow = Noise(uv * float2(320, 240) + frac(t * 13.7) * 91) * (0.02 + _On.y * 0.5);
                half glow = (v * 1.45 + halo * 0.6 + snow + 0.018) * (0.94 + 0.06 * smoothstep(0.0, 0.3, bar)) * (0.97 + 0.03 * sin(t * 97));
                half3 green = Pick(_Phosphor.rgb);
                // Bright spots burn towards white.
                half3 c = (green * glow + saturate(glow - 1.05) * half3(0.5, 0.5, 0.4)) * _On.x * inside;
                c *= 1 - dot(off, off) * 0.75;

                // The glass: grey-green when off, with the room in it.
                half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                int room = RoomOf(i.world);
                half facing = saturate(dot(n, view));
                half3 mirror = Around(i.world, reflect(-view, n), room, 2.2);
                c += mirror * (0.035 + 0.5 * pow(1 - facing, 5)) + half3(0.0016, 0.0028, 0.0022);
                return Out(c * 1.25, 1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
