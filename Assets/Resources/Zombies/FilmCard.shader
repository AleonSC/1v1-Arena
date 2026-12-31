// Zombie Survival's intro: soft, see-through cards that face the camera, as Haze.shader has them. Glow 1, smoke 2, flame 4, muzzle flash 5.
Shader "Hidden/ZombieFilmCard"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Film.cginc"
            struct Corner { float3 at : POSITION; };
            struct Card { float4 pos : SV_POSITION; float2 at : TEXCOORD0; float4 colour : TEXCOORD1; nointerpolation float4 more : TEXCOORD2; };

            Card vert(Corner v, uint id : SV_InstanceID)
            {
                float n = _ZFilmFrom.x + id * 3.0; float4 a = Dot(n), b = Dot(n + 1.0); // where, mode. wide, high, seed, soft. colour
                float2 q = v.at.xy * 2.0 - 1.0; float3 away = normalize(a.xyz - _ZFilmEye.xyz); bool flame = a.w > 3.5 && a.w < 4.5;
                float3 up = flame ? float3(0, 1, 0) : _ZFilmUp.xyz, right = normalize(cross(up, away)); if (!flame) up = cross(away, right);
                float s = flame ? 0.0 : sin(b.z * 6.2832), k = flame ? 1.0 : cos(b.z * 6.2832); float2 p = float2(q.x * k - q.y * s, q.x * s + q.y * k) * 0.5 * b.xy; float3 w = a.xyz + right * p.x + up * p.y;
                Card o; o.at = q; o.colour = Dot(n + 2.0); o.more = float4(a.w, b.z, b.w, dot(a.xyz - _ZFilmEye.xyz, _ZFilmAhead.xyz)); o.pos = mul(_ZFilmSee, float4(w, 1.0));
                return o;
            }

            float4 frag(Card i) : SV_Target
            {
                float mode = i.more.x, seed = i.more.y, far = i.more.w, a = i.colour.a, inside = saturate(1.0 - dot(i.at, i.at)), cover = 0.0, t = _ZFilmSize.z, thick = _ZFilmFog.a; float2 at = i.at, uv = at * 0.5 + 0.5; float3 c = i.colour.rgb;
                float smoke = tex2D(_GritTex, uv * 0.45 + seed * 7.0 + t * 0.0075).g, slow = tex2D(_GritTex, float2(at.x * 0.22 + seed, uv.y * 0.28 - t * 0.75)).g, quick = tex2D(_GritTex, float2(at.x * 0.5 - seed, uv.y * 0.5 - t * 1.3)).r;
                if (mode < 1.5) a *= inside * inside * inside;
                else if (mode < 2.5) { a *= smoothstep(0.0, 0.9, inside * (0.35 + 1.5 * smoke) - 0.25 * (1.0 - inside)); c *= 0.7 + 0.6 * smoke; cover = 1.0; }
                else if (mode < 4.5)
                {
                    float body = (1.0 - abs(at.x) * (0.95 + uv.y)) * (1.0 - uv.y) * saturate(uv.y * 9.0), heat = saturate(body * 1.7 + (slow - 0.5) * 1.5 * uv.y + (quick - 0.5) * 0.7 - 0.12);
                    c *= lerp(float3(0.9, 0.16, 0.02), float3(1.1, 0.75, 0.28), heat * heat) * (0.6 + heat) * 2.2; a *= smoothstep(0.02, 0.3, heat);
                }
                else
                {
                    float an = atan2(at.y, at.x), r = length(at), spikes = 0.42 + 0.4 * pow(abs(cos(an * 2.5 + seed * 9.0)), 5.0) + 0.18 * cos(an * 7.0 + seed * 31.0), flare = saturate(1.0 - r / max(spikes, 0.1));
                    c *= lerp(float3(1.0, 0.42, 0.1), float3(1.0, 0.95, 0.8), saturate(flare * 1.8)) * 3.0; a *= saturate(flare * 2.2);
                }
                a *= saturate((Far(i.pos.xy / _ZFilmSize.xy) - far) / max(i.more.z, 0.001)); if (mode > 1.5) a *= saturate((far - 0.5) * 1.2); a = saturate(a);
                float clear = exp(-thick * thick * far * far); clear = lerp(sqrt(clear), clear, cover);
                return float4(lerp(_ZFilmFog.rgb * a * cover, c * a, clear), a * cover);
            }
            ENDCG
        }
    }
}
