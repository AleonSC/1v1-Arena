// Everything there is to see in Tin Bull: things of painted wood, tin and brass on a stage, lit by one large lamp from the left, a weaker one from the
// right, and a row of small ones along the floor. Colours are made in linear light, brighter than white where a lamp shines; BullPage makes an old
// film of that. What a thing is made of is in Art/TinBull/pack.py.
//   the points' colour: red, green, blue, and what it is: 0 paint, 1 brass, 2 tin and iron, 3 a lamp, 4 paint in the rider's colour, 5 gloss,
//   6 cloth, skin and cotton, 7 the floor, 8 the painted sky. TEXCOORD0.x: how much light gets there.
Shader "Arena/Bull Stage"
{
    Properties { _Trim ("The rider's colour", Vector) = (0.5, 0.5, 0.5, 1) _Glow ("How much it shines by itself", Float) = 0 }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    float4 _Trim;
    float _Glow;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv0 : TEXCOORD0; };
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

            float4 _BullLamp; // to where the large lamp is; w: how furious the bull is, 0 to 1
            sampler2D _BullGrain;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float4 own : TEXCOORD3; // where on the thing itself; how much light gets there
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.own = float4(v.vertex.xyz, v.uv0.x);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 Rough(float2 p) { return tex2D(_BullGrain, p); }
            float3 Real(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }

            /// What a shiny thing sees: two lamps, a bright floor and a dark house
            float3 Mirror(float3 r, float sharp)
            {
                float3 c = lerp(float3(0.10, 0.09, 0.08), float3(0.30, 0.31, 0.33), smoothstep(-0.2, 0.9, r.y));
                c += float3(0.55, 0.47, 0.34) * smoothstep(-0.05, -0.6, r.y) * 0.7;
                c += float3(3.4, 3.0, 2.5) * pow(saturate(dot(r, _BullLamp.xyz)), sharp);
                c += float3(1.3, 1.15, 0.95) * pow(saturate(dot(r, float3(0.52, 0.38, -0.765))), sharp * 1.5);
                return c;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world, own = i.own.xyz, eye = normalize(p - _WorldSpaceCameraPos), c = Real(i.color.rgb);
                float kind = floor(i.color.a * 255.0 + 0.5), open = i.own.w;
                if (kind > 3.5 && kind < 4.5) c = Real(_Trim.rgb);

                if (kind > 7.5)
                {
                    // The sky: canvas, with clouds brushed on
                    float4 a = Rough(p.xy * float2(0.011, 0.017)), b = Rough(p.xy * float2(0.035, 0.05) + 0.4);
                    float f = p.y / 14.0 + (a.b - 0.5) * 0.9 + (b.b - 0.5) * 0.3;
                    c = lerp(float3(0.30, 0.34, 0.33), float3(0.10, 0.15, 0.19), smoothstep(0.05, 0.42, f));
                    c = lerp(c, float3(0.025, 0.04, 0.065), smoothstep(0.38, 0.85, f)) * (0.8 + 0.4 * b.a);
                    return float4(c * 0.62, 1.0);
                }

                // Brushed on by hand: long strokes, darker blots
                bool floor_ = kind > 6.5, metal = kind > 0.5 && kind < 2.5, soft = kind > 5.5 && kind < 6.5, gloss = kind > 4.5 && kind < 5.5;
                float2 at = floor_ ? p.xz * float2(0.07, 0.12) : float2(own.x + own.z * 0.83, own.y * 0.45 + own.z * 0.3) * (abs(own.x) > 8.0 ? 0.12 : 0.24);
                float4 s = Rough(at), t = Rough(at * 4.3 + 0.37);
                float much = soft ? 0.25 : gloss ? 0.12 : metal ? 0.62 : 1.0;
                c *= max(0.35, 1.0 + ((s.a - 0.5) * 0.6 + (s.b - 0.5) * 0.7 + (t.a - 0.5) * 0.4 + (t.b - 0.5) * 0.3) * much);
                n = normalize(n + float3(t.a - 0.5, t.b - 0.5, s.a - 0.5) * (soft || gloss ? 0.05 : 0.17));

                float shade = SHADOW_ATTENUATION(i), key = saturate(dot(n, _BullLamp.xyz)) * shade;
                float fill = saturate(dot(n, float3(0.52, 0.38, -0.765)) * 0.8 + 0.2), low = saturate(dot(n, float3(0.0, -0.42, -0.907)) * 0.75 + 0.25) * exp(-max(p.y - 0.4, 0.0) * 0.42) * saturate(1.0 - (p.z - 2.0) / 9.0);
                float dark = lerp(1.0, open, 0.85);
                float far = smoothstep(3.5, 12.0, p.z); // the lamps are in front
                float3 light = float3(1.0, 0.9, 0.74) * (key * lerp(1.0, open, 0.35) * lerp(1.75, 0.62, far)) + float3(1.0, 0.92, 0.8) * (fill * dark * lerp(0.26, 0.10, far)) + float3(1.0, 0.62, 0.32) * (low * dark * 0.42);
                light += lerp(float3(0.05, 0.05, 0.05), float3(0.13, 0.145, 0.165), n.y * 0.5 + 0.5) * dark;
                if (kind > 6.5) light *= lerp(1.0, 0.55, smoothstep(5.0, 9.0, length(p.xz - float2(0, 1.5))));

                float3 o;
                if (metal)
                {
                    bool brass = kind < 1.5;
                    float3 r = reflect(eye, n);
                    float spec = dark * lerp(0.45, 1.0, shade);
                    o = c * light * (brass ? 0.40 : 0.62) + (brass ? c * 1.0 : c * 0.33 + 0.015) * Mirror(r, brass ? 26.0 : 9.0) * spec;
                }
                else
                {
                    o = c * light;
                    float3 half_ = normalize(_BullLamp.xyz - eye);
                    if (gloss) o += 0.75 * pow(saturate(dot(n, half_)), 60.0) * shade + 0.03;
                    else if (!soft && !floor_) o += 0.07 * pow(saturate(dot(n, half_)), 14.0) * shade;
                }
                if (kind > 2.5 && kind < 3.5) o = c * (2.2 + 2.6 * _Glow);
                return float4(max(o, 0.0), 1.0);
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
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
