// What lies around the town of Spray Rush: a sea of mist, or real water, and dark things far away with a few lights on.
// Vertex colour, red: 1 for mist, 0.5 for smoke, 0 for what's built. Green: a number of its own. Blue: 1 if it has no windows, and
// then green is 1 if it's a lamp.
Shader "Arena/Spray Yonder"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Spray.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 kind : TEXCOORD2; };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                if (_SpraySite.x < 0.5) o.world.y += v.color.r * 0.22 * sin(_Time.y * 0.35 + v.color.g * 40.0); // it breathes
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.kind = v.color.rgb;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world), c;
                float3 light = MOONLIGHT * saturate(dot(n, _SprayMoon.xyz)) + lerp(_SprayLow.rgb * float3(0.758, 0.5, 1.0), _SprayHigh.rgb * float3(0.435, 0.353, 0.517), n.y * 0.5 + 0.5);
                if (i.kind.x > 0.75 && _SpraySite.x > 0.5)
                {
                    // Black water: it shows the sky, the moon and the paint, in ripples.
                    float2 at = i.world.xz;
                    float2 wave = tex2D(_SprayNoise, at * 0.045 + _Time.y * float2(0.004, 0.006)).rg + tex2D(_SprayNoise, at * 0.11 - _Time.y * float2(0.007, 0.003)).rg - 1.0;
                    float calm = 1.0 / (1.0 + length(_WorldSpaceCameraPos - i.world) * 0.02);
                    n = normalize(float3(wave.x * 0.35 * calm, 1.0, wave.y * 0.35 * calm));
                    float3 mirror = reflect(-eye, n);
                    float shiny = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, eye)), 5.0);
                    c = _SprayFloor.rgb * light * 1.5 + SkyColor(abs(mirror.y)) * lerp(0.25, 1.0, shiny);
                    c += float3(0.95, 0.88, 1.15) * pow(saturate(dot(mirror, _SprayMoon.xyz)), 160.0) * 0.9;
                    float3 in_ = i.world.xzy / _SpraySize.xyz;
                    if (all(in_.xy > 0.0) && all(in_.xy < 1.0)) c += PaintLight(float3(at.x, 0.5, at.y), n, 0.0, eye, 1.2) * 0.12;
                }
                else if (i.kind.x > 0.25 && i.kind.x < 0.75) c = _SprayFloor.rgb * (light + _SprayGlow.rgb * 0.02) * (1.0 - 0.5 * i.kind.y); // smoke
                else if (i.kind.x > 0.5)
                {
                    light += _SprayGlow.rgb * 0.055;
                    float3 in_ = i.world.xzy / _SpraySize.xyz;
                    float over = all(in_.xy > 0.0) && all(in_.xy < 1.0) ? 1.0 : 0.0;
                    light += PaintLight(float3(i.world.x, 0.5, i.world.z), n, 0.0, eye, 0.0) * over * 0.6; // lit up by the walls that stand in it
                    c = _SprayFloor.rgb * light;
                }
                else
                {
                    c = _SprayFar.rgb * light;
                    if (i.kind.z > 0.5) c = lerp(c, _SprayLamp.rgb * 2.5, step(0.5, i.kind.y));
                    else if (abs(n.y) < 0.5)
                    {
                        float2 at = float2(dot(i.world, cross(n, float3(0, 1, 0))), i.world.y) / float2(1.5, 1.7), cell = floor(at), in_ = abs(at - cell - 0.5);
                        float2 pixel = max(fwidth(at), 1e-4);
                        float3 h = Hash3(float3(cell, round(i.kind.y * 977.0 + dot(n, float3(3.0, 0.0, 7.0)))));
                        float pane = saturate((0.27 - in_.x) / pixel.x + 0.5) * saturate((0.16 - in_.y) / pixel.y + 0.5) * step(h.x, 0.10);
                        c += pane * (h.y < 0.5 ? _SprayEdge.rgb * 0.8 : h.y < 0.75 ? float3(1.0, 0.3231, 0.107) * 0.7 : float3(0.107, 0.5776, 1.0) * 0.7);
                    }
                }
                // Far off it all goes into the sky behind it.
                float far = length(i.world - _WorldSpaceCameraPos);
                c = lerp(c, SkyColor(-eye.y), step(0.75, i.kind.x) * smoothstep(90.0, 420.0, far));
                return SprayOut(Hazy(c, i.world));
            }
            ENDCG
        }
    }
    Fallback Off
}
