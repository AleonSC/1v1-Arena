// Zombie Survival's intro: ZOMBIE lands like a slab, bleeds and lights up. Then SURVIVAL is shot into place under it, still hot.
Shader "Hidden/ZombieFilmTitle"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Film.cginc"
            sampler2D _ZFilmWord, _ZFilmSecond, _ZFilmSplat; // the words: r the letters, g the same a little soft, b very soft
            float4 _ZFilmTitle, _ZFilmRuns[24], _ZFilmSparks[40]; // title: seconds since ZOMBIE and since SURVIVAL, when it ends, how wide the picture is

            Full vert(float3 v : POSITION) { return Filled(v); }

            float3 First(float2 p) { float2 q = p / float2(1.5, 0.75) + 0.5; return any(abs(q - 0.5) > 0.5) ? 0.0 : tex2Dlod(_ZFilmWord, float4(q, 0, 0)).rgb; }
            float3 Second(float2 p) { float2 q = p / float2(1.5, 0.28) + 0.5; return any(abs(q - 0.5) > 0.5) ? 0.0 : tex2Dlod(_ZFilmSecond, float4(q, 0, 0)).rgb; }
            float Splash(float2 q) { float2 in_ = 1.0 - smoothstep(0.485, 0.5, abs(q - 0.5)); return tex2Dlod(_ZFilmSplat, float4(q, 0, 0)).r * in_.x * in_.y; } // there is no more of it further out
            float4 Rough(float2 p) { return tex2D(_GritTex, p); }
            float Cloud(float2 p) { return Rough(p).g * 0.55 + Rough(p * 2.3 + 0.3).g * 0.3 + Rough(p * 5.1).g * 0.15; }
            float Sq(float x) { return x * x; }

            float4 frag(Full i) : SV_Target
            {
                float2 uv = i.uv; float a = _ZFilmTitle.x, b = _ZFilmTitle.y, end = _ZFilmTitle.z, aspect = _ZFilmTitle.w, t = _ZFilmSize.z;
                float2 p = (uv - 0.5) * float2(aspect, 1.0) * max(1.0, 1.6 / aspect); float two = clamp(b / 0.09, 0.0, 1.0); two = b < 0.0 ? 0.0 : 1.0 - (1.0 - two) * (1.0 - two);
                // Both blows shake it.
                float hit = max(exp(-max(a, 0.0) * 8.0) * step(0.0, a), 0.75 * exp(-max(b, 0.0) * 9.0) * step(0.0, b)); float2 shake = hit * 0.017 * float2(sin(t * 91.0), cos(t * 77.0)); float push = 1.0 + 0.012 * max(a, 0.0); p = (p + shake) / push;
                float flick = a > 0.42 && a < 0.5 ? 0.35 : a > 0.58 && a < 0.62 ? 0.6 : 0.94 + 0.06 * Rough(float2(t * 0.9, 0.3)).r; if (a > 0.7) flick = max(flick, 0.93);
                float2 mid = float2(0.0, lerp(0.02, 0.105, two)); float3 c = 0.0;
                // Smoke with something red burning behind it.
                float alight = smoothstep(-0.03, 0.0, a), smoke = Cloud(p * 0.22 + float2(t * 0.012, -t * 0.018)), wisps = Cloud(p * float2(0.5, 0.35) + float2(-t * 0.02, -t * 0.035) + smoke * 0.25);
                float glow = exp(-dot((p - mid) * float2(1.0, 1.7), (p - mid) * float2(1.0, 1.7)) * 3.2); c += float3(0.40, 0.022, 0.012) * glow * (0.15 + 1.7 * smoothstep(0.35, 0.75, wisps)) * alight * (0.55 + 0.45 * flick) * (1.0 - 0.25 * two) * (0.45 + 0.55 * exp(-max(a, 0.0) * 1.2));
                // Dust thrown out by the blow.
                if (a > 0.0) { float r = length((p - mid) * float2(0.8, 1.5)), ring = 1.35 * (1.0 - exp(-a * 3.0)); c += float3(0.5, 0.09, 0.05) * exp(-Sq((r - ring) * 4.5)) * smoothstep(0.3, 0.8, wisps) * exp(-a * 2.4) * 0.9; }
                // Blood on the wall behind.
                float s = a > 0.0 ? Splash(p / float2(1.7778, 1.0) + 0.5) * step(length((p - mid) * float2(0.65, 1.0)), 0.18 + a * 9.0) : 0.0; c = lerp(c, float3(0.16, 0.006, 0.004) * (0.25 + 0.75 * glow) * flick, s * 0.85);

                // ZOMBIE: comes from right in front of the lens and hits. Smeared on the way.
                float come = clamp((a + 0.15) / 0.15, 0.0, 1.0), scale = lerp(3.4, 1.0, pow(come, 0.7)); scale += 0.05 * exp(-max(a, 0.0) * 11.0) * cos(max(a, 0.0) * 42.0) * step(0.0, a); float blur = a < 0.0 ? 0.5 : 0.10 * exp(-a * 22.0);
                float2 z = p - mid; float3 m = 0.0; if (a > -0.15) { float j = Speckle(i.pos.xy); if (blur < 0.002) m = First(z / scale); else { for (int n = 0; n < 9; n++) m += First(z / (scale * (1.0 + blur * (n + j) / 9.0))); m /= 9.0; } }
                float2 g = z / scale; float eat = Rough(g * 0.55 + 0.1).g * 0.62 + Rough(g * 1.9).g * 0.26 + Rough(g * 3.0).r * 0.12, worn = smoothstep(0.30, 0.42, m.g * 0.62 + eat * 0.55 - 0.18), body = m.r * lerp(worn, 1.0, saturate(blur * 6.0)); float cracks = smoothstep(0.0, 0.035, Rough(g * 0.9 + 0.55).b); 
                float run = 0.0, wetEdge = 0.0; if (a > 0.1) for (int n = 0; n < 24; n++) { float4 d = _ZFilmRuns[n]; float long_ = d.z * (1.0 - exp(-max(a - 0.1 - d.w * 0.7, 0.0) * 1.1)); if (long_ < 0.003) continue; float2 q = g - d.xy; float w = 0.0052 * (0.7 + d.w * 0.6) * lerp(1.5, 0.75, clamp(-q.y / long_, 0.0, 1.0)), y = clamp(q.y, -long_, 0.012); float e = length(q - float2(0.0, y)) - w - 0.0030 * exp(-Sq((q.y + long_) * 140.0)); run = max(run, smoothstep(0.0015, -0.0015, e)); if (e < 0.0) wetEdge = max(wetEdge, smoothstep(-0.0015, -0.0045, e)); }
                float2 e = float2(0.0035, 0.0); float3 face_ = normalize(float3(First(g - e.xy).g - First(g + e.xy).g, First(g - e.yx).g - First(g + e.yx).g, 0.22) + float3(Rough(g * 1.9 + 0.012).g - Rough(g * 1.9 - 0.012).g, Rough(g * 1.9 + float2(-0.012, 0.012)).g - Rough(g * 1.9 + float2(0.012, -0.012)).g, 0.0) * 0.55);
                float3 L = normalize(float3(-0.45, 0.75, 0.6)); float dif = max(dot(face_, L), 0.0), spe = pow(max(dot(face_, normalize(L + float3(0, 0, 1))), 0.0), 26.0), bleed = smoothstep(0.06, -0.20, g.y + (eat - 0.5) * 0.24);
                float3 face = lerp(float3(0.62, 0.50, 0.38), float3(0.42, 0.012, 0.008), clamp(bleed + 0.42 * smoothstep(0.45, 0.62, eat), 0.0, 1.0)) * (0.10 + 1.15 * dif) * (0.6 + 0.6 * eat) * lerp(0.3, 1.0, cracks) + spe * lerp(0.28, float3(0.9, 0.3, 0.25), bleed); face *= flick; face += (a < 0.0 ? float3(0.55, 0.03, 0.015) : float3(4.0, 1.1, 0.5) * exp(-a * 14.0));
                c *= 1.0 - 0.75 * First((z + float2(-0.012, 0.018)) / scale).b * alight; c += float3(0.9, 0.05, 0.02) * m.b * (1.0 - m.r) * 0.10 * alight * flick;
                c = lerp(c, float3(0.30, 0.006, 0.004) * (0.55 + 0.45 * wetEdge) * flick + float3(0.35, 0.10, 0.08) * wetEdge * 0.25, run); c = lerp(c, face, body * smoothstep(0.0, 0.5, come));

                // SURVIVAL: shot into place under it, and still hot.
                if (b >= 0.0) {
                  float2 sm = p - float2(0.0, -0.30); float bang = 1.0 + 0.10 * exp(-b * 24.0); float3 k = Second(sm / bang); float hot = exp(-b * 2.1), rough = Rough(sm * 3.0).r, wear = smoothstep(0.24, 0.36, k.g * 0.6 + Rough(sm * 2.6 + 0.7).g * 0.5 - 0.16);
                  float3 sn = normalize(float3(Second(sm - e.xy).g - Second(sm + e.xy).g, Second(sm - e.yx).g - Second(sm + e.yx).g, 0.30)); float sd = max(dot(sn, L), 0.0); float3 steel = float3(0.62, 0.58, 0.52) * (0.12 + 1.15 * sd) * (0.55 + 0.7 * rough) + 0.3 * pow(max(dot(sn, normalize(L + float3(0, 0, 1))), 0.0), 22.0);
                  float3 fire = lerp(float3(1.6, 0.16, 0.02), float3(3.4, 1.9, 0.8), smoothstep(0.45, 0.95, hot + (rough - 0.5) * 0.3)) * smoothstep(0.04, 0.5, hot + (rough - 0.5) * 0.12); c = lerp(c, steel * (1.0 - smoothstep(0.1, 0.6, hot)) * flick + fire, k.r * wear); c += float3(1.0, 0.28, 0.06) * k.b * (1.0 - k.r) * hot * 0.55;
                  float2 f = sm * float2(0.62, 1.15); float an = atan2(f.y, f.x), r = length(f), spikes = 0.26 + 0.75 * pow(abs(cos(an * 2.5 + 0.7)), 14.0) + 0.34 * pow(abs(cos(an * 4.5 + 2.0)), 22.0), flare = clamp(1.0 - r / max(spikes * (0.75 + b * 5.0), 0.05), 0.0, 1.0); c += lerp(float3(1.0, 0.36, 0.08), float3(1.0, 0.92, 0.75), clamp(flare * 1.6, 0.0, 1.0)) * flare * flare * 5.0 * exp(-b * 20.0);
                  for (int n = 0; n < 40; n++) { float4 q = _ZFilmSparks[n]; if (q.w <= 0.0) continue; float2 d = p - q.xy; float l = exp(-dot(d, d) * 90000.0 / (q.z * q.z)); c += float3(3.0, 1.1, 0.25) * l * q.w; }
                }
                c += float3(1.0, 0.45, 0.3) * 0.8 * exp(-max(a, 0.0) * 19.0) * step(0.0, a) * (0.25 + glow); return float4(c * (1.0 - smoothstep(end - 1.5, end - 0.5, t)), 1.0);
            }
            ENDCG
        }
    }
}
