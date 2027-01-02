// Everything out of reach: stars, the nebula (Art/ClaimJumpers/textures.py), the sun and the gas giant with its rings. Drawn behind all the
// rest, on a ball that goes along with the camera.
Shader "Arena/Claim Sky"
{
    Properties { _MainTex ("Planet", 2D) = "gray" {} _Rings ("Rings", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue" = "Geometry+450" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Claim.cginc"
            sampler2D _MainTex, _Rings;

            static const float SIZE = 0.37;                                  // of the planet: the sine of half the angle it takes up
            static const float3 AXIS = float3(0.3162, 0.8733, 0.3710);       // it is tilted, and so are its rings

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                o.way = vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(_WorldSpaceCameraPos + normalize(vertex.xyz) * 100, 1));
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 1e-6;
                #else
                o.pos.z = o.pos.w * 0.999999;
                #endif
                return o;
            }

            float3 Hash3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }

            // One in every cell or fewer. They never get smaller than a pixel, so they don't flicker.
            half3 Stars(float3 way, float cells, float chance, float pixel)
            {
                float3 cell = floor(way * cells), luck = Hash3(cell + 0.5), at = normalize(cell + 0.25 + 0.5 * Hash3(cell + 7.7));
                float size = max(0.0008, pixel * 0.8), off = length(way - at) / size;
                return lerp(half3(1, 0.72, 0.5), half3(0.62, 0.8, 1), luck.z) * (step(luck.x, chance) * (0.07 + 4 * pow(luck.y, 14)) * exp(-off * off));
            }

            half4 Ring(float3 from) // from: from the middle of the planet, in its own size
            {
                float r = length(from), u = (r - 1.32) / 1.02;
                half4 c = tex2Dlod(_Rings, float4(saturate(u), 0.5, 0, 0));
                half fine = 0.72 + 0.28 * Noise(float2(r * 46, 0.5)) - 0.35 * smoothstep(0.03, 0.0, abs(u - 0.62));
                return half4(Lin(c.rgb), c.a * fine * smoothstep(0, 0.02, u) * smoothstep(1, 0.97, u));
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way), sun = _ClaimSun.xyz;
                float pixel = length(fwidth(way));
                half3 cloud = Nebula(way, 0);
                half thick = dot(cloud, half3(0.4, 0.4, 0.4));
                half3 c = cloud * 1.05 + (Stars(way, 38, 0.30, pixel) + Stars(way.zxy, 83, 0.20, pixel) * 0.6 + Stars(way.yzx, 170, 0.12, pixel) * 0.35) * saturate(1.15 - thick * 3);
                // The sun, too bright to look at
                float close = length(way - sun);
                c += half3(1, 0.93, 0.8) * (6 * smoothstep(0.034, 0.028, close) + 0.55 * exp(-close * close * 160) + 0.14 * exp(-close * close * 14) + 0.05 / (1 + close * close * 220));

                // The planet. The eye is at 0, its middle is at PLANET
                float b = dot(way, PLANET), det = b * b - (1 - SIZE * SIZE), near = 1e5;
                float3 east = normalize(cross(AXIS, float3(0, 0, 1))), north = cross(east, AXIS);
                float lies = dot(way, AXIS), reach = lies == 0 ? -1 : dot(PLANET, AXIS) / lies;
                half4 ring = 0;
                if (reach > 0)
                {
                    float3 at = (way * reach - PLANET) / SIZE;
                    ring = Ring(at);
                    float down = dot(at, sun);
                    half dark = down < 0 ? smoothstep(0.94, 1.03, length(at - sun * down)) : 1; // the planet's shadow lies across them
                    ring.rgb *= (0.12 + 1.35 * dark) * half3(1, 0.93, 0.84);
                }
                float edge = 1 - saturate((SIZE - sqrt(max(0, 1 - b * b))) / 0.004 + 0.5);
                if (b > 0 && edge < 1)
                {
                    near = b - sqrt(max(det, 0));
                    float3 n = normalize(way * near - PLANET);
                    float2 uv = float2(atan2(dot(n, east), dot(n, north)) * 0.159155 + 0.5 + _ClaimSun.w * 0.0006, asin(clamp(dot(n, AXIS), -1, 1)) * 0.31831 + 0.5);
                    half3 body = Lin(tex2Dlod(_MainTex, float4(uv, 0, 0.6)).rgb);
                    float light = dot(n, sun), up = dot(sun, AXIS), climb = -dot(n, AXIS) / up;
                    half shade = climb > 0 ? 1 - 0.7 * Ring(n + sun * climb).a : 1;                              // and theirs across it
                    half face = saturate(-dot(n, way));
                    body = body * (smoothstep(-0.12, 0.75, light) * shade * 1.05 * half3(1.06, 0.98, 0.9) + 0.012) * lerp(0.55, 1, pow(face, 0.55));
                    body += half3(0.85, 0.52, 0.28) * pow(1 - face, 3.2) * smoothstep(-0.25, 0.5, light) * 0.55;   // air
                    c = lerp(body, c, edge);
                }
                // A glow round its lit side
                float3 side = normalize(way - PLANET * b);
                c += half3(0.9, 0.5, 0.24) * exp(-max(0, sqrt(max(0, 1 - b * b)) - SIZE) * 30) * step(0, b) * edge * saturate(dot(side, sun) * 0.6 + 0.5) * 0.30;
                if (reach > 0 && reach < near) c = lerp(c, ring.rgb, ring.a);
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
