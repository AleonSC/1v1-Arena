// What's around both players in the face-off before a match: what's behind them, the floor, and the sparks between them.
// All three are drawn by sums, on one quad each: see DenStage.cs, which also sets the numbers in DenStage.cginc.
// Whoever picked an entrance of their own has a place of their own for it, and two more quads for what's in the air: see DenActs.cginc.
Shader "Arena/DenStage"
{
    Properties
    {
        _Part ("0 behind them, 1 the floor, 2 the sparks, 3 and 4 what's in the air behind and in front of them", Float) = 0
        _From ("Blend: from", Float) = 1
        _To ("Blend: to", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend [_From] [_To]
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Den.cginc"

            float _Part;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
            };

            v2f vert (appdata_img v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy * 2 - 1;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            float Dice(float n) { return frac(sin(n * 12.9898) * 43758.5453); }
            float Dice(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            // Smooth from one throw to the next.
            float Wander(float x)
            {
                float i = floor(x), f = x - i;
                return lerp(Dice(i), Dice(i + 1), f * f * (3 - 2 * f));
            }

            // How far a flash of lightning has strayed from its path, at a spot along it. It's another one every time `n` changes.
            float Jag(float along, float n)
            {
                return (Wander(along * 2.3 + n * 7.1) - 0.5) + (Wander(along * 6.7 + n * 3.7) - 0.5) * 0.45 + (Wander(along * 17 + n * 1.9) - 0.5) * 0.2;
            }

            #include "DenActs.cginc"

            // Streaks that rush past. way: 1 to the right, -1 to the left.
            float Streaks(float2 p, float rows, float speed, float way)
            {
                float row = floor(p.y * rows), throwOf = Dice(row + 3.1);
                float x = p.x * (0.35 + 0.3 * throwOf) - way * speed * (0.6 + throwOf) + throwOf * 9;
                float cell = floor(x), f = x - cell, on = step(0.55, Dice(float2(cell, row)));
                float tail = way > 0 ? f : 1 - f, across = abs(frac(p.y * rows) - 0.5) * 2;
                return on * smoothstep(0, 0.75, tail) * smoothstep(1, 0.92, tail) * smoothstep(0.9, 0.3, across);
            }

            half3 Behind(float2 uv, float3 world)
            {
                float3 ray = normalize(world - _WorldSpaceCameraPos);
                float px = fwidth(ray.y / max(ray.z, 0.05)) * 0.75;
                float clock = _DenShow.x;
                float2 p = uv * float2(_DenStage.w, 1);
                float slash = p.x - _DenShow.y * (_DenStage.w + 0.4) - p.y * 0.30; // it leans as much as the lettering, nearly
                float blue = smoothstep(-0.006, 0.006, slash);
                half3 deep = lerp(half3(0.115, 0.004, 0.010), half3(0.004, 0.020, 0.130), blue), hot = lerp(half3(1.15, 0.09, 0.05), half3(0.05, 0.27, 1.25), blue);

                // Their own place, if they have one. Alone there's nothing else.
                float act = blue > 0.5 ? _DenAct.y : _DenAct.x;
                half3 place = 0;
                if (act > 0.5) place = ActBehind(act, ray, px, hot, deep, blue > 0.5 ? -1 : 1);
                if (_DenAct.w > 0.99) return place + _DenStage.z * half3(1, 0.97, 0.92) * 1.6;

                // Brightest behind their heads, dark towards the edges.
                float2 mid = p - float2(0, 0.10);
                float near = exp(-dot(mid * float2(0.62, 1.05), mid * float2(0.62, 1.05)) * 1.3);
                half3 c = lerp(deep * 0.35, deep, saturate(1.1 - abs(uv.y) * 0.8)) + hot * near * (0.42 - 0.24 * saturate(_DenShow.w * 3)); // but not so bright that it eats their noses

                float mine = act > 0.5 ? _DenAct.w : 0; // with both of them in the picture it's there, but it isn't what this is about
                c = lerp(c, place + hot * near * 0.10, mine);

                // Dots, as in a comic: the darker it is, the smaller they get.
                float2 grid = float2(p.x + p.y, p.y - p.x) * 17;
                float dot_ = length(frac(grid) - 0.5), big = 0.52 * saturate(near * 1.15 - 0.16 + 0.35 * saturate(-uv.y - 0.2));
                float soft = fwidth(grid.x) + 0.03;
                c += hot * 0.20 * smoothstep(big + soft, big - soft, dot_) * step(0.02, big) * (1 - mine);

                // It all rushes at the middle.
                float2 lean = float2(p.x - p.y * 0.30, p.y);
                float way = blue > 0.5 ? -1 : 1, rush = _DenShow.z;
                float lines = Streaks(lean, 26, clock * 3.4, way) * 0.6 + Streaks(lean + 5.3, 11, clock * 2.2, way) * 0.5;
                c += hot * lines * rush * (0.25 + 0.75 * saturate(length(uv)));

                // After the clash it bursts out of the middle instead.
                float angle = atan2(mid.y, mid.x) * 0.15915494 + 0.5, out_ = length(mid), beat = floor(clock * 14);
                float rays = Wander(angle * 74 + Dice(beat) * 40) * Wander(angle * 151 + Dice(beat + 5) * 90);
                rays = smoothstep(0.34, 0.62, rays) * smoothstep(0.45, 1.5, out_ + 0.25 * Dice(floor(angle * 74) + beat));
                c += (hot * 0.9 + 0.12) * rays * _DenShow.w;

                // The line between them: lightning, once they're both here.
                float both = saturate(2 - abs(_DenShow.y) * 1.6), strike = floor(clock * 22);
                float jag = Jag(p.y, strike) * 0.13, jag2 = Jag(p.y + 4, strike + 9) * 0.24;
                float bolt = 0.0030 / (abs(slash + jag) + 0.003) + 0.0014 / (abs(slash + jag2) + 0.003) * step(0.35, Dice(strike));
                half3 glow = lerp(half3(1, 0.35, 0.30), half3(0.35, 0.55, 1), smoothstep(-0.25, 0.25, slash));
                c += (half3(1, 0.96, 0.9) * min(bolt, 1.2) * 0.8 + glow * 0.030 / (abs(slash) + 0.055)) * both * (0.45 + 0.8 * _DenShow.w);

                // Embers, on their way up.
                for (int i = 0; i < 2; i++)
                {
                    float size = i == 0 ? 5 : 8.5;
                    float2 q = float2(p.x * size, p.y * size - clock * (i == 0 ? 2.1 : 2.9)), cell = floor(q);
                    float throwOf = Dice(cell + i * 17.0);
                    float2 at = float2(0.5 + 0.32 * sin(clock * 2 + throwOf * 40), 0.25 + 0.5 * frac(throwOf * 7.7));
                    c += (hot * 1.4 + 0.25) * step(0.80, throwOf) * smoothstep(0.075, 0.0, length(q - cell - at)) * (0.6 + 0.4 * sin(clock * 19 + throwOf * 60));
                }
                return c + _DenStage.z * half3(1, 0.97, 0.92) * 1.6;
            }

            half4 Ground(float3 p)
            {
                float2 wide = fwidth(p.xz);
                if (_DenAct.w > 0.99)
                {
                    half3 own = _DenMan.w < 0 ? half3(0.05, 0.27, 1.25) : half3(1.15, 0.09, 0.05);
                    half dim = Shade(p, half3(0, 1, 0));
                    return half4(ActFloor(_DenAct.x, float2(p.x * _DenMan.w, p.z), wide, own, _DenAct.z, _DenCue) * (0.15 + 0.85 * dim) + _DenStage.z * 0.6, smoothstep(6.5, 4.0, length(p.xz)));
                }
                float far = length(p.xz), blue = smoothstep(-0.55, 0.55, p.x + _DenShow.y * -3.0);
                half3 hot = lerp(half3(1.15, 0.09, 0.05), half3(0.05, 0.27, 1.25), blue);
                float shade = Shade(p, half3(0, 1, 0));
                half3 c = half3(0.012, 0.012, 0.02) + hot * (0.20 * exp(-far * far * 0.35) + 0.03);
                // Rings round the spot where they meet.
                float ring = abs(frac(far * 1.9) - 0.5), thin = fwidth(far * 1.9);
                c += hot * 0.30 * smoothstep(0.035 + thin, 0.0, ring) * exp(-far * 0.55);
                c *= 0.25 + 0.75 * shade * shade;
                c += half3(1, 0.86, 0.62) * _DenStage.y * 0.03 / (0.25 + far * far) * shade + _DenStage.z * 0.6;
                return half4(c, smoothstep(5.5, 1.6, far));
            }

            half3 Sparks(float2 uv)
            {
                float clock = _DenShow.x, power = _DenStage.y, far = length(uv), strike = floor(clock * 24);
                float edge = smoothstep(1, 0.55, far);
                half3 c = half3(1, 0.72, 0.36) * (0.0006 / (far * far + 0.0012));
                // A star, taller than it's wide: their faces are on either side of it.
                c += half3(1, 0.93, 0.8) * (0.0006 / (abs(uv.y) + 0.002) * exp(-abs(uv.x) * 6) + 0.0014 / (abs(uv.x) + 0.002) * exp(-abs(uv.y) * 4)) * (0.75 + 0.25 * Dice(strike + 2));
                for (int i = 0; i < 5; i++)
                {
                    // Lightning out of the gap between them, up or down, and bits that fly off.
                    float at = (step(0.3, Dice(strike + i * 9.1 + 3)) * 2 - 1) * (1.57 + (Dice(strike + i * 13.7) - 0.5) * 1.5), reach = 0.35 + 0.6 * Dice(strike + i * 5.1 + 40);
                    float2 way = float2(cos(at), sin(at));
                    float along = dot(uv, way), across = dot(uv, float2(-way.y, way.x)) + Jag(along * 3, strike + i) * 0.30 * saturate(along * 3);
                    c += half3(0.65, 0.80, 1) * min(0.0026 / (abs(across) + 0.0022), 1.2) * step(0, along) * smoothstep(reach, reach * 0.4, along) * step(0.35, Dice(strike + i * 3.3 + 7));
                }
                for (int k = 0; k < 14; k++)
                {
                    float life = clock * 1.9 + Dice(k + 0.5), n = floor(life), t = life - n, at = Dice(n * 7.3 + k) * 6.2831853, fast = 0.45 + 0.75 * Dice(n + k * 3.1);
                    float2 spot = float2(cos(at), sin(at)) * fast * t + float2(0, -0.55 * t * t);
                    c += half3(1, 0.62, 0.22) * 2.5 * smoothstep(0.016, 0.004, length(uv - spot)) * (1 - t);
                }
                return c * edge * power;
            }

            half4 frag (v2f i) : SV_Target
            {
                if (_Part < 0.5) return Out(Behind(i.uv, i.world), 1);
                if (_Part < 1.5) { half4 c = Ground(i.world); return Out(c.rgb, c.a); }
                if (_Part < 2.5) return Out(Sparks(i.uv), 1);
                float2 rim = smoothstep(1, 0.92, abs(i.uv));
                half4 air = ActAir(_DenAct.x, float3(i.world.x * _DenMan.w, i.world.yz), _Part > 3.5, _DenMan.w < 0 ? half3(0.05, 0.27, 1.25) : half3(1.15, 0.09, 0.05)) * rim.x * rim.y;
                return Out(air.rgb, saturate(air.a));
            }
            ENDCG
        }
    }
}
