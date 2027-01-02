// Recorded off the telly on a Saturday morning in 1994, and watched too often since: colours that smear to the right, edges that ring, lines, and
// a bottom edge that never quite holds. It goes over a player's picture last (FoamTape.cs).
Shader "Arena/Foam Tape"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Tape; // a clock, how torn it is (0 to 1), how many lines, how much of all this

            float Rand(float2 p) { p = frac(p * float2(443.897, 441.423)); p += dot(p, p.yx + 19.19); return frac((p.x + p.y) * p.x); }
            half3 Read(float2 uv)
            {
                half3 c = tex2D(_MainTex, uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = sqrt(saturate(c));
                #endif
                return c;
            }
            half Grey(half3 c) { return dot(c, half3(0.299, 0.587, 0.114)); }

            half4 frag(v2f_img i) : SV_Target
            {
                float t = _Tape.x, torn = _Tape.y, lines_ = _Tape.z, much = _Tape.w, y = i.uv.y, row = floor(y * lines_);
                float tick = floor(t * 24), dot_ = 1 / 1600.0; // as if the picture were always so many dots wide
                // Every line begins a hair too early or too late; the last few by far, and now and then a band of them rolls through
                float shake = (Rand(float2(row, tick)) - 0.5) * 0.7 + sin(y * 19 + t * 1.7) * 0.5;
                float foot = saturate((0.030 - y) / 0.030), roll = frac(t * 0.9), band = torn * smoothstep(0.10, 0.0, abs(y - 1.1 + roll * 1.2));
                shake += foot * (18 + 12 * sin(row * 0.9 + t * 21)) + band * (26 + 34 * Rand(float2(row, tick + 3))) + torn * 5 * sin(y * 60 + t * 40);
                float2 uv = float2(i.uv.x + shake * dot_ * much, y);

                half3 mid = Read(uv), left = Read(uv - float2(1.6 * dot_, 0)), right = Read(uv + float2(1.6 * dot_, 0));
                half grey = Grey(mid), blur = (Grey(left) + Grey(right)) * 0.5;
                grey = lerp(grey, grey + (grey - blur) * 1.1, much); // the player sharpens what the tape has lost
                // The colours have a quarter of the room, and come late
                half3 paint = 0;
                float total = 0;
                for (int k = -3; k <= 3; k++) { float w = 4 - abs(k); half3 c = Read(uv + float2((k * 2.6 - 3.4 * much) * dot_, 0)); paint += (c - Grey(c)) * w; total += w; }
                paint /= total;
                half3 c = grey + lerp(mid - Grey(mid), paint * 1.10, much);

                float snow = Rand(float2(floor(i.uv.x * 420), row) + frac(tick * 0.137) * 91);
                c += (snow - 0.5) * 0.045 * much;
                c += step(0.93 - 0.25 * band, Rand(float2(floor(i.uv.x * 90 + row * 7), row + tick * 1.7))) * saturate(foot * 0.6 + band * 0.75) * much;
                c *= 1 - 0.075 * much * step(0.5, frac(y * lines_ * 0.5)); // it is an interlaced picture
                c = c * (1 - 0.045 * much) + 0.020 * much;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c * c;
                #endif
                return half4(max(c, 0), 1);
            }
            ENDCG
        }
    }
}
