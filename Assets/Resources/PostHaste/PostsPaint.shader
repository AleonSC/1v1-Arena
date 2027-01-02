// Post Haste, the last of three: hills and a sun behind what PostsBody.shader has drawn, a brush round everything, and then the
// paper it is all on. Between those two PostsMarks.shader adds the strokes and the blots.
Shader "Hidden/Posts/Paint"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        #include "PostsInk.cginc"

        sampler2D _MainTex, _PostsDrawn;
        sampler2D_float _PostsShape;
        float4 _PostsRight, _PostsUp, _PostsAhead; // to the edges of the picture, and into it
        float4 _PostsDisc;   // the sun in it: how far round, how far up, how big
        float _PostsRound;   // how far round the eye has turned by now, if it goes all the way round: the hills behind the seam don't fit together. 0 in a fight
        float4 _PostsMood;   // x: how hard something has just landed: the hills go; y: how little is left of whoever looks

        float4 Shape(float2 uv) { return tex2Dlod(_PostsShape, float4(uv, 0, 0)); }

        float Ridge(float x, float s, float k) { return Fbm(float2(x * k + s * 17.3, s * 3.1)) - 0.42 + 0.18 * abs(sin(x * k * 0.9 + s * 5)); }

        float3 Sky(float3 d, float2 px)
        {
            float az = atan2(d.x, d.z), el = d.y / max(length(d.xz), 0.01), under = saturate(-el * 40);
            float3 c = 1;
            az -= 6.2832 * floor((az - _PostsRound) / 6.2832 + 0.5);
            if (el < 0) { el *= -1.25; az += (Fbm(float2(az * 9, el * 90)) - 0.48) * 0.05; } // the lake is a mirror, nearly
            // The sun: one round stroke
            float2 to = float2(az - _PostsDisc.x, el - _PostsDisc.y);
            to.x -= 6.2832 * floor(to.x / 6.2832 + 0.5);
            float r = length(to) + (Fbm(px / 16) - 0.48) * 0.014;
            c = lerp(c, float3(0.80, 0.13, 0.08), smoothstep(_PostsDisc.z, _PostsDisc.z * 0.95, r) * (0.80 + 0.34 * Fbm(px / 30)));
            // Four rows of hills, each in the mist of the one before
            for (int i = 0; i < 4; i++)
            {
                float s = i + 1, k = 1.5 + s * 0.75, y = 0.37 - 0.095 * s + Ridge(az, s, k) * (0.70 - 0.09 * s);
                float dd = y - el, dry = Fbm(px / float2(30, 11) + s * 9) - 0.48;
                float top = smoothstep(0, 0.012 + 0.01 * s, dd + dry * 0.022), fade = exp(-max(dd, 0) * (4.2 + s * 0.9));
                float much = top * fade * (0.22 + 0.15 * s) * (0.62 + 0.8 * Fbm(float2(az * 26 + s, el * 6 + az * 9))) * (1 + 0.35 * dry);
                c = lerp(c, float3(0.10, 0.115, 0.14), clamp(much, 0, 0.92));
                c = lerp(c, 1, top * (1 - fade) * 0.62);
            }
            if (under > 0) return lerp(c, 1, 0.35 * under);
            // Geese, on their way
            for (int b = 0; b < 7; b++)
            {
                float side = b % 2 == 0 ? 1 : -1, row = (b + 1) / 2;
                float2 q = float2(az - _PostsDisc.x - 0.30 - 0.012 * _PostsTime * 0.2 + side * row * 0.030, el - _PostsDisc.y - 0.03 + row * 0.014 - side * row * 0.004);
                q.x -= 6.2832 * floor(q.x / 6.2832 + 0.5);
                q /= 0.0125;
                float wing = abs(q.y - (0.55 + 0.45 * sin(_PostsTime * 5 + b * 1.7)) * abs(q.x) * (1.3 - abs(q.x)) * 1.1);
                c = lerp(c, float3(0.10, 0.115, 0.14), 0.85 * smoothstep(0.30, 0.12, wing) * smoothstep(1.05, 0.85, abs(q.x)));
            }
            return c;
        }

        float4 fragPicture(v2f_img i) : SV_Target
        {
            float2 uv = i.uv, at = uv * _PostsSize.xy, px = at / _PostsSize.z;
            float3 d = normalize(_PostsAhead.xyz + _PostsRight.xyz * (uv.x * 2 - 1) + _PostsUp.xyz * (uv.y * 2 - 1));
            float4 drawn = tex2Dlod(_PostsDrawn, float4(uv, 0, 0));
            float3 sky = lerp(Sky(d, px), 1, _PostsMood.x * 0.8);
            float3 c = drawn.rgb + sky * (1 - drawn.a);

            // The brush: thick and thin, never quite where it should be, and dry in places
            float thick = Fbm(px / 70), dry = Fbm(float2(px.x + px.y, px.x - px.y) / float2(22, 5)), e = 0;
            float2 off = (float2(Soft(px / 19), Soft(px / 19 + 40)) - 0.5) * 3.2 * _PostsSize.z / _PostsSize.xy;
            float4 here = Shape(uv + off);
            bool nothing = here.w <= 0 || here.z > 0.85;
            float z0 = nothing ? 70 : here.w, wide = (1 + 3.4 * smoothstep(0.32, 0.68, thick) + 2 * _PostsMood.x) * _PostsSize.z;
            for (int n = 0; n < 12; n++)
            {
                float s, k;
                sincos(n * 0.5236, s, k);
                float4 q = Shape(uv + off + float2(k, s) * wide * (n % 2 == 0 ? 1 : 0.55) / _PostsSize.xy);
                bool none = q.w <= 0 || q.z > 0.85;
                float z = none ? 70 : q.w;
                float line1 = smoothstep(0.02, 0.07, (z0 - z) / min(z0, z)); // something nearer begins here
                if (!nothing && !none && z0 < 20 && z < 20) line1 = max(line1, max(smoothstep(0.011, 0.02, abs(q.z - here.z)) * 0.55, smoothstep(0.75, 1.25, length(q.xy - here.xy)) * 0.5));
                e += line1;
            }
            e = smoothstep(0.10, 0.42, e / 12) * smoothstep(0.78, 0.60, dry * 1.05);
            return float4(lerp(c, float3(0.05, 0.055, 0.07), e * 0.93), 1);
        }

        float4 fragPaper(v2f_img i) : SV_Target
        {
            float2 px = i.uv * _PostsSize.xy / _PostsSize.z;
            // Ink creeps a little way into it
            float2 creep = (float2(Soft(px / 3), Soft(px / 3 + 9)) - 0.5) * 1.5 * _PostsSize.z / _PostsSize.xy;
            float3 c = tex2Dlod(_MainTex, float4(i.uv + creep, 0, 0)).rgb * 0.7 + tex2Dlod(_MainTex, float4(i.uv - creep * 1.7, 0, 0)).rgb * 0.3;
            float fibre = (Fbm(float2(px.x / 60, px.y / 3)) + Fbm(float2(px.x / 3, px.y / 46))) * 0.5;
            float3 paper = lerp(float3(0.985, 0.968, 0.920), float3(0.945, 0.915, 0.845), smoothstep(0.3, 0.75, Fbm(px / 260))) * (0.965 + 0.07 * fibre);
            float2 q = i.uv - 0.5;
            float rim = dot(q, q);
            paper *= 1 - rim * 0.20;
            // Not much left: red comes in from the edges
            float soak = _PostsMood.y * smoothstep(0.16, 0.62, rim + (Fbm(px / 60) - 0.48) * 0.35);
            paper *= lerp(1, float3(0.93, 0.36, 0.28), soak * 0.75);
            c *= paper;
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            return float4(c, 1);
        }
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragPicture
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragPaper
            ENDCG
        }
    }
}
