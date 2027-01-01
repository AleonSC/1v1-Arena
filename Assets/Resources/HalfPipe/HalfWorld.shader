// Everything solid in Half Light, and its sky. TEXCOORD0: how far round, how far along, how much of a tunnel it is, what it is:
// 0 the pipe, 1 rails and hoops, 2 towers, 3 gates, 4 a bike, 5 a piece of something, 9 the sky.
// What glows is written into the film's alpha: 0.4 in the light of whoever sits here, -0.4 in their rival's.
Shader "Arena/HalfPipe/World"
{
    Properties
    {
        _Bike ("Whose: 0 or 1", Float) = 0
        _Heat ("How much it dashes", Float) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "HalfPipe.cginc"

            float _Bike, _Heat;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 at : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float4 at : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.color = v.color;
                o.at = v.at;
                return o;
            }

            float Line(float f, float w) { return 1.0 - 0.28 * 0.6 * (1.0 - smoothstep(w * 0.4, w * 1.6, f)); }

            // The floor under a wheel: its lines, two dark stripes, arrows, the line at the end, shadows and light
            float3 Pipe(float4 at, float l, float fr, float3 mirrored)
            {
                float2 p = float2(at.x / 20.0, at.y / 40.0), f = abs(frac(p + 0.5) - 0.5), w = fwidth(p);
                float shut = at.z, r = abs(frac(at.y / 50.0) - 0.5) * 2.0;
                float3 c = lerp(float3(0.66, 0.76, 0.88), float3(1.0, 0.985, 0.96), smoothstep(-0.02, 0.03, l - 0.22)); // the far wall's own shadow falls across it
                c = lerp(c, lerp(float3(0.72, 0.79, 0.87), float3(1.0, 1.0, 1.0), r * r * 0.8 + 0.12), shut);
                c *= Line(f.x, max(w.x, 0.0016)) * Line(f.y, max(w.y, 0.0005));
                float a = abs(at.x);
                if (abs(a - 60.0) < 1.5) c *= float3(0.2, 0.24, 0.3);
                if (abs(a - 64.0) < 0.5) c *= float3(0.35, 0.4, 0.46);

                float fine = max(w.y * 40.0, 0.02);
                for (int i = 0; i < 6; i++)
                {
                    float2 q = float2(abs(Wrap(at.x - _HalfPads[i].y)) * Degree, at.y - _HalfPads[i].x);
                    if (q.x > 2.8 || q.y < -9.0 || q.y > 11.0) continue;
                    float v = (q.y + q.x * 1.76 + 8.0) / 6.0, m = abs(frac(v) - 0.5);
                    float ink = smoothstep(0.22 + fine / 6.0, 0.22 - fine / 6.0, m) * step(0.0, v) * step(v, 3.0) * smoothstep(2.8, 2.74, q.x);
                    c = lerp(c, lerp(c * float3(0.2, 0.24, 0.3), float3(1.0, 1.0, 1.0), _HalfPads[i].z), ink * _HalfPads[i].w);
                }
                if (abs(at.y - 15604.0) < 4.0) { float2 t = floor(float2(at.x / 11.459, at.y * 0.5)); if (frac((t.x + t.y) * 0.5) > 0.25) c *= float3(0.2, 0.24, 0.3); }

                c *= 1.0 - 0.55 * max(Under(0, at.xy), Under(1, at.xy));
                for (int k = 0; k < 2; k++) { float2 n = Near(k, at.xy); c = lerp(c, _HalfC[k].rgb, n.y * (exp(-n.x / 1.5) * 0.62 + exp(-n.x / 5.0) * 0.16)); }
                return lerp(c, lerp(mirrored, float3(1.0, 1.0, 1.0), shut), 0.05 + fr * 0.5);
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 view = i.world - _WorldSpaceCameraPos;
                float far = length(view), kind = i.at.w;
                view /= far;
                if (kind > 8.5) return float4(Sky(view), 0.0);
                float3 n = normalize(i.normal);
                if (dot(n, view) > 0.0) n = -n;
                float l = dot(n, _HalfSun.xyz), lit = max(l, 0.0), fr = pow(1.0 - abs(dot(n, view)), 5.0), glow = 0.0;
                float3 c, away = reflect(view, n), mirrored = float3(0.0, 0.0, 0.0);
                if (kind < 0.5 && i.at.z < 1.0 || kind > 3.5 && kind < 4.5) mirrored = Sky(normalize(float3(away.x, abs(away.y), away.z)));
                if (kind < 0.5) c = Pipe(i.at, l, fr, mirrored);
                else if (kind < 1.5) c = lerp(lerp(float3(0.55, 0.64, 0.75), float3(1.0, 1.0, 1.0), smoothstep(-0.1, 0.4, l)), float3(1.0, 1.0, 1.0), i.at.z);
                else if (kind < 2.5)
                {
                    c = lerp(float3(0.63, 0.74, 0.87), float3(1.0, 0.99, 0.97), smoothstep(-0.05, 0.1, l));
                    c = lerp(c, c * float3(0.72, 0.85, 0.95), step(0.3, frac(i.at.y * 0.16)) * 0.55);
                }
                else if (kind < 3.5) c = float3(1.0, 0.8, 0.05) * (0.65 + 0.4 * lit);
                else if (kind < 4.5)
                {
                    // What it is made of is in the colour's alpha: 0 paint and cloth, 0.25 lacquer in the rider's colour, 0.5 metal, 1 light
                    float3 own = lerp(_HalfC[0].rgb, _HalfC[1].rgb, _Bike);
                    float made = i.color.a, tint = step(0.15, made) * step(made, 0.35), metal = step(0.35, made) * step(made, 0.75);
                    c = lerp(i.color.rgb, own * 0.8 + 0.02, tint) * (0.42 + 0.35 * (0.5 + 0.5 * n.y) + 0.45 * lit);
                    c = lerp(c, lerp(mirrored, mirrored * float3(0.80, 0.84, 0.90), metal), 0.1 + fr * 0.6 + tint * 0.10 + metal * (0.42 - fr * 0.2));
                    float shine = max(dot(away, _HalfSun.xyz), 0.0);
                    c += pow(shine, 60.0) * 0.7 + pow(shine, 400.0) * (tint + metal) * 1.2;
                    if (made > 0.75) { c = lerp(own * 1.05, float3(1.0, 1.0, 1.0), 0.10 + 0.25 * pow(abs(dot(n, view)), 3.0) + _Heat * 0.5); glow = (0.4 + 0.35 * _Heat) * (1.0 - 2.0 * _Bike); }
                }
                else c = i.color.rgb * (0.65 + 0.4 * lit);
                // The towers come up a row at a time, by how far along the track they stand
                bool tower = kind > 1.5 && kind < 2.5;
                return float4(Air(c, view, far, smoothstep(_HalfFar.x, _HalfFar.y, tower ? i.at.x - _HalfFar.z : far)), glow);
            }
            ENDCG
        }
    }
}
