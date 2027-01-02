// Everything there is to see in Wish You Were Here, in the flat inks of a travel poster from the fifties: each colour once in the sun, once in
// the shade, and a little hotter where it faces the sun. Sand and sea are painted here too, from where they are: the game's own water's edge
// (Shore.cs) is in Edge(). Colours are what a poster's would be, so nothing is worked out in light; BeachPage prints it.
//   the points' colour: red, green, blue, and what it is: 0 a thing, 1 sand and sea, 2 water in something, 3 always lit
Shader "Arena/Beach Poster"
{
    Properties { _Own ("How much of the colour behind it: one other colour, and how much of it", Vector) = (0, 0, 0, 0) _Marks ("Marks on a tank: how high it begins, a mark each so far", Vector) = (0, 0, 0, 0) }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    float4 _Own, _Marks;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            float4 _BeachSun;       // to where the light comes from; w: seconds
            float4 _BeachGaze;      // the pelican's look: where, half as wide, how strong, how sure it is
            float4 _BeachRing[4];   // x, z, how wide, how strong
            float4 _BeachHue[4];
            float4 _BeachSpot[32];  // spilt water: x, z, how wide, how wet
            sampler2D _BeachGrain;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 color : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 Rough(float2 p) { return tex2Dlod(_BeachGrain, float4(p, 0, 0)); }
            float Edge(float x) { return 4.75 + 0.28 * cos(x * 0.62) + 0.12 * cos(x * 1.5); }
            float Line(float v, float half_) { float w = max(fwidth(v), 0.0001); return 1.0 - smoothstep(half_ - w * 0.5, half_ + w * 0.5, abs(v)); }

            float3 Sand(float2 p, float d)
            {
                float4 a = Rough(p * 0.021), b = Rough(p * 0.055 + 0.3);
                float3 c = float3(0.89, 0.63, 0.31);
                float hills = (a.a - 0.5) * 3.0 + (b.b - 0.5) * 1.2; // wide flat patches, a little lighter or darker
                c = lerp(c, float3(0.95, 0.70, 0.36), step(0.42, hills));
                c = lerp(c, float3(0.83, 0.55, 0.26), step(hills, -0.42));
                // Ripples the wind has left
                float r = sin((p.y + 0.22 * sin(p.x * 1.3) + (b.b - 0.5) * 1.4) * 9.0 + p.x * 1.1);
                c = lerp(c, float3(0.83, 0.56, 0.27), step(0.985, r) * step(0.5, b.a + (a.b - 0.5)));
                // Wet
                float wash = 0.30 + 0.16 * sin(_BeachSun.w * 0.7 + p.x * 0.35) + (b.b - 0.5) * 0.5;
                c = lerp(c, float3(0.71, 0.45, 0.22), step(-wash - 0.35, d));
                c = lerp(c, float3(0.60, 0.36, 0.18), step(-wash, d));
                for (int k = 0; k < 32; k++)
                {
                    float4 s = _BeachSpot[k];
                    float2 off = p - s.xy;
                    if (s.w > 0.0 && dot(off, off) < s.z * s.z * (1.0 + (b.g - 0.5) * 1.6 + (b.b - 0.5) * 2.0) * min(1.0, s.w * 3.0)) c = lerp(c, float3(0.62, 0.38, 0.19), step(0.25, s.w) * 0.35 + 0.55);
                }
                return c;
            }

            float3 Sea(float2 p, float d)
            {
                float t = _BeachSun.w;
                float4 a = Rough(float2(p.x * 0.018 + t * 0.0012, p.y * 0.05)), b = Rough(float2(p.x * 0.05 - t * 0.003, p.y * 0.13 + t * 0.002));
                float q = d + (a.a - 0.5) * 5.0 * saturate(d * 0.3) + (a.b - 0.5) * 2.4 * saturate(d * 0.5);
                // From the shallows to the deep, in steps
                float k = floor(saturate(sqrt(max(q, 0.0) / 34.0)) * 9.0) / 9.0;
                float3 c = k < 0.42 ? lerp(float3(0.27, 0.76, 0.68), float3(0.03, 0.50, 0.55), k / 0.42) : lerp(float3(0.03, 0.50, 0.55), float3(0.01, 0.17, 0.33), (k - 0.42) / 0.58);
                float3 foam = float3(0.98, 0.94, 0.83);
                // Far out: long strokes of the brush
                float far = saturate((p.y - 22.0) / 14.0);
                if (far > 0.0)
                {
                    float row = log(p.y) * 1.9;
                    float4 s = Rough(float2(p.x / p.y * 0.35 + t * 0.0004, row));
                    c = lerp(c, float3(0.05, 0.33, 0.45), far * step(0.56, s.b));
                    c = lerp(c, float3(0.16, 0.47, 0.52), far * step(0.61, s.b + (s.g - 0.5) * 0.2) * 0.8);
                    // The sun's own road over the water
                    float road = abs(p.x / (p.y + 13.2) - 0.24) / 0.085;
                    c = lerp(c, float3(0.99, 0.84, 0.55), far * step(road * 0.17 + 0.52, s.g + (s.b - 0.5) * 0.4) * step(road, 1.0) * 0.85);
                }
                // Light on the bottom
                float lace = abs(b.b - 0.5 + (a.g - 0.5) * 0.05);
                c = lerp(c, lerp(c, foam, 0.55), step(lace, 0.011) * step(d, 3.6) * step(0.25, d));
                // Waves that come in, one after the other, and break up
                for (int i = 0; i < 6; i++)
                {
                    float u = frac(t * 0.022 + i / 6.0), at = lerp(11.5, 0.05, u);
                    float wob = 0.30 * sin(p.x * 0.55 + i * 2.1) + 0.14 * sin(p.x * 1.7 + i * 1.3 + t * 0.25);
                    float off = d - at - wob * saturate(at * 0.6);
                    float gaps = Rough(float2(p.x * 0.031 + i * 0.37, i * 0.21 + t * 0.0016)).b;
                    float thick = 0.055 * saturate(u * 6.0) * smoothstep(0.44, 0.56, gaps) * (1.0 + 0.5 * saturate(2.0 - at));
                    c = lerp(c, foam, step(abs(off), thick) * step(0.01, thick));
                    c = lerp(c, c * 0.86, step(0.0, -off - thick) * step(-off, 0.20 + 0.1 * u) * step(0.46, gaps)); // the dark side of it
                }
                // Where it runs out on the sand
                float wash = 0.10 + 0.07 * sin(t * 0.7 + p.x * 0.35) + (b.b - 0.5) * 0.35;
                c = lerp(c, foam, step(d, wash) * step(-0.06, d - wash * 0.2));
                // What the pelican looks at
                float side = abs(p.x - _BeachGaze.x) - _BeachGaze.y;
                if (_BeachGaze.z > 0.01 && d < 2.35)
                {
                    float3 look = lerp(float3(1.0, 0.93, 0.55), float3(1.0, 0.45, 0.25), _BeachGaze.w);
                    c = lerp(c, look, step(side, 0.0) * 0.5 * _BeachGaze.z);
                    c = lerp(c, look, step(abs(side + 0.05), 0.05) * step(frac(d * 1.7 - t * 0.5), 0.62) * _BeachGaze.z);
                }
                return c;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), p = i.world, c = i.color.rgb;
                float kind = floor(i.color.a * 255.0 + 0.5), glows = kind > 2.5 ? 1.0 : 0.0;
                float4 paper = Rough(i.pos.xy / 256.0);
                if (kind > 0.5 && kind < 1.5)
                {
                    float d = p.z - Edge(p.x);
                    if (d > 0.0) { c = Sea(p.xz, d); n = float3(0, 1, 0); } else c = Sand(p.xz, d);
                    for (int k = 0; k < 4; k++)
                    {
                        float4 r = _BeachRing[k];
                        float on = Line(length(p.xz - r.xy) - r.z, 0.045) * r.w;
                        if (on > 0.0) { c = lerp(c, _BeachHue[k].rgb, on); glows = max(glows, on); }
                    }
                }
                else if (kind > 1.5 && kind < 2.5)
                {
                    float up = step(0.7, n.y);
                    float4 w = Rough(p.xz * 0.16 + _BeachSun.w * 0.006);
                    c = lerp(float3(0.13, 0.60, 0.70), float3(0.27, 0.74, 0.77), up);
                    c = lerp(c, float3(0.80, 0.93, 0.88), up * step(abs(w.b - 0.5), 0.012));
                    if (_Marks.y > 0.0 && up < 0.5)
                    {
                        // A mark every so many litres, a little to the side of the middle
                        float s = (p.y - _Marks.x) / _Marks.y, m = abs(frac(s + 0.5) - 0.5) * _Marks.y, long_ = fmod(floor(s + 0.5), 2.0) < 0.5 ? 0.20 : 0.12;
                        c = lerp(c, float3(0.97, 0.95, 0.88), step(m, 0.014) * step(0.4, s) * step(abs(p.x - _Marks.z), long_) * step(n.z, 0.0));
                    }
                }
                c = lerp(c, _Own.rgb, _Own.a);

                // The inks
                float grey = (c.r + c.g + c.b) / 3.0;
                c = saturate(grey + (c - grey) * 1.18);
                c = floor(c * 9.0 + 0.5) / 9.0 * 0.4 + c * 0.6;
                float faces = dot(n, _BeachSun.xyz), break_ = (paper.g - 0.5) * 0.9;
                float lit = smoothstep(0.44, 0.56, SHADOW_ATTENUATION(i) + break_ * 0.5) * smoothstep(0.19, 0.25, faces + break_ * 0.12), hot = smoothstep(0.90, 0.92, faces + break_ * 0.05);
                lit = max(lit, glows);
                float3 shade = c * float3(0.424, 0.361, 0.632) + float3(0.0187, 0.0207, 0.0567), sun = saturate(c * float3(1.06, 0.968, 0.786) + 0.015);
                sun = lerp(sun, saturate(sun * 1.10 + float3(0.06, 0.051, 0.034)), hot * 0.7);
                c = lerp(shade, sun, lit);
                c = lerp(c, float3(0.914, 0.651, 0.451), 0.45 * smoothstep(45.0, 140.0, length(p - _WorldSpaceCameraPos)));
                return float4(saturate(c), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
