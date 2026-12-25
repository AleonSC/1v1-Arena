// The streets, all flat at 0: lanes, zebra crossings and arrows come from the map's own numbers (Pitch 68, half a road 7), and puddles mirror
// the city. _GetMirror is the picture from under the street that GetawayMirror.cs takes for each camera.
Shader "Getaway/Road"
{
    Properties { _Tint ("", Vector) = (1, 1, 1, 0) }
    SubShader
    {
        Tags { "Queue" = "Geometry+10" "RenderType" = "Opaque" "IgnoreProjector" = "True" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Getaway.cginc"

            sampler2D _GetMirror;
            float4 _GetMirrorOn; // x: 1 when there is such a picture

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float4 screen : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.screen = ComputeScreenPos(o.pos);
                return o;
            }

            float Between(float x, float low, float high, float w) { return saturate((x - low) / w + 0.5) * saturate((high - x) / w + 0.5); }

            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, v = normalize(_WorldSpaceCameraPos - p);
                float far = length(_WorldSpaceCameraPos - p), detail = saturate(1.4 - far / 45.0), wet = _GetTime.y;
                float2 w = max(fwidth(p.xz), 0.002);

                // How far from the middle of the nearest street each way, and from the next crossing.
                float2 c = frac((p.xz + 204.0 + 34.0) / 68.0) * 68.0 - 34.0, a = abs(c);
                float past = max(abs(p.x), abs(p.z)) - 215.0; // out of town there is only one street
                bool ns = a.x < 7.0 && !(abs(p.x) < 7.0 && p.z > -61.0 && p.z < -7.0), ew = a.y < 7.0;
                if (past > 0.0) { ns = abs(p.x - 68.0) < 10.0 && p.z < 0.0; ew = !ns; if (ns) a.y = 30.0; else a.x = 30.0; }
                bool cross_ = ns && ew && past <= 0.0;
                float off = ns ? c.x : c.y, along = ns ? p.z : p.x, to = ns ? a.y : a.x, wo = ns ? w.x : w.y, wa = ns ? w.y : w.x; // across the street, along it, from the crossing

                float grain = Hash(floor(float3(p.x * 42.0, 0.0, p.z * 42.0))), mend = Noise(float3(p.x * 0.11, 3.0, p.z * 0.11)), blotch = Fbm(float3(p.x * 0.45, 1.0, p.z * 0.45));
                float3 tar = float3(0.050, 0.051, 0.055) * (0.72 + 0.45 * blotch + 0.35 * (grain - 0.5) * detail);
                tar = lerp(tar, tar * 0.62, step(0.70, mend) * 0.8);                                                    // mended
                float track = exp(-pow((abs(abs(off) - 3.5) - 0.85) * 2.2, 2.0));
                tar *= 1.0 - 0.22 * track * (cross_ ? 0.0 : 1.0);                                                        // where the wheels go

                // Paint, worn.
                float worn = saturate(0.62 + 0.75 * Noise(float3(p.x * 2.6, 5.0, p.z * 2.6)) - 0.25 * track), line_ = 0.0, gold = 0.0;
                if (!cross_ && (ns || ew))
                {
                    float open = step(13.4, to);
                    gold = (Between(abs(off), 0.09, 0.21, wo)) * open;                                                  // two yellow ones down the middle
                    line_ = Between(abs(off), 6.35, 6.47, wo) * open;                                                    // the edge
                    line_ = max(line_, Between(to, 8.0, 11.6, wa) * step(to, 12.5) * Lines(off / 1.3 + 0.5, 0.5, wo / 1.3) * step(abs(off), 6.6)); // zebra
                    float mine = ns ? (off > 0.0 ? 1.0 : -1.0) * (p.z - floor((p.z + 238.0) / 68.0) * 68.0 + 204.0 > 0.0 ? 1.0 : -1.0) : (off < 0.0 ? 1.0 : -1.0) * (p.x - floor((p.x + 238.0) / 68.0) * 68.0 + 204.0 > 0.0 ? 1.0 : -1.0);
                    line_ = max(line_, Between(to, 12.4, 12.85, wa) * step(mine, 0.0) * step(0.25, abs(off)) * step(abs(off), 6.4) * step(past, 0.0)); // stop here
                    if (past > 0.0) { line_ = Between(abs(off), 6.35, 6.50, wo); gold = Between(abs(off), 0.09, 0.21, wo); }
                }
                float3 paint = float3(0.50, 0.49, 0.45) * line_ + float3(0.52, 0.31, 0.04) * gold;
                float some = saturate(line_ + gold) * worn;
                float3 color = lerp(tar, paint / max(line_ + gold, 1e-3), some * 0.85);

                // A lid here and there, and the gutter.
                float2 lid = float2(abs(off) - 3.5, frac((along + 9.0) / 34.0) * 34.0 - 17.0);
                float ring = length(lid);
                if (!cross_ && ring < 0.48) color = lerp(float3(0.045, 0.043, 0.042), float3(0.10, 0.095, 0.09), Lines(lid.x * 7.0, 0.5, wo * 7.0) * step(ring, 0.42));
                float gutter = smoothstep(6.2, 7.0, abs(off)) * (cross_ ? 0.0 : 1.0);
                color *= 1.0 - 0.45 * gutter;

                // Water: in hollows, in the wheel tracks and along the kerb. It ripples from the rain and where the wind goes.
                float hollow = Fbm(float3(p.x * 0.17, 11.0, p.z * 0.17)) + 0.10 * track + 0.16 * gutter;
                float pool = smoothstep(0.50, 0.60, hollow) * wet, film = saturate(0.35 + 0.5 * blotch) * wet;
                float t = _GetTime.x;
                float2 tilt = float2(Noise(float3(p.xz * 2.3, t * 0.9)) - 0.5, Noise(float3(p.xz * 2.3 + 40.0, t * 0.9)) - 0.5) * lerp(0.05, 0.022, pool);
                tilt += (float2(grain, Hash(floor(float3(p.x * 42.0, 9.0, p.z * 42.0)))) - 0.5) * (0.10 * (1.0 - pool) * detail);
                float2 cell = floor(p.xz * 1.6), spot = frac(p.xz * 1.6) - 0.5;                                          // drops
                float when = frac(t * 1.3 + Hash2(cell)), ripple = length(spot - (float2(Hash2(cell + floor(t * 1.3 + Hash2(cell))), Hash2(cell + 7.0)) - 0.5) * 0.5);
                float wave = sin((ripple - when * 0.45) * 60.0) * exp(-abs(ripple - when * 0.45) * 26.0) * (1.0 - when) * detail * wet;
                tilt += normalize(spot + 1e-3) * (wave * 0.05 * pool);

                Stuff s;
                s.color = color * (1.0 - 0.35 * film) * (1.0 - 0.35 * pool); s.normal = normalize(float3(tilt.x, 1.0, tilt.y)); s.smooth = lerp(0.30 + 0.38 * film, 0.93, pool); s.metal = 0.0; s.open = 0.0; s.glow = float3(0.0, 0.0, 0.0); s.thin = 0.0; s.coat = 0.0;
                float4 street = StreetLight(p.xz);
                float3 light;
                {
                    // s.open is 0 for its mirror only: that comes from the picture.
                    Stuff m = s; m.open = 1.0; m.smooth = lerp(m.smooth, 0.62, 0.5);
                    light = CityLight(m, p);
                }
                float nv = saturate(v.y), fresnel = 0.035 + 0.965 * pow(1.0 - nv, 5.0);
                float3 seen;
                if (_GetMirrorOn.x > 0.5)
                {
                    float2 at = i.screen.xy / i.screen.w, bend = float2(tilt.x, tilt.y);
                    float3 right = normalize(float3(UNITY_MATRIX_V[0].x, 0.0, UNITY_MATRIX_V[0].z)), front = float3(-right.z, 0.0, right.x);
                    at += float2(dot(bend, right.xz), dot(bend, front.xz)) * float2(0.28, 0.9) * saturate(8.0 / far + 0.15);
                    // Rough water smears what it mirrors, mostly up and down.
                    float smear = lerp(0.050, 0.004, pool) * saturate(0.4 + 10.0 / far);
                    seen = tex2D(_GetMirror, at).rgb * 0.28;
                    seen += (tex2D(_GetMirror, at + float2(0.0, smear)).rgb + tex2D(_GetMirror, at - float2(0.0, smear)).rgb) * 0.20;
                    seen += (tex2D(_GetMirror, at + float2(smear * 0.16, smear * 2.0)).rgb + tex2D(_GetMirror, at - float2(smear * 0.16, smear * 2.0)).rgb) * 0.16;
                    #ifdef UNITY_COLORSPACE_GAMMA
                    seen = seen * seen;
                    #endif
                    seen = seen / max(1.06 - seen, 0.12); // undo most of what GetOut did to it
                }
                else seen = Heaven(reflect(-v, s.normal)) + street.rgb * 0.3;
                float shine = lerp(0.10 + 0.55 * film, 1.0, pool) * wet;
                light += seen * (shine * lerp(fresnel, 1.0, 0.055) * lerp(0.75, 1.0, pool) * (1.0 - some * 0.4));

                float4 air = Air(p);
                return GetOut(light * air.a + air.rgb, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
