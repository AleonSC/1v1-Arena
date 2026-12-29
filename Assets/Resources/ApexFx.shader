// Apex Rush's particles. Effects.cs writes each one down once, when it is born; everything after that happens here.
//   vertex: where it started; colour; uv0: corner, size, seconds it lasts; uv1: velocity, when it started; uv2: kind, gravity, drag, seed
Shader "Arena/Apex Fx"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ APEX_HARBOUR APEX_PASS APEX_MESA APEX_ORBIT
            #include "ApexArt.cginc"

            // The same order as Particle in Effects.cs.
            static const float Spark = 0.0, Smoke = 1.0, Ember = 2.0, Fire = 3.0, Confetti = 4.0, Ring = 5.0, Dust = 6.0, Flash = 7.0;

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float4 move : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0; // corner, how far through its life, seed
                float3 world : TEXCOORD1;
                float4 screen : TEXCOORD2; // z: metres from the camera
                float2 kind : TEXCOORD3; // y: how thick it is, for fading into things
            };

            v2f vert(appdata v)
            {
                v2f o;
                float kind = v.more.x, age = _ApexTime - v.move.w, life = v.uv.w, k = age / max(life, 0.001), size = v.uv.z;
                float3 speed = v.move.xyz;
                float drag = max(v.more.z, 0.001), gone = exp(-drag * age);
                float3 p = v.vertex.xyz + speed * (1.0 - gone) / drag, now = speed * gone;
                p.y -= 0.5 * v.more.y * age * age;
                now.y -= v.more.y * age;
                float3 to = _WorldSpaceCameraPos - p;
                float far = length(to);
                to /= max(far, 0.01);
                float3 right = normalize(cross(to, float3(0.0, 1.0, 0.0)) + float3(0.0001, 0.0, 0.0)), up = cross(right, to);
                float2 c = v.uv.xy;
                float thick = 0.0;
                if (kind == Spark || kind == Dust)
                {
                    // A line along the way it is going, as long as it moves in a shutter's time.
                    float stretch = kind == Spark ? 0.022 : 1.0;
                    float3 way = now * stretch, wide = normalize(cross(way, to) + 0.0001);
                    float fine = max(size, far * 0.0011);
                    p += way * c.y * 0.5 + wide * c.x * fine + normalize(way + 0.0001) * c.y * fine;
                }
                else if (kind == Confetti)
                {
                    float a = v.more.w * 40.0 + age * (3.0 + v.more.w * 5.0), b = age * (4.0 + v.more.w * 7.0) + v.more.w * 9.0;
                    p += float3(sin(age * 2.0 + v.more.w * 30.0), 0.0, cos(age * 1.7 + v.more.w * 50.0)) * 0.35;
                    p += (right * cos(a) + up * sin(a)) * c.x * size + (up * cos(a) - right * sin(a)) * cos(b) * c.y * size * 0.6;
                }
                else if (kind == Ring)
                {
                    // Flat on the ground, spreading.
                    float wide = size * (1.0 - pow(1.0 - saturate(k), 3.0));
                    p = v.vertex.xyz + float3(c.x, 0.0, c.y) * wide;
                }
                else
                {
                    float grow = kind == Smoke ? 0.35 + 1.5 * sqrt(saturate(k)) : kind == Fire ? 0.45 + 0.9 * sqrt(saturate(k)) : 1.0;
                    float a = v.more.w * 6.283 + (kind == Ember ? 0.0 : age * (v.more.w - 0.5) * 2.0), s = sin(a), co = cos(a);
                    float2 q = float2(c.x * co - c.y * s, c.x * s + c.y * co) * size * grow;
                    p += right * q.x + up * q.y;
                    if (kind == Smoke || kind == Fire) thick = size * grow * 0.6;
                }
                o.world = p;
                o.pos = k < 0.0 || k > 1.0 ? float4(0.0, 0.0, -2.0, 1.0) : mul(UNITY_MATRIX_VP, float4(p, 1.0));
                o.color = v.color;
                o.uv = float4(c, k, v.more.w);
                o.screen = ComputeScreenPos(o.pos);
                o.screen.z = -mul(UNITY_MATRIX_V, float4(p, 1.0)).z;
                o.kind = float2(kind, thick);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.kind.x + 0.5), k = saturate(i.uv.z), seed = i.uv.w, r = length(i.uv.xy);
                float3 c = i.color.rgb;
                float a = i.color.a, solid = 0.0;
                float2 q = i.uv.xy * 0.5 + 0.5;
                float puff = tex2D(_ApexNoise, q * 0.42 + float2(seed * 7.1, seed * 3.3 - k * 0.12)).b * 0.6 + tex2D(_ApexNoise, q * 0.9 + float2(seed * 2.7, k * 0.2)).g * 0.4;
                float behind = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(float4(i.screen.xy, 0.0, i.screen.w))));
                if (kind == Spark) { c *= min(c.r, min(c.g, c.b)) < 0.99 ? float3(1.0, 1.0, 1.0) * (2.4 - k) : lerp(float3(4.6, 2.6, 1.0), float3(2.4, 0.45, 0.05), k); a *= saturate(1.0 - abs(i.uv.x)) * (1.0 - k * k); }
                else if (kind == Dust) { c *= float3(0.7, 0.85, 1.2); a *= saturate(1.0 - abs(i.uv.x)) * saturate(1.0 - abs(i.uv.y)) * sin(k * 3.14159); }
                else if (kind == Ember) { c *= 3.2; a *= pow(saturate(1.0 - r), 2.0) * (1.0 - k); }
                else if (kind == Flash) { c *= 2.2; a *= pow(saturate(1.0 - r), 2.5) * (1.0 - k) * (1.0 - k); }
                else if (kind == Ring) { float edge = r - 0.86; c *= 1.3; a *= exp(-edge * edge * 260.0) * (1.0 - k) * step(r, 1.0); }
                else if (kind == Confetti) { c = ApexLinear(c) * (0.5 + 1.2 * abs(sin(k * 30.0 + seed * 20.0))); a = saturate((1.0 - k) * 4.0); solid = 1.0; }
                else
                {
                    // Smoke and fire: a ball of noise that wears away.
                    float body = saturate((1.0 - r) * 1.7) * smoothstep(0.22 + 0.42 * k, 0.62 + 0.30 * k, puff + (1.0 - r) * 0.35);
                    // Fade out where it meets the road or a car.
                    body *= saturate((behind - i.screen.z) / max(i.kind.y, 0.05)) * saturate(i.screen.z * 0.5 - 0.4);
                    float3 n = normalize(float3(i.uv.xy, 0.9));
                    float3 sky = ApexSmokeDark + ApexSmokeLit * saturate(puff * 1.6 - 0.45);
                    if (kind == Fire)
                    {
                        float hot = saturate(1.35 - k * 2.4 + (puff - 0.5) * 1.6);
                        float3 flame = lerp(float3(0.55, 0.05, 0.004), float3(3.4, 1.25, 0.20), hot * hot) * hot * 1.3;
                        c = flame * c + sky * 0.10 * (1.0 - hot);
                        solid = saturate(0.95 - hot * 0.5);
                        a *= body * saturate((1.0 - k) * 2.5);
                    }
                    else
                    {
                        float under = 1.0;
                        c *= sky + ApexCarLight(i.world, float3(0.0, 1.0, 0.0), under) * 0.5 + ApexFlashes(i.world, float3(0.0, 1.0, 0.0));
                        solid = 1.0;
                        a *= body * (1.0 - k) * saturate(k * 14.0);
                    }
                }
                a = saturate(a) * exp(-i.screen.z * 0.0012);
                return float4(ApexOut(c) * a, solid * a);
            }
            ENDCG
        }
    }
    Fallback Off
}
