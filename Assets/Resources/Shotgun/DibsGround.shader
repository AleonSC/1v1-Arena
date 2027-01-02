// Shotgun's asphalt and the paint on it, in the rain. Dark and rough, with puddles that show the world upside down (DibsMirror has drawn that
// before), and everywhere else lights that are drawn out into long streaks.
//   what it is, in the points' colour: 210 asphalt, 240 paint (Art/Shotgun/pack.py)
Shader "Arena/Dibs Ground"
{
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "DibsStorm.cginc"
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+200" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend One SrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; SHADOW_COORDS(3) };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal); o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, look = normalize(p - _WorldSpaceCameraPos);
                float far = length(p - _WorldSpaceCameraPos), t = _DibsSun.w, near = saturate(1.0 - far / 45.0);
                bool paint = i.color.a * 255.0 > 225.0;
                // The rain stands in the hollows
                float a = Clouds(p.xz * 0.17 + 3.0), b = Noise(p.xz * 11.0), grit = Hash(floor(p.xz * 52.0));
                float pool = smoothstep(0.415, 0.485, a + (Noise(p.xz * 1.9) - 0.5) * 0.09);
                // Rings where drops come down
                float2 cell = p.xz * 2.6, q = floor(cell); float h = Hash(q), u = frac(t * 1.7 + h * 7.0);
                float2 off = frac(cell) - 0.5 - (float2(h, Hash(q + 9.0)) - 0.5) * 0.4; float r = length(off);
                float ring = sin(clamp((r - u * 0.42) * 46.0, -3.14, 3.14)) * (1.0 - u) * near;
                float2 tilt = (float2(Noise(p.xz * 21.0), Noise(p.xz * 21.0 + 40.0)) - 0.5) * lerp(0.26, 0.012, pool) * (0.3 + 0.7 * near) + off / max(r, 0.01) * ring * 0.045 * pool;
                float3 n = normalize(float3(tilt.x, 1.0, tilt.y));

                float3 c = float3(0.030, 0.036, 0.042) * (0.65 + 0.55 * grit * near + 0.5 * a);
                // Cracks and mended places
                float crack = abs(Noise(p.xz * 0.9 + 0.8 * Noise(p.xz * 2.3)) - 0.5); c *= 0.55 + 0.45 * smoothstep(0.004, 0.018, crack);
                float covers = 1.0;
                if (paint) { covers = smoothstep(0.30, 0.55, b * 0.5 + Noise(p.xz * 2.7) * 0.55) * 0.85; c = Linear(i.color.rgb) * 0.42; }
                c *= lerp(1.0, 0.55, pool);

                float shade = SHADOW_ATTENUATION(i);
                float3 light = float3(0.014, 0.050, 0.075) + _DibsSky.x * float3(0.40, 0.68, 1.0) + Cold * shade * saturate(dot(n, _DibsSun.xyz)) * 0.9, gleam = 0.0, way = reflect(look, n);
                // The cold light lies on it from there to here
                float aside = way.x / max(way.z, 0.05) - _DibsSun.x / _DibsSun.z, high = way.y - _DibsSun.y;
                gleam += Cold * lerp(0.45, 1.0, shade) * exp(-aside * aside * 9.0 - high * high * 7.0) * step(0.0, way.z) * (0.030 + 0.085 * (1.0 - pool) * (0.2 + 1.3 * b * b)) * (0.15 + 1.5 * smoothstep(0.3, 0.7, Noise(p.xz * 0.31 + 11.0)));
                float3 side = normalize(cross(float3(0.0, 1.0, 0.0), look));
                for (int k = 0; k < 12; k++)
                {
                    float3 d, l = Lamp(k, p, d);
                    light += l * saturate(d.y);
                    float4 at = _DibsLamp[k];
                    if (at.w <= 0.0) continue;
                    float3 to = at.xyz - p; float along = max(dot(to, way), 0.0); float3 miss = to - way * along;
                    float s = dot(miss, side); float3 rest = miss - side * s;
                    float wide = 0.20 + 0.075 * along * (1.0 - pool * 0.8), tall = 0.6 + (0.50 - 0.34 * pool) * along;
                    gleam += _DibsHue[k].rgb * exp(-s * s / (wide * wide) - dot(rest, rest) / (tall * tall)) * saturate(1.5 - length(to) / (at.w * 2.6)) * lerp(0.13, 0.05, pool);
                }
                float2 spot = (p.xz - _DibsBeam.xy) / max(_DibsBeam.z, 0.01);
                light += float3(0.90, 0.97, 1.0) * _DibsBeam.w * smoothstep(1.0, 0.80, length(spot));

                float grazes = pow(1.0 - saturate(-look.y), 2.4), film = lerp(0.12, 0.95, grazes) * lerp(0.16, 0.95, pool) * (1.0 + ring * 0.35 * pool);
                float3 o = c * light + gleam;
                float mist = exp(-max(far - 14.0, 0.0) * 0.0052 * _DibsSky.z);
                // What is seen through it has its own mist
                o = lerp(Storm(float3(look.x, 0.04, look.z), 1.0), o, mist);
                float through = saturate(film) * lerp(0.6, 1.0, mist);
                return float4(Out(o, 1.0).rgb * covers, paint ? 1.0 - covers * (1.0 - through) : through);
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
