// Zombie Survival's intro: what lamps light in the air, added up along the line of sight, with closer steps near the lamp.
Shader "Hidden/ZombieFilmAir"
{
    CGINCLUDE
        #include "Film.cginc"
        Full vert(float3 v : POSITION) { return Filled(v); }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0: the light
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #define STEPS 18
            float4 frag(Full v) : SV_Target
            {
                float2 q = v.uv * 2.0 - 1.0; float3 ray = _ZFilmAhead.xyz + _ZFilmRight.xyz * q.x * _ZFilmLens.x + _ZFilmUp.xyz * q.y * _ZFilmLens.y, eye = _ZFilmEye.xyz; float len = length(ray); float3 d = ray / len;
                float end = min(Far(v.uv) * len, 90.0), thick = _ZFilmFog.a, t = _ZFilmSize.z; float3 sum = 0.0; int lamps = (int)(_ZFilmLamps.x + 0.5);
                [loop] for (int i = 0; i < lamps; i++)
                {
                    float air = _ZFilmLampMore[i].x; if (air <= 0.0) continue;
                    float3 c = _ZFilmLampAt[i].xyz - eye; float mid = dot(c, d), off = sqrt(max(dot(c, c) - mid * mid, 0.0004)), R = _ZFilmLampAt[i].w; if (off > R) continue;
                    float wide = sqrt(R * R - off * off), a = max(mid - wide, 0.0), b = min(mid + wide, end); if (b <= a) continue;
                    float ta = atan((a - mid) / off), tb = atan((b - mid) / off), j = Speckle(v.pos.xy + i * 17.3 + _ZFilmSize.w * 5.588);
                    [loop] for (int k = 0; k < STEPS; k++)
                    {
                        float s = off * tan(lerp(ta, tb, (k + j) / STEPS)); float3 at = eye + d * (mid + s), l = _ZFilmLampAt[i].xyz - at; float r = length(l); l /= r; float x = r / R; x = saturate(1.0 - x * x * x * x);
                        float w = Cone(i, l) * x * x; if (w < 0.001) continue;
                        if (_ZFilmLampMore[i].y > -0.5) { w *= Reached(i, OnSheet(i, at, 0.0005)); if (w < 0.001) continue; }
                        float mist = tex2Dlod(_GritTex, float4(at.xz * 0.055 + float2(t * 0.011, at.y * 0.06), 0, 0)).g * 0.65 + tex2Dlod(_GritTex, float4(at.xz * 0.16 + float2(at.y * 0.13, -t * 0.02), 0, 0)).g * 0.5; mist = 0.25 + 1.5 * smoothstep(0.3, 0.85, mist) + 0.7 * exp(-at.y * 1.6);
                        float g = 0.55, phase = 0.35 + (1.0 - g * g) / pow(1.0 + g * g - 2.0 * g * dot(l, -d), 1.5) * 0.3, far = mid + s;
                        sum += _ZFilmLampColour[i].rgb * air * w * mist * phase * (tb - ta) / (STEPS * off) * exp(-thick * thick * far * far * 0.6);
                    }
                }
                return float4(min(sum * _ZFilmAir.x * 0.011, 6.0), 1.0);
            }
            ENDCG
        }

        Pass // 1: softer, but not across the edge of something
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Full v) : SV_Target
            {
                float me = Far(v.uv), all = 0.0; float3 c = 0.0;
                for (int i = -4; i <= 4; i++) { float2 p = v.uv + _ZFilmStep.xy * i; float w = exp(-i * i * 0.09) / (1.0 + 6.0 * abs(Far(p) - me) / me); c += tex2Dlod(_ZFilmA, float4(p, 0, 0)).rgb * w; all += w; }
                return float4(c / all, 1.0);
            }
            ENDCG
        }

        Pass // 2: on top of the picture
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(Full v) : SV_Target { return float4(tex2D(_ZFilmA, v.uv).rgb + tex2D(_ZFilmB, v.uv).rgb, 1.0); }
            ENDCG
        }
    }
}
