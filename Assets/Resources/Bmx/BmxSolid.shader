// Everything solid in Big Air: vertex colours in sun and shade. Alpha says what it's made of, and the grain is worked out from where it is:
//   1 = paint and cloth, 0.8 = plywood, 0.6 = concrete, 0.4 = steel, 0.2 = lit from inside
Shader "Bmx/Solid"
{
    Properties
    {
        _Still ("Grain sits on the thing, not in the world", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert nolightmap
        #pragma target 3.0

        struct Input { float4 color : COLOR; float3 worldPos; float3 up; };
        float _Still;

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.up = UnityObjectToWorldNormal(v.normal);
        }

        float hash (float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }

        float speckle (float2 p)
        {
            float2 i = floor(p), f = frac(p);
            f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), f.x), f.y);
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 c = IN.color.rgb, p = IN.worldPos;
            float a = IN.color.a, shine = 0.12, metal = 0.0, glow = 0.0;
            float2 q = abs(IN.up.y) > 0.45 ? p.xz : abs(IN.up.x) > abs(IN.up.z) ? p.zy : p.xy;
            if (_Still < 0.5)
            {
                if (a > 0.7 && a < 0.9)
                {
                    // Sheets of plywood, 2.4 by 1.2, each a little different, with screws and tyre marks
                    float2 sheet = q / float2(2.4, 1.2), cell = floor(sheet), at = frac(sheet);
                    float2 edge = min(at, 1.0 - at) * float2(2.4, 1.2);
                    float seam = smoothstep(0.004, 0.016, min(edge.x, edge.y));
                    float grain = speckle(float2(q.x * 2.2 + hash(cell) * 40.0, q.y * 46.0)) * 0.5 + speckle(float2(q.x * 7.0, q.y * 130.0)) * 0.3;
                    c *= (0.86 + 0.16 * hash(cell + 7.0)) * (0.84 + 0.30 * grain) * lerp(0.45, 1.0, seam);
                    float marks = speckle(float2(q.x * 0.9 + q.y * 0.35, q.y * 7.0 - q.x * 1.1)) * speckle(q * 0.6 + 4.0);
                    c *= 1.0 - 0.35 * smoothstep(0.42, 0.7, marks);
                    shine = 0.28;
                }
                else if (a > 0.5 && a < 0.7)
                {
                    float2 slab = frac(q / 4.0), edge = min(slab, 1.0 - slab) * 4.0;
                    float wide = speckle(q * 0.35) * 0.6 + speckle(q * 1.7) * 0.4, fine = speckle(q * 38.0);
                    c *= (0.82 + 0.26 * wide) * (0.92 + 0.12 * fine) * lerp(0.62, 1.0, smoothstep(0.008, 0.035, min(edge.x, edge.y)));
                    float marks = speckle(float2(q.x * 0.5 - q.y * 0.4, q.y * 5.0 + q.x * 3.0)) * speckle(q * 0.25 + 9.0);
                    c *= 1.0 - 0.28 * smoothstep(0.45, 0.7, marks);
                    shine = 0.18 + 0.2 * wide;
                }
            }
            if (a > 0.3 && a < 0.5) { shine = 0.72; metal = 0.4; }
            if (a < 0.3) glow = 1.0;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            o.Albedo = c * (1.0 - glow);
            o.Emission = c * glow * 1.4;
            o.Smoothness = shine;
            o.Metallic = metal;
            o.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
