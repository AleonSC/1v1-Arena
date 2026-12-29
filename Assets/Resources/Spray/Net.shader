// The net under the rooftops of Spray Rush: dark cloth you can see the mist through, with straps that glow like the pads do. It gives
// way where somebody comes down, and waves run out from there (see SprayNet).
Shader "Arena/Spray Net"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Spray.cginc"

            float4 _SprayDent0, _SprayDent1; // where each player last came down (x, z), and how many seconds ago
            float _SprayReach;               // how far it goes on past the town

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float wave : TEXCOORD1; };

            // Down with whoever lands in it, at the pace SprayRunner goes, and then it swings out.
            float Dent(float2 at, float4 dent)
            {
                float far = length(at - dent.xy), t = dent.z - far / 16.0;
                return t <= 0.0 ? 0.0 : -0.95 * sin(t * 24.0) * exp(-t * 3.2) / (1.0 + far * far * 0.22);
            }

            v2f vert(appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.wave = Dent(o.world.xz, _SprayDent0) + Dent(o.world.xz, _SprayDent1);
                o.world.y += o.wave + 0.05 * sin(o.world.x * 0.7 + _Time.y * 0.9) * sin(o.world.z * 0.6 + _Time.y * 0.7);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            // 1 on a line `wide` across in the middle of every 1 of x; further off it turns into an even shine.
            float Straps(float x, float wide, float pixel)
            {
                float line_ = saturate((wide * 0.5 - abs(frac(x) - 0.5)) / pixel + 0.5) * saturate(wide / pixel);
                return lerp(line_, wide, saturate(pixel * 1.6 - 0.35));
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 eye = normalize(_WorldSpaceCameraPos - i.world);
                float2 at = float2(i.world.x + i.world.z, i.world.x - i.world.z) * 0.62, pixel = max(fwidth(at), 1e-4);
                float strap = max(Straps(at.x, 0.058, pixel.x), Straps(at.y, 0.058, pixel.y));

                // Rope round the outside, and where it's tied to the walls.
                float2 past = max(-i.world.xz, i.world.xz - _SpraySize.xy);
                float left = _SprayReach - max(past.x, past.y), wide = max(fwidth(left), 1e-4);
                float rope = saturate((0.16 - abs(left - 0.2)) / wide + 0.5);
                float3 in_ = float3(i.world.x, 1.2, i.world.z).xzy / _SpraySize.xyz;
                float town = all(in_.xy > 0.0) && all(in_.xy < 1.0) ? 1.0 : 0.0;
                float air = UNITY_SAMPLE_TEX3D_LOD(_SprayOpen, in_, 0).r;
                rope = max(rope, town * smoothstep(0.72, 0.62, air));

                // Pushed up from below, over and over, so that it looks like what it does.
                float ring = sin(length(i.world.xz - _SpraySize.xy * 0.5) * 0.5 - _Time.y * 2.2);
                float shine = 0.14 + 0.09 * smoothstep(0.55, 1.0, ring) + 1.1 * saturate(abs(i.wave) * 1.6);

                float3 light = MOONLIGHT * 0.6 + float3(0.05, 0.03, 0.15) + PaintLight(float3(i.world.x, 1.2, i.world.z), float3(0, 1, 0), 0.0, eye, 0.3) * town;
                float3 cloth = float3(0.035, 0.028, 0.085) * light, lime = float3(0.5776, 1.0, 0.0232);
                float much = max(strap, rope);
                float3 c = lerp(cloth, lime * (light * 0.5 + shine * SHINE * lerp(1.0, 0.55, rope)), much);
                float4 o = SprayOut(Hazy(c, i.world));
                float a = lerp(0.5, 1.0, much);
                return float4(o.rgb * a, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
