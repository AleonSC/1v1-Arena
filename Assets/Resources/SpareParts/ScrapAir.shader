// What can be seen through in Spare Parts: sparks, smoke, flames, the panes of the box, beams of light, and the blur of a weapon.
//   particles (ScrapFx.cs): vertex: where it started; colour; uv0: corner, size, seconds it lasts; uv1: velocity, when it started; uv2: kind, gravity, drag, seed
//   the rest (kind 10 and up): vertex: where it is; uv0: along, across
Shader "Arena/Scrap Air"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Scrap.cginc"

            static const float Spark = 0.0, Smoke = 1.0, Fire = 2.0, Flash = 3.0, Ring = 4.0, Chip = 5.0, Pane = 10.0, Beam = 11.0, Blur = 12.0, Halo = 13.0, Mark = 14.0, Ghost = 15.0;

            float _ScrapMark;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 move : TEXCOORD1; float4 more : TEXCOORD2; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float4 uv : TEXCOORD0; // corner, how far through its life, seed
                float3 world : TEXCOORD1;
                float4 kind : TEXCOORD2;
                float3 normal : TEXCOORD3;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float kind = v.more.x;
                o.kind = float4(kind, 0.0, 0.0, 0.0);
                o.color = v.color;
                o.normal = UnityObjectToWorldNormal(v.normal);
                if (kind > 9.5)
                {
                    o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                    o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                    o.uv = v.uv;
                    if (kind == Ghost) // in front of everything
                    {
                    #if defined(UNITY_REVERSED_Z)
                        o.pos.z = o.pos.w * 0.999;
                    #else
                        o.pos.z = o.pos.w * -0.999;
                    #endif
                    }
                    return o;
                }
                float age = _ScrapNow.x - v.move.w, life = max(v.uv.w, 0.001), k = age / life, size = v.uv.z, drag = max(v.more.z, 0.001), gone = exp(-drag * age);
                float3 speed = v.move.xyz, q = v.vertex.xyz + speed * (1.0 - gone) / drag, now = speed * gone;
                q.y -= 0.5 * v.more.y * age * age;
                now.y -= v.more.y * age;
                if (kind == Spark || kind == Chip) // they skip along the floor
                {
                    if (q.y < 0.01 && v.vertex.y > 0.0) { q.y = 0.01 + abs(q.y) * 0.25 * exp(-abs(q.y) * 3.0); now.y = abs(now.y) * 0.3; }
                }
                float3 to = _WorldSpaceCameraPos - q;
                float far = length(to);
                to /= max(far, 0.01);
                float3 right = normalize(cross(to, float3(0.0, 1.0, 0.0)) + float3(0.0001, 0.0, 0.0)), up = cross(right, to);
                float2 c = v.uv.xy;
                if (kind == Spark)
                {
                    float3 way = now * 0.022, wide = normalize(cross(way, to) + 0.0001);
                    float fine = max(size * (1.0 - k * 0.6), far * 0.0009);
                    q += way * c.y * 0.5 + wide * c.x * fine + normalize(way + 0.0001) * c.y * fine;
                }
                else if (kind == Ring)
                {
                    float3 a = normalize(cross(v.normal, abs(v.normal.y) > 0.8 ? float3(1.0, 0.0, 0.0) : float3(0.0, 1.0, 0.0))), b = cross(v.normal, a);
                    q += (a * c.x + b * c.y) * size * (0.2 + 0.8 * sqrt(saturate(k)));
                }
                else
                {
                    float grow = kind == Smoke ? 0.35 + 1.25 * sqrt(saturate(k)) : kind == Fire ? 0.5 + 0.8 * saturate(k) : 1.0, turn = v.more.w * 6.28 + age * (v.more.w - 0.5) * (kind == Chip ? 40.0 : 1.6);
                    float2 r = float2(c.x * cos(turn) - c.y * sin(turn), c.x * sin(turn) + c.y * cos(turn));
                    q += (right * r.x + up * r.y) * size * grow;
                }
                if (k < 0.0 || k > 1.0) q = float3(0.0, -500.0, 0.0);
                o.world = q;
                o.pos = mul(UNITY_MATRIX_VP, float4(q, 1.0));
                o.uv = float4(c, k, v.more.w);
                return o;
            }

            float4 Out(float3 light, float a) { return float4(ScrapOut(light) * (a > 0.0 ? 1.0 : 1.0), a); }

            float4 frag(v2f i) : SV_Target
            {
                float kind = floor(i.kind.x + 0.5), k = i.uv.z, seed = i.uv.w, far = length(i.uv.xy);
                float3 c = Linear(i.color.rgb);
                if (kind == Spark)
                {
                    float core = saturate(1.0 - abs(i.uv.x)) * saturate(1.3 - abs(i.uv.y) * 1.2), cool = 1.0 - k;
                    return Out(lerp(c * float3(1.0, 0.35, 0.10), c, cool) * core * cool * 5.0 * i.color.a, 0.0);
                }
                if (kind == Smoke)
                {
                    float2 q = i.uv.xy * 1.6 + seed * 31.0;
                    float puff = Value(q + k) * 0.6 + Value(q * 2.7 - k) * 0.4;
                    float a = smoothstep(1.0, 0.25, far + (puff - 0.5) * 0.9) * i.color.a * saturate(k * 9.0) * (1.0 - k) * (1.0 - k);
                    float3 light = c * ((0.35 + 0.65 * saturate(i.uv.y * 0.5 + 0.6)) * (0.35 + 0.75 * _ScrapNow.y) + Flashes(i.world, float3(0.0, 1.0, 0.0)) * 0.8);
                    return float4(ScrapOut(light) * a, a);
                }
                if (kind == Fire)
                {
                    float2 q = i.uv.xy * 1.3 + float2(seed * 17.0, seed * 5.0 - _ScrapNow.x * 2.6);
                    float lick = Value(q * 1.5) * 0.6 + Value(q * 3.9) * 0.4, heat = saturate(1.15 - far - (1.0 - lick) * 0.8 - k * 0.45) * (1.0 - k) * i.color.a;
                    return float4(ScrapOut(lerp(float3(1.0, 0.13, 0.01), float3(1.0, 0.72, 0.30), saturate(heat * 2.2)) * c * heat * 6.0), heat * 0.25);
                }
                if (kind == Flash) return Out(c * pow(saturate(1.0 - far), 2.4) * (1.0 - k) * 6.0 * i.color.a, 0.0);
                if (kind == Ring) return Out(c * Band(far, 0.80, 0.98, 0.12) * (1.0 - k) * (1.0 - k) * 1.6 * i.color.a, 0.0);
                if (kind == Chip)
                {
                    float a = step(max(abs(i.uv.x), abs(i.uv.y)), 0.6) * saturate((1.0 - k) * 6.0);
                    return float4(ScrapOut(c * (0.5 + 0.9 * abs(sin(seed * 50.0 + k * 60.0)))) * a, a);
                }
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                if (kind == Pane) // polycarbonate that has seen things
                {
                    if (dot(n, v) < 0.0) n = -n;
                    float2 q = i.uv.xy;
                    float w = max(fwidth(q.x) + fwidth(q.y), 0.002), scratch = 0.0;
                    for (int s = 0; s < 3; s++)
                    {
                        float a = 0.5 + s * 1.1;
                        float2 d = float2(q.x * cos(a) + q.y * sin(a), q.y * cos(a) - q.x * sin(a)) * float2(17.0, 0.8);
                        scratch += step(0.93, Hash(floor(d) + s * 31.0)) * Band(frac(d.x), 0.42, 0.55, 0.1) * saturate(1.0 - w * 14.0);
                    }
                    float haze = smoothstep(0.45, 0.9, Value(q * 1.3) * 0.7 + Value(q * 5.0) * 0.3) * saturate(1.3 - q.y * 0.6);
                    float edge = pow(1.0 - saturate(abs(dot(n, v))), 4.0);
                    float3 seen = Around(i.world, reflect(-v, n), 0.03) * (0.05 + 0.6 * edge) + float3(0.7, 0.8, 0.9) * (scratch * 0.05 + haze * 0.010) * _ScrapNow.y + Flashes(i.world, n) * 0.02;
                    float near = saturate(length(_WorldSpaceCameraPos - i.world) * 0.6 - 0.35);
                    return float4(ScrapOut(seen) * near, 0.03 * near);
                }
                if (kind == Beam) // uv: along 0 to 1, across -1 to 1
                {
                    float dust = 0.6 + 0.4 * Value3(i.world * 0.9 + float3(_ScrapNow.x * 0.12, 0.0, 0.0));
                    float side = saturate(1.0 - i.uv.y * i.uv.y), a = side * side * pow(1.0 - i.uv.x, 1.6) * dust * _ScrapNow.y;
                    return Out(c * a * i.color.a, 0.0);
                }
                if (kind == Blur) // a weapon too fast to see: along: 0 hub to 1 rim, across: how wide its teeth are
                {
                    float r = i.uv.x, a = i.color.a * (0.25 + 0.75 * Band(r, 0.72, 1.0, 0.10)) * Band(r, 0.12, 1.0, 0.03);
                    float3 light = Lit(i.world, dot(n, v) < 0.0 ? -n : n, v, c, 0.8, 0.35, 1.0, 1.0);
                    return float4(ScrapOut(light) * a, a);
                }
                if (kind == Mark || kind == Ghost) // the arrow on the floor: as bright in the dark, and fainter through whatever is in the way
                {
                    float a = i.color.a * _ScrapMark * (kind == Ghost ? 0.7 : 1.0);
                    return float4(ScrapOut(c * 0.8) * a, a);
                }
                return Out(c * pow(saturate(1.0 - far), 2.0) * i.color.a, 0.0); // a halo round a lamp
            }
            ENDCG
        }
    }
}
