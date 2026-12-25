// What is outside: stars, a band of dust, and a planet with its dawn. Drawn on the inside of a big box round the ship.
Shader "Arena/DeadAirSpace"
{
    Properties { _Planet ("Which way the planet is, and how big", Vector) = (0.9, -0.12, 0.2, 0.34) _Sun ("Which way the sun is", Vector) = (0.35, 0.25, 0.9, 0) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+400" }
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "DeadAir.cginc"

            float4 _Planet, _Sun;
            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.way = mul(unity_ObjectToWorld, v.vertex).xyz - _WorldSpaceCameraPos;
                return o;
            }

            float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Soft(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                    lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + 1), f.x), f.y), f.z);
            }
            float Cloud(float3 p) { return Soft(p) * 0.5 + Soft(p * 2.1 + 3.1) * 0.25 + Soft(p * 4.3 + 7.7) * 0.13 + Soft(p * 8.7 + 1.3) * 0.07; }

            half3 Stars(float3 d, float many, float cut)
            {
                float3 p = d * many, c = floor(p);
                float h = Hash(c);
                float3 at = c + 0.3 + 0.4 * float3(Hash(c + 7.1), Hash(c + 3.7), Hash(c + 9.3));
                float s = saturate(1 - length(p - at) * 5.5);
                return s * s * step(cut, h) * lerp(half3(0.7, 0.8, 1), half3(1, 0.85, 0.65), Hash(c + 1.9)) * (0.4 + 2.6 * Hash(c + 5.3));
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.way), to = normalize(_Planet.xyz), sun = normalize(_Sun.xyz);
                half3 c = Stars(d, 46, 0.9) + Stars(d, 95, 0.93) * 0.5;
                float band = exp(-pow(dot(d, normalize(float3(0.3, 0.9, -0.35))) * 3.2, 2));
                c += band * Cloud(d * 5) * half3(0.030, 0.026, 0.045);
                // The planet: a ball far away, so big that only a part of it shows.
                float along = dot(d, to), sinR = _Planet.w, cosR = sqrt(1 - sinR * sinR);
                float off = sqrt(saturate(1 - along * along)) / sinR;
                if (along > 0 && off < 1)
                {
                    float3 side = (d - to * along) / sinR;
                    float3 n = normalize(side - to * sqrt(1 - off * off));
                    float day = dot(n, sun), land = Cloud(n * 3.1 + 2), storm = Cloud(n * float3(5, 13, 5) + land * 2);
                    half3 ground = lerp(half3(0.20, 0.09, 0.05), half3(0.52, 0.30, 0.16), smoothstep(0.35, 0.65, storm));
                    c = ground * smoothstep(-0.08, 0.5, day) * 1.1;
                    c += half3(0.9, 0.42, 0.18) * pow(off, 7) * smoothstep(-0.25, 0.4, day) * 0.9;
                }
                else if (along > 0) c += half3(1, 0.45, 0.2) * exp(-(off - 1) * 26) * smoothstep(-0.35, 0.45, dot(normalize(d - to * along), sun)) * 0.8;
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
