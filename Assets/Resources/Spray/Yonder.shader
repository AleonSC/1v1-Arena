// What lies around the rooftops of Spray Rush: a sea of violet mist, and dark towers far away with a few lights on.
// Vertex colour, red: 1 for mist, 0 for a tower. Green: a number of its own.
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

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 kind : TEXCOORD2; };

            v2f vert(appdata_full v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.world.y += v.color.r * 0.22 * sin(_Time.y * 0.35 + v.color.g * 40.0); // it breathes
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.kind = v.color.rg;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), eye = normalize(_WorldSpaceCameraPos - i.world), c;
                float3 light = MOONLIGHT * saturate(dot(n, _SprayMoon.xyz)) + lerp(float3(0.05, 0.016, 0.17), float3(0.020, 0.012, 0.075), n.y * 0.5 + 0.5);
                if (i.kind.x > 0.5)
                {
                    light += VIOLET * 0.055;
                    float3 in_ = i.world.xzy / _SpraySize.xyz;
                    float over = all(in_.xy > 0.0) && all(in_.xy < 1.0) ? 1.0 : 0.0;
                    light += PaintLight(float3(i.world.x, 0.5, i.world.z), n, 0.0, eye, 0.0) * over * 0.6; // lit up by the walls that stand in it
                    c = float3(0.2542, 0.1620, 0.5776) * light;
                }
                else
                {
                    c = float3(0.0103, 0.0080, 0.0369) * light;
                    if (abs(n.y) < 0.5)
                    {
                        float2 at = float2(dot(i.world, cross(n, float3(0, 1, 0))), i.world.y) / float2(1.5, 1.7), cell = floor(at), in_ = abs(at - cell - 0.5);
                        float2 pixel = max(fwidth(at), 1e-4);
                        float3 h = Hash3(float3(cell, round(i.kind.y * 977.0 + dot(n, float3(3.0, 0.0, 7.0)))));
                        float pane = saturate((0.27 - in_.x) / pixel.x + 0.5) * saturate((0.16 - in_.y) / pixel.y + 0.5) * step(h.x, 0.10);
                        c += pane * (h.y < 0.5 ? float3(0.2542, 0.107, 1.0) * 0.9 : h.y < 0.75 ? float3(1.0, 0.3231, 0.107) * 0.7 : float3(0.107, 0.5776, 1.0) * 0.7);
                    }
                }
                // Far off it all goes into the sky behind it.
                float far = length(i.world - _WorldSpaceCameraPos);
                c = lerp(c, SkyColor(-eye.y), i.kind.x * smoothstep(90.0, 420.0, far));
                return SprayOut(Hazy(c, i.world));
            }
            ENDCG
        }
    }
    Fallback Off
}
