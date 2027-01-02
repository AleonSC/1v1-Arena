// Everything solid in Split the Party: painted figures, stone, coins, the table. A lamp over the table throws the shadows (the scene's sun looks the same
// way it does), braziers and explosions are small lights round it, and a little comes from everywhere. Made in linear light, and toned at the end.
//   the points' colour: red, green, blue, and how shiny: 0 to 200 of 255; 210 the wood of the table, 255 shines by itself.
//   TEXCOORD0: x, y where the die's number is, or below 0; z which coin of a pile, from 1, or 0
Shader "Arena/Split Table"
{
    Properties
    {
        _Ink ("The numbers on a die", Vector) = (1, 1, 1, 1)
        _Pour ("Pile: how many coins are there, how many were, seconds since", Vector) = (100000, 100000, 0, 0)
    }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    float4 _Ink, _Pour;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv0 : TEXCOORD0; };

    // The coins that came last still fall
    float3 Fallen(appdata v)
    {
        float3 p = v.vertex.xyz;
        if (v.uv0.z < 0.5) return p;
        float n = v.uv0.z - 1.0, left = n < _Pour.y ? 0.0 : (n - _Pour.y) * 0.018 + 0.45 - _Pour.z;
        if (n >= _Pour.x || left > 0.45) return float3(0.0, -9.0, 0.0);
        left = max(left, 0.0) / 0.45;
        p.y += left * left * 5.0;
        return p;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            float4 _SplitKey, _SplitAim, _SplitHue; // the lamp: where, how strong; where to, where it ends; its colour, where it starts to
            float4 _SplitSky, _SplitFog; // how strong what comes from everywhere is, and from ahead; where the dark begins and ends
            float4 _SplitLamp[8], _SplitFire[8]; // small lights: where, how far; what colour
            sampler2D _SplitDigits;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 uv : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                v.vertex.xyz = Fallen(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.uv0.xy;
                TRANSFER_SHADOW(o)
                return o;
            }

            float3 Real(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            /// What one light adds: to the paint, and as a shine on it
            void Shine(float3 l, float3 light, float3 n, float3 eye, float rough, float3 f0, inout float3 soft, inout float3 hard)
            {
                float nl = saturate(dot(n, l));
                if (nl <= 0.0) return;
                float3 h = normalize(l + eye);
                float a = rough * rough, nh = saturate(dot(n, h)), nv = saturate(dot(n, eye)) + 0.001, d = nh * nh * (a * a - 1.0) + 1.0;
                float k = a * 0.5, see = 1.0 / ((nl * (1.0 - k) + k) * (nv * (1.0 - k) + k) * 4.0);
                soft += light * nl;
                hard += light * nl * (a * a / (d * d) * see) * (f0 + (1.0 - f0) * pow(1.0 - saturate(dot(h, eye)), 5.0));
            }

            float3 Tone(float3 c)
            {
                c *= 1.8;
                c = float3(dot(c, float3(0.59719, 0.35458, 0.04823)), dot(c, float3(0.07600, 0.90834, 0.01566)), dot(c, float3(0.02840, 0.13383, 0.83777)));
                c = (c * (c + 0.0245786) - 0.000090537) / (c * (0.983729 * c + 0.4329510) + 0.238081);
                return saturate(float3(dot(c, float3(1.60475, -0.53108, -0.07367)), dot(c, float3(-0.10208, 1.10813, -0.00605)), dot(c, float3(-0.00327, -0.07276, 1.07602))));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world, eye = normalize(_WorldSpaceCameraPos - p), c = Real(i.color.rgb);
                float what = floor(i.color.a * 255.0 + 0.5), gloss = min(what / 200.0, 1.0), rough = lerp(0.95, 0.24, gloss), metal = gloss > 0.65 && gloss < 0.9 ? 0.42 : 0.0, own = 0.0;
                if (what > 240.0) { own = 0.9; rough = 0.6; metal = 0.0; }
                else if (what > 205.0)
                {
                    // Planks
                    float plank = floor(p.z / 3.1), o = Hash(float2(plank, 3.0)), at = frac(p.z / 3.1);
                    float g = Noise(float2(p.x * 0.22 + o * 40.0, p.z * 3.0 + Noise(p.xz * float2(0.3, 0.6)) * 5.0)), f = Noise(float2(p.x * 1.4 + o * 9.0, p.z * 26.0));
                    c *= (0.55 + 0.6 * g + 0.18 * f) * (0.8 + 0.4 * o) * lerp(0.18, 1.0, smoothstep(0.0, 0.035, at) * smoothstep(1.0, 0.965, at));
                    rough = 0.62; metal = 0.0;
                }
                float wide = fwidth(i.uv.y) * 512.0 / 8.0 * 0.5 + 0.02;
                if (i.uv.x >= 0.0) c = lerp(c, Real(_Ink.rgb), smoothstep(0.5 - wide, 0.5 + wide, tex2D(_SplitDigits, i.uv).r));

                float3 f0 = lerp(float3(0.04, 0.04, 0.04), c, metal), soft = 0.0, hard = 0.0, to = _SplitKey.xyz - p;
                float far = length(to), cone = smoothstep(_SplitAim.w, _SplitHue.w, dot(normalize(to), normalize(_SplitKey.xyz - _SplitAim.xyz)));
                if (cone > 0.0) Shine(to / far, _SplitHue.rgb * (_SplitKey.w * cone / (far * far) * SHADOW_ATTENUATION(i)), n, eye, rough, f0, soft, hard);
                Shine(float3(0.1193, 0.5369, -0.8352), float3(1.0, 0.815, 0.624) * _SplitSky.y, n, eye, rough, f0, soft, hard);
                soft += lerp(float3(0.0423, 0.0160, 0.0070), float3(0.2747, 0.3467, 0.5776), n.y * 0.5 + 0.5) * _SplitSky.x;
                for (int k = 0; k < 8; k++)
                {
                    to = _SplitLamp[k].xyz - p; far = max(length(to), 0.1);
                    float end = far / max(_SplitLamp[k].w, 0.01); end *= end; end = saturate(1.0 - end * end);
                    if (end > 0.0) Shine(to / far, _SplitFire[k].rgb * (pow(far, -1.8) * end * end), n, eye, rough, f0, soft, hard);
                }
                float3 o = c * (1.0 - metal) * soft + hard + c * own;
                float away = dot(p - _WorldSpaceCameraPos, -UNITY_MATRIX_V[2].xyz);
                o = LinearToGammaSpace(Tone(o));
                return float4(lerp(o, float3(0.043, 0.031, 0.027), smoothstep(_SplitFog.x, _SplitFog.y, abs(away))), 1.0);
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
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; v.vertex.xyz = Fallen(v); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
