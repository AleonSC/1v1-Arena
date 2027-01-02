// Everything that is made of something: the truck, the cars, the two of them, guns, signs. Corners bring what they are made of:
// colour and how open they lie; rough, metal, varnish, dirt; how it glows, 1 for the car's own paint, how far up a back, 1 if the battery feeds it.
Shader "Arena/Shoulder World"
{
    Properties
    {
        _Own ("The car's paint; alpha: 1 burnt out", Vector) = (0.8, 0.8, 0.8, 0)
        _BendA ("How a back bends, three rows", Vector) = (1, 0, 0, 0)
        _BendB ("", Vector) = (0, 1, 0, 0)
        _BendC ("", Vector) = (0, 0, 1, 0)
        _Fill ("Light of its own for people, so that they can always be made out", Float) = 0
        _Hot ("Light it gives by itself", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Cull Off

        CGINCLUDE
        #include "Shoulder.cginc"
        float4 _BendA, _BendB, _BendC;
        float3 Bent(float3 p, float much, float whole) { float4 q = float4(p, whole); return lerp(p, float3(dot(_BendA, q), dot(_BendB, q), dot(_BendC, q)), much); }
        ENDCG

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            float4 _Own, _Hot; float _Fill;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 how : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 how : TEXCOORD2;
                float4 more : TEXCOORD3;
                float3 own : TEXCOORD4;
                SHADOW_COORDS(5)
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = Bent(v.vertex.xyz, v.more.z, 1.0), n = Bent(v.normal, v.more.z, 0.0);
                o.world = mul(unity_ObjectToWorld, float4(p, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(n);
                o.color = v.color; o.how = v.how; o.more = v.more; o.own = v.vertex.xyz;
                v.vertex.xyz = p;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 w = i.world, v = normalize(_WorldSpaceCameraPos - w), n = normalize(i.normal);
                if (dot(n, v) < 0.0 && dot(cross(ddx(w), ddy(w)), n) * dot(cross(ddx(w), ddy(w)), v) < 0.0) n = -n; // the inside of a tin
                float shade = SHADOW_ATTENUATION(i);
                float3 paint = Paint(i.color.rgb);
                paint = lerp(paint, paint * _Own.rgb, saturate(i.more.y));
                float rough = i.how.x, metal = i.how.y, coat = i.how.z, dirt = i.how.w, open = i.color.a;
                // dirt, in blotches that run down
                float3 a = abs(n);
                float2 g = a.y > 0.6 ? i.own.xz : a.x > a.z ? i.own.zy : i.own.xy;
                float big = Noise(g * float2(0.21, 0.13)).r * 0.65 + Noise(g * float2(0.9, 0.4)).g * 0.35, k = saturate((big - 0.42) / 0.3) * dirt;
                paint = lerp(paint, paint * 0.28 + float3(0.10, 0.052, 0.022) * 0.35, k);
                rough = clamp(lerp(rough - 0.06, rough + 0.10 + dirt * 0.25, saturate((big - 0.3) / 0.4)), 0.03, 1.0);
                paint = lerp(paint, 0.012, _Own.a * 0.92); rough = lerp(rough, 0.95, _Own.a); coat *= 1.0 - _Own.a;
                bool inside = abs(w.x) < 1.07 && w.y > 1.24 && w.y < (n.y < 0.0 ? 3.26 : 3.02) && w.z > -0.56 && w.z < 1.75;
                // Cloth, plaster and rubber aren't smooth; and on whatever is wet stand drops, which run down what is steep
                float3 tu = a.y > 0.6 ? float3(1.0, 0.0, 0.0) : a.x > a.z ? float3(0.0, 0.0, 1.0) : float3(1.0, 0.0, 0.0), tv = a.y > 0.6 ? float3(0.0, 0.0, 1.0) : float3(0.0, 1.0, 0.0);
                float near = saturate(1.0 - length(_WorldSpaceCameraPos - w) / 14.0), drops = 0.0; float2 step_ = fwidth(g); float much_ = max(step_.x, step_.y);
                if (near > 0.0)
                {
                    float2 bump = tex2Dlod(_ShNoise, float4(g * 7.0, 0.0, log2(max(much_ * 1792.0, 1.0)))).ba - 0.5; n = normalize(n + (tu * bump.x + tv * bump.y) * (saturate(rough * 1.6 - 0.7) * 0.34 * near));
                    if (RAIN && !inside && coat + metal > 0.25)
                    {
                        float2 q = g * float2(34.0, a.y > 0.6 ? 34.0 : 20.0), of = floor(q); float much = Hash(of + 0.5), size = 0.12 + 0.30 * Hash(of.yx + 7.5); float2 o = frac(q) - 0.5 - (float2(Hash(of + 2.5), Hash(of + 5.5)) - 0.5) * 0.5;
                        float far = length(o) / size; drops = step(far, 1.0) * step(0.45, much) * near * (1.0 - saturate(much_ * 50.0 - 0.3));
                        n = normalize(n + (tu * o.x + tv * o.y) / size * (0.75 * drops));
                    }
                }
                if (RAIN && !inside) { float wet = 0.35 + 0.65 * saturate(n.y); rough *= 1.0 - 0.55 * wet; paint *= 1.0 - 0.3 * wet * (1.0 - metal); coat = max(coat, 0.45 * wet); rough = lerp(rough, 0.05, drops * 0.7); }
                float3 c = Lit(paint, n, v, w, shade, rough, metal, coat, open);
                if (_Fill > 0.0) c += paint * (1.0 - metal) * _Fill * (0.3 + 0.7 * open) * (0.35 + 0.65 * saturate(dot(n, v))) * (RAIN ? lerp(float3(0.05, 0.13, 0.17), float3(0.30, 0.07, 0.13), saturate(n.x * 0.5 + 0.5)) : float3(0.62, 0.52, 0.45)) + _Fill * pow(1.0 - saturate(dot(n, v)), 3.0) * open * (RAIN ? float3(0.05, 0.012, 0.03) : float3(0.09, 0.075, 0.06));
                if (inside) c += (paint + (n.y < -0.7 && w.y > 2.95 ? 0.19 + 0.07 * smoothstep(0.0, 0.05, min(abs(frac(i.own.x * 4.0) - 0.5), abs(frac(i.own.z * 4.0) - 0.5))) : 0.02)) * (1.0 - metal) * (RAIN ? float3(0.05, 0.075, 0.10) : float3(0.30, 0.22, 0.15)); // what comes in by the windows
                float on = i.more.w > 0.5 ? _ShLook.y : 1.0, glow = i.more.x * i.more.x * 130.0 * on * (1.0 - _Own.a);
                c += Paint(i.color.rgb) * glow * (RAIN ? 1.0 : 0.6) + _Hot.rgb;
                return Out(Hazy(c, w), 1.0);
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
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 more : TEXCOORD1; };
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; v.vertex.xyz = Bent(v.vertex.xyz, v.more.z, 1.0); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
