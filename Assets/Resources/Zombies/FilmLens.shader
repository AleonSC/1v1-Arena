// Zombie Survival's intro: what a camera does to the picture.
Shader "Hidden/ZombieFilmLens"
{
    Properties { _MainTex ("", 2D) = "black" {} }

    CGINCLUDE
        #include "Film.cginc"
        Full vert(float3 v : POSITION) { return Filled(v); }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: whatever moves furthest among those next to each other
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Full i) : SV_Target
            {
                float2 best = 0.0; float most = -1.0; int n = (int)_ZFilmStep.z;
                [loop] for (int k = 0; k < n; k++) { float2 v = tex2Dlod(_ZFilmC, float4(i.uv + _ZFilmStep.xy * (k - (n - 1) * 0.5), 0, 0)).xy; float l = dot(v, v); if (l > most) { most = l; best = v; } }
                return float4(best, 0.0, 1.0);
            }
            ENDCG
        }

        Pass // 1: smeared along the way it moves
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #define TAPS 16
            float4 frag(Full i) : SV_Target
            {
                float2 size = _ZFilmSize.xy, uv = i.uv; float4 me = tex2Dlod(_ZFilmA, float4(uv, 0, 0)); float2 big = tex2Dlod(_ZFilmC, float4(uv, 0, 0)).xy; float pix = length(big * size); if (pix < 0.7) return me;
                float most = size.y * 0.0972; big *= min(1.0, most / pix); pix = min(pix, most);
                float j = Speckle(i.pos.xy) - 0.5, z0 = Far(uv), own = length(tex2Dlod(_ZFilmShape, float4(uv, 0, 0)).xy * size), all = 1.0; float3 sum = me.rgb;
                [loop] for (int n = 0; n < TAPS; n++)
                {
                    float k = (n + 0.5 + j) / TAPS - 0.5; float2 p = uv + big * k; float4 s = tex2Dlod(_ZFilmShape, float4(p, 0, 0)); float z = 1.0 / max(s.z, 0.0025), v = length(s.xy * size), d = abs(k) * pix;
                    float front = saturate(1.0 - (z - z0) / (0.03 * z0)), back = saturate(1.0 - (z0 - z) / (0.03 * z0)), w = min(front * smoothstep(d * 0.9 - 1.0, d + 1.0, v * 0.55) + back * smoothstep(d * 0.9 - 1.0, d + 1.0, own * 0.55), 1.0);
                    sum += tex2Dlod(_ZFilmA, float4(p, 0, 0)).rgb * w; all += w;
                }
                return float4(sum / all, 1.0);
            }
            ENDCG
        }

        Pass // 2: what isn't in focus is soft
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #define TAPS 36
            float Soft(float2 p) { return clamp(1.0 - _ZFilmAir.z / Far(p), -1.2, 1.0) * _ZFilmAir.w * _ZFilmSize.y * 0.013; }
            float4 frag(Full i) : SV_Target
            {
                float2 uv = i.uv, size = _ZFilmSize.xy; float me = Soft(uv), all = 1.0, big = _ZFilmAir.w * size.y * 0.0145, j = Speckle(i.pos.xy) * 6.283; float3 c = tex2Dlod(_ZFilmA, float4(uv, 0, 0)).rgb;
                [loop] for (int n = 0; n < TAPS; n++)
                {
                    float r = sqrt((n + 0.5) / TAPS) * big, th = n * 2.39996 + j; float2 p = uv + float2(cos(th), sin(th)) * r / size; float s = Soft(p), reach = s > me ? min(abs(s), abs(me) * 1.5 + 0.5) : abs(s);
                    float w = smoothstep(r - 1.5, r + 0.5, reach) / max(1.0, reach * reach * 0.02 + 0.6); c += min(tex2Dlod(_ZFilmA, float4(p, 0, 0)).rgb, 14.0) * w; all += w;
                }
                return float4(c / all, 1.0);
            }
            ENDCG
        }

        Pass // 3: glow, half as big each time
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float3 At(float2 uv, float x, float y) { float3 c = tex2Dlod(_ZFilmA, float4(uv + _ZFilmStep.xy * float2(x, y), 0, 0)).rgb; return _ZFilmStep.z > 0.5 ? c / (1.0 + max(c.r, max(c.g, c.b)) * 0.25) : c; }
            float4 frag(Full i) : SV_Target
            {
                float2 u = i.uv;
                return float4((At(u, 0, 0) * 4.0 + At(u, -1, -1) + At(u, 1, -1) + At(u, -1, 1) + At(u, 1, 1) + (At(u, -2, 0) + At(u, 2, 0) + At(u, 0, 2) + At(u, 0, -2)) * 0.5) / 10.0, 1.0);
            }
            ENDCG
        }

        Pass // 4: and back up
        {
            Blend One One
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Full i) : SV_Target
            {
                float3 c = 0.0;
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) c += tex2Dlod(_ZFilmA, float4(i.uv + _ZFilmStep.xy * float2(x, y), 0, 0)).rgb * ((2 - abs(x)) * (2 - abs(y)));
                return float4(c / 16.0 * _ZFilmStep.z, 1.0);
            }
            ENDCG
        }

        Pass // 5: the finished picture, onto the screen
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            sampler2D _MainTex; float4 _ZFilmLast; // how bright, grain, fringe, how many lines the screen has
            float3 Film(float3 x) { return saturate(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)); }
            float Hash(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.x + p.y) * p.z); }
            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv, q = uv - 0.5; float r = dot(q, q); float2 off = q * r * _ZFilmLast.z;
                float3 c = float3(tex2D(_MainTex, uv - off).r, tex2D(_MainTex, uv).g, tex2D(_MainTex, uv + off).b) * 0.93 + tex2D(_ZFilmB, uv).rgb * 0.085; c *= _ZFilmLast.x;
                c *= 1.0 - smoothstep(0.12, 0.62, r * 1.25) * 0.75; c = Film(c * 1.05); float l = dot(c, float3(0.3, 0.59, 0.11)); c = lerp(l, c, 0.92);
                c = lerp(c * float3(0.93, 1.0, 1.07), c * float3(1.04, 1.0, 0.95), smoothstep(0.05, 0.6, l)); c = pow(max(c, 0.0), 1.0 / 2.2); c = c * (0.96 + 0.04 * c);
                float n = Hash(float3(i.pos.xy * 720.0 / _ZFilmLast.w, floor(_ZFilmSize.z * 24.0))) - 0.5; c += n * _ZFilmLast.y * (0.35 + 0.65 * smoothstep(0.0, 0.25, l)) * (1.0 - 0.6 * l);
                c = saturate(c);
                #ifndef UNITY_COLORSPACE_GAMMA
                    c = c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4); // the screen turns it back
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
