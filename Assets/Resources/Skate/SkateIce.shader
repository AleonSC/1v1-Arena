// The ice over what it mirrors (SkateDeep, SkateMirror): black ice with old cracks and scratches, blown snow, the skaters'
// shadows, and the places where it's too thin.
Shader "Arena/SkateIce"
{
    Properties
    {
        _Main ("Scratches, cracks, frost, bubbles", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry-16" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            Offset 0, -2 // only just in front of what SkateDepth drew, however this machine rounds
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Skate.cginc"

            sampler2D _Main;
            float4 _SkatePatch[15];  // thin ice: s, x, how long, how wide
            float4 _SkateBroken[15]; // how long ago it broke, or below 0; which way it looks odd
            float4 _SkateFeet[4];    // every foot: x and z on the map, how high it is, how dark its shadow

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; float3 world : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.at = v.uv; // metres: across, and along
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float2 at = i.at;
                float3 to = _WorldSpaceCameraPos - i.world;
                float far = length(to);
                float3 view = to / far;
                half facing = saturate(view.y);
                half3 light = AirAt(at.yx);

                half4 tex = tex2D(_Main, at / 7.0);
                half4 deep = tex2D(_Main, (at - view.xz * (0.10 / max(view.y, 0.12))) / 4.3 + 0.37); // bubbles, a hand's breadth down
                half4 wide = tex2D(_Main, at / float2(23, 41) + 0.21);
                half edge = smoothstep(2.6, 4.9, abs(at.x)), start = smoothstep(26, 6, abs(at.y));
                half scratch = tex.r * (0.45 + 0.75 * wide.b + 0.5 * start), crack = tex.g * 0.8;
                half frost = saturate(tex.b * (0.20 + 1.3 * edge) + wide.b * 0.22 + smoothstep(4.35, 4.8, abs(at.x) + tex.b * 0.4) * 0.8);

                // Thin ice: dark and wet, webbed with cracks, in a rim of hoar frost. Once broken, open water.
                half thin = 0, rim = 0, open = 0, lip = 0;
                float2 wave = 0;
                for (int k = 0; k < 15; k++)
                {
                    float2 d = at.yx - _SkatePatch[k].xy;
                    if (abs(d.x) > 5) continue;
                    float2 q = d / _SkatePatch[k].zw;
                    float turn = atan2(q.y, q.x), r = length(q);
                    float ragged = 1 + 0.07 * sin(turn * 3 + k * 1.7) + 0.05 * sin(turn * 7 + k * 4.1) + 0.03 * sin(turn * 13 + k);
                    r /= ragged;
                    thin = max(thin, smoothstep(1.06, 0.92, r));
                    rim = max(rim, smoothstep(0.20, 0.0, abs(r - 1.02)));
                    float since = _SkateBroken[k].x;
                    if (since >= 0)
                    {
                        float hole = 0.86 + 0.06 * sin(turn * 9 + k * 2.3) + 0.05 * sin(turn * 17 + k);
                        open = max(open, smoothstep(hole + 0.02, hole - 0.02, r));
                        lip = max(lip, smoothstep(0.07, 0, abs(r - hole - 0.02)));
                        float ring = sin(r * 19 - since * 11) * exp(-since * 0.9) + 0.35 * sin(d.x * 9 + _Time.y * 2.1) * sin(d.y * 8 - _Time.y * 1.7) * 0.4;
                        wave += normalize(d + 1e-4) * ring * 0.05;
                    }
                }
                half4 web = tex2D(_Main, at / 2.1 + 0.13);
                half shatter = saturate(web.g * 1.6 + web.r * 0.35) * thin * (1 - open);

                half near = 1;
                for (int f = 0; f < 4; f++)
                {
                    float2 d = i.world.xz - _SkateFeet[f].xy;
                    float w = 0.20 + _SkateFeet[f].z * 1.4;
                    near *= 1 - _SkateFeet[f].w * 0.8 * exp(-dot(d, d) / (w * w)) / (1 + _SkateFeet[f].z * 6);
                }

                // What there is to see of the ice itself, and how much of the mirror it leaves.
                half3 body = half3(0.016, 0.042, 0.060) * (1 - 0.65 * thin) + half3(0.10, 0.17, 0.20) * deep.a * 0.35;
                half white = saturate(scratch * 0.62 + crack + frost * 0.72 + shatter * 1.1 + rim * (0.55 + 0.4 * tex.b) + lip);
                white *= 1 - open;
                half3 paint = lerp(body, half3(0.80, 0.88, 0.96), white);
                half3 c = paint * light * near;
                half mirror = 0.10 + 0.86 * pow(1 - facing, 2.4);
                mirror *= (1 - 0.86 * saturate(frost + rim * 0.6)) * (1 - 0.45 * saturate(scratch + crack + shatter)) * (0.55 + 0.45 * near);
                mirror = lerp(mirror, saturate(mirror * 0.8 + 0.05), open);

                // Paint on the ice: the start and the finish.
                half line0 = smoothstep(0.16, 0.13, abs(at.y)), line1 = step(abs(at.y - 940), 0.75);
                if (line0 + line1 > 0 && abs(at.x) < 4.62)
                {
                    float2 box = floor(float2(at.x / 0.5, (at.y - 940) / 0.5));
                    half dark = frac((box.x + box.y) * 0.5) * 2;
                    half3 dye = line1 > 0 ? lerp(half3(0.85, 0.86, 0.84), half3(0.03, 0.03, 0.035), dark) : half3(0.70, 0.05, 0.04);
                    half k = max(line0, line1) * (0.82 - 0.4 * tex.r);
                    c = lerp(c, dye * light * near, k);
                    mirror *= 1 - 0.7 * k;
                }
                // Scratches glitter where the low light runs across them.
                float3 half0 = normalize(normalize(SUN + float3(0, max(0.12, _SkateSun.y), 0)) + view);
                c += Haze(SUN) * (scratch * 0.6 + white * 0.15) * pow(saturate(half0.y), 24) * 0.9 * (1 - open);
                // Water: a ring of light on every ripple.
                c += open * lerp(light, Haze(SUN), 0.4) * saturate((wave.x + wave.y) * 14 - 0.25) * 0.16;

                // The air in between, as over everything else; what's mirrored has had its own.
                float k2 = 1 - exp(-pow(far * THICK, 1.5));
                c = lerp(c, Haze(-to) * 0.8, k2);
                #ifdef UNITY_COLORSPACE_GAMMA
                return Out(Calm(c) * (1 - mirror), 1 - pow(mirror, 0.75));
                #else
                return Out(Calm(c) * (1 - mirror), 1 - mirror);
                #endif
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
