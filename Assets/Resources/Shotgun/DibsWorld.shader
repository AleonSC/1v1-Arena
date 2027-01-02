// Everything solid in Shotgun but the asphalt (DibsGround): the shop, the cars, and whoever runs past them. One cold light from behind the
// storm, a little from behind the camera, and warm lamps and fires (the twelve that matter most, see DibsView).
//   the points' colour: red, green, blue, and what it is: 0-100 how shiny, 101-200 how much it glows, 220 the shop's floor, 230 the sky,
//   241 a car's paint, 242 chrome, 243 what no rain gets to (Art/Shotgun/pack.py)
//   people have bones: which ones in the first texture coordinates, and how much of each in the second
//   some have a picture on: where on it, a colour that it lets through, and whether this corner has it on, in the third
Shader "Arena/Dibs World"
{
    Properties { _Own ("A colour over its own, and how much of it", Vector) = (0, 0, 0, 0) _Glow ("How much more it glows by itself", Float) = 0 _Skin ("Has bones", Float) = 0 _Hot ("It burns, and how hot", Float) = 0 _Paint ("A car's colour", Vector) = (1, 1, 1, 1) _Painted ("Has a picture on; 2: and folds", Float) = 0 _Main ("Its picture", 2D) = "white" {} _Bumps ("Its folds", 2D) = "bump" {} }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    #include "DibsStorm.cginc"
    #include "DibsSkin.cginc"
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                float4 paint : TEXCOORD4;
                float3 tint : TEXCOORD5;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                Bend(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.paint = v.paint; o.tint = Tint(v.paint.z);
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, n = normalize(i.normal), look = normalize(p - _WorldSpaceCameraPos);
                float kind = floor(i.color.a * 255.0 + 0.5);
                if (kind > 225.0 && kind < 235.0) return Out(Storm(float3(look.x, abs(look.y), look.z), 0.0), 1.0); // below the horizon too: that is what the puddles see
                float3 c = Linear(i.color.rgb);
                if (_Painted * i.paint.w > 0.5) { c *= Picture(i.paint.xy, i.tint); if (_Painted > 1.5) n = Folds(p, n, i.paint.xy); }
                bool lacquer = kind > 240.5 && kind < 241.5, chrome = kind > 241.5 && kind < 242.5, dry = kind > 242.5;
                if (lacquer) c *= Linear(_Paint.rgb);
                c = lerp(c, Linear(_Own.rgb), _Own.a);
                float shine = kind <= 100.0 ? kind * 0.01 : lacquer ? 0.86 : chrome ? 0.9 : dry ? 0.10 : 0.3, glows = kind > 100.0 && kind < 201.0 ? (kind - 100.0) * 0.01 : 0.0, inside = Inside(p);
                if (kind > 215.0 && kind < 225.0)
                {
                    float2 q = p.xz, f = abs(frac(q) - 0.5); float dark = fmod(abs(floor(q.x) + floor(q.y)), 2.0);
                    c = lerp(float3(0.62, 0.55, 0.42), float3(0.33, 0.085, 0.065), dark) * (0.88 + 0.16 * Noise(q * 3.0));
                    c *= 1.0 - 0.45 * smoothstep(0.485, 0.495, max(f.x, f.y));
                    shine = 0.55; n = normalize(float3((Noise(q * 3.0) - 0.5) * 0.02, 1.0, (Noise(q * 3.0 + 5.0) - 0.5) * 0.02));
                }
                else if (inside < 0.5 && !dry) shine = max(shine, 0.42); // it rains on everything
                float far = length(p - _WorldSpaceCameraPos);
                float3 o = Lit(chrome ? c * 0.45 : c, p, n, look, SHADOW_ATTENUATION(i), shine, inside, far);
                if (chrome || lacquer) o += Around(p, n, look, inside) * (chrome ? c * 1.5 : 0.22);
                o = lerp(o, c * (1.0 + 4.5 * glows), saturate(glows * 1.6)) + c * _Glow;
                if (_Hot > 0.0) o = Burns(c, normalize(i.normal), normalize(p - _WorldSpaceCameraPos), _Hot);
                return Out(Mist(o, p, _WorldSpaceCameraPos), 1.0);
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
            v2f vert(appdata v) { v2f o; Bend(v); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
