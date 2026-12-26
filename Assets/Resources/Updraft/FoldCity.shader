// The houses. Windows, floors and roofs are worked out here: see FoldCity.cs for the mesh.
//   color.rgb = paint, color.a = 0 a wall, 0.5 a roof, 1 a marked roof
//   uv = walls: metres along the wall and up it, how wide and how high it is. Roofs: metres from the middle, how big it is
//   uv1 = what it is made of (0 glass, 1 stone, 2 brick, 3 concrete), a number of its own (0..1), how wide a window's place is, how high a floor
Shader "Arena/Updraft City"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 uv : TEXCOORD2; float4 kind : TEXCOORD3; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.kind = v.uv1; o.color = v.color;
                return o;
            }

            half3 Wall(v2f i, half3 n, float3 view, half sun)
            {
                float look = floor(i.kind.y * 509 + 0.5) / 509; // to the last digit the same all over the wall, or the dice below fall anew at every pixel
                float2 size = i.kind.zw, p = i.uv.xy / size, w = fwidth(p);
                float skin = i.kind.x;
                half3 paint = Pick(i.color.rgb);
                float top = i.uv.w - i.uv.y;

                // Where the glass is in its place, from 0 to 1.
                float4 pane = skin < 0.5 ? float4(0.045, 0.955, 0.10, 0.97) : skin < 1.5 ? float4(0.28, 0.72, 0.20, 0.82) : skin < 2.5 ? float4(0.24, 0.76, 0.26, 0.78) : float4(0.02, 0.98, 0.34, 0.80);
                float glass = Cover(p.x, pane.x, pane.y, w.x) * Cover(p.y, pane.z, pane.w, w.y);
                float ends = min(i.uv.x, i.uv.z - i.uv.x);
                if (skin > 0.5) glass *= smoothstep(0.7, 1.1, ends) * smoothstep(1.0, 1.5, top); // solid corners, and a border at the top
                glass *= smoothstep(0.4, 0.9, i.uv.y - 0.4);

                // What is around the windows.
                half grain = Noise(i.uv.xy * 1.7 + look * 91) * 0.16 + Noise(i.uv.xy * float2(0.16, 0.05) + look * 37) * 0.26 + 0.79;
                if (skin > 1.5 && skin < 2.5) { float2 b = float2(i.uv.x * 2.1, i.uv.y * 6.2), bw = fwidth(b); b.x += 0.5 * fmod(floor(b.y), 2); grain *= 0.86 + 0.14 * lerp(Cover(b.x, 0.06, 1, bw.x) * Cover(b.y, 0.14, 1, bw.y), 0.8, saturate(max(bw.x, bw.y) - 0.6)); }
                half3 c = paint * grain;
                float ledge = Cover(p.y, 0.0, skin < 0.5 ? 0.05 : 0.085, w.y);
                c *= skin < 0.5 ? 1 : 1 + 0.30 * ledge;
                // A window sits a hand's width back: the wall throws a shadow on it from above, or from the side the sun is on.
                float deep = 1 - 0.55 * saturate(Cover(p.y, pane.w - 0.14, pane.w, w.y) + Cover(p.x, pane.x, pane.x + 0.05, w.x)) * (skin > 0.5);
                float open = lerp(0.42, 1, saturate(i.world.y / 34));
                half3 wall = Lit(c, i.world, n, sun, open);

                // Behind the glass: dark, or somebody is home.
                float2 cell = floor(p);
                float fine = saturate(1.35 - max(w.x, w.y) * 2.6), h1 = lerp(0.5, Hash(cell + look * 173), fine), h2 = lerp(0.5, Hash(cell.yx * 1.7 + look * 71), fine);
                float home = lerp(0.26, step(0.74 - 0.10 * look, h1), fine);
                half3 room = lerp(half3(1.20, 0.62, 0.26), half3(0.95, 0.74, 0.48), h2) * (0.30 + 0.55 * h2) * home;
                float2 f = frac(p);
                room *= lerp(1, 0.72 + 0.5 * f.y, fine);
                room += half3(0.022, 0.026, 0.038);
                // No two panes hang quite straight.
                float3 bent = normalize(n + (float3(h1, h2, Hash(cell * 3.1)) - 0.5) * 0.045 * fine), r = reflect(-view, bent);
                r.y = abs(r.y) * 0.9 + 0.02;
                float facing = saturate(dot(n, view)), fresnel = 0.07 + (skin < 0.5 ? 0.24 : 0.05) + 0.70 * pow(1 - facing, 4);
                half3 mirror = Sky(normalize(r)) * lerp(0.42, 1, saturate(i.world.y / 50 + r.y));
                mirror += SUNLIGHT * 6 * smoothstep(0.9965, 0.9995, dot(normalize(reflect(-view, bent)), SUN)) * sun;
                half3 tint = skin < 0.5 ? lerp(half3(0.62, 0.80, 0.92), half3(0.95, 0.82, 0.66), step(0.6, look)) : half3(0.86, 0.90, 0.95);
                half3 window_ = room * (skin < 0.5 ? 0.55 : 1) * deep + mirror * tint * fresnel * lerp(0.7, 1, deep);
                return lerp(wall, window_, glass);
            }

            half3 Roof(v2f i, half3 n, half sun)
            {
                float2 at = i.uv.xy, size = i.uv.zw;
                float look = i.kind.y;
                half3 c = Pick(i.color.rgb) * (0.72 + 0.28 * Noise(at * 3.1 + look * 57) + 0.32 * (Clouds(at * 0.16 + look * 91) - 0.5));
                float2 seam = Cover(at.x / 5, 0, 0.015, fwidth(at.x) / 5) + Cover(at.y / 5, 0, 0.015, fwidth(at.y) / 5);
                c *= 1 - 0.35 * saturate(seam.x);
                half3 shine = 0;
                if (i.color.a > 0.75)
                {
                    // A target: three rings, freshly painted, with lamps in the innermost.
                    float r = length(at), w = fwidth(r), most = min(size.x, size.y) * 0.5 - 1.2;
                    float outer = most - 0.3, ring = 0;
                    ring += smoothstep(w, -w, abs(r - outer) - 0.55);
                    ring += smoothstep(w, -w, abs(r - lerp(5.5, outer, 0.5)) - 0.4);
                    float inside = smoothstep(w, -w, r - 5.5), spot = smoothstep(w, -w, r - 1.5);
                    half3 warm = half3(1.0, 0.46, 0.07), white = half3(0.92, 0.90, 0.84);
                    c = lerp(c, half3(0.10, 0.13, 0.17), smoothstep(w, -w, r - outer) * 0.8);
                    c = lerp(c, white * 0.85, saturate(ring));
                    c = lerp(c, warm * 0.8, inside);
                    c = lerp(c, white, spot);
                    float beat = 0.5 + 0.5 * sin(_FoldTime.x * 2.4 - r * 0.5);
                    shine = warm * (inside * (1 - spot) * (0.35 + 0.3 * beat)) + white * (ring * 0.22 + spot * 0.4);
                }
                // The edge around it keeps the low sun off part of it.
                float2 edge = size * 0.5 - abs(at);
                half open = 0.62 + 0.38 * saturate(min(edge.x, edge.y) * 0.6);
                return Lit(c, i.world, n, sun, open) + shine;
            }

            half4 frag(v2f i) : SV_Target
            {
                half3 n = normalize(i.normal);
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half sun = Sunny(i.world, n);
                half3 c = i.color.a < 0.25 ? Wall(i, n, view, sun) : Roof(i, n, sun);
                return Out(Haze(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
