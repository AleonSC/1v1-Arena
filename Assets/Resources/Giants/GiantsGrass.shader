// The blades of grass of Loose Ball. There is one patch of them, which goes along with the ball: a blade that is left behind comes up again on the
// other side. They lie down round the ball, there are few where it is muddy, and none in the water.
Shader "Arena/Giants Grass"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+5" "DisableBatching" = "True" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "GiantsAir.cginc"
            #include "GiantsPitch.cginc"

            float4 _Patch; // where its middle is (x, z), and how wide and deep it is
            // The point off its root; its root, how far up the blade it is, and something of its own
            struct appdata { float4 vertex : POSITION; float4 root : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 how : TEXCOORD2; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                float2 root = v.root.xy, size = _Patch.zw;
                root += floor((_Patch.xy - root) / size + 0.5) * size;
                float up = v.root.z, own = v.root.w, mud = Mud(root);
                float far = length(root - _WorldSpaceCameraPos.xz), high = (1.0 - 0.80 * mud) * step(mud * 1.15, own + 0.25) * (1.0 - Puddle(root));
                high *= smoothstep(68.0, 44.0, far) * smoothstep(0.5, 0.42, max(abs(root.x - _Patch.x) / size.x, abs(root.y - _Patch.y) / size.y));
                float2 off = root - _GiantsBall.xz;
                float d = length(off), press = smoothstep(2.6, 1.0, d) * smoothstep(3.5, 1.4, _GiantsBall.y);
                float gust = sin(_GiantsSun.w * 2.1 + root.x * 0.31 + root.y * 0.17) * 0.10 + sin(_GiantsSun.w * 5.3 + own * 30.0) * 0.05;
                float3 p = float3(root.x, 0.0, root.y) + v.vertex.xyz * float3(1.0, high * (1.0 - 0.72 * press), 1.0) * (high > 0.02 ? 1.0 : 0.0);
                p.xz += (off / max(d, 0.1) * press * 0.55 + float2(gust, gust * 0.4)) * up * up;
                o.world = p;
                o.normal = normalize(float3(v.vertex.x * 0.6 + (own - 0.5) * 0.9, 1.0, (frac(own * 7.0) - 0.5) * 0.9));
                o.how = float4(up, own, mud, Paint(root, 0.15));
                v.vertex = float4(p, 1.0);
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float up = i.how.x, own = i.how.y, shade = SHADOW_ATTENUATION(i);
                float stripe = smoothstep(-0.06, 0.06, sin((i.world.x + 3.5) * 0.4488));
                float3 c = lerp(float3(0.030, 0.115, 0.018), float3(0.080, 0.215, 0.034), up) * lerp(0.75, 1.15, stripe) * (0.7 + 0.6 * own);
                c = lerp(c, float3(0.19, 0.16, 0.045), step(0.90, own) * 0.8);
                c = lerp(c, float3(0.070, 0.045, 0.022), i.how.z * 0.6 * (1.0 - up));
                c = lerp(c, float3(0.80, 0.82, 0.76), i.how.w * 0.9);
                Stuff s; s.colour = c; s.gloss = 0.26; s.wet = 0.10; s.sheen = 0.6;
                float3 o = Lit(s, i.world, normalize(i.normal), shade, 0.35 + 0.65 * up);
                o += c * float3(1.0, 0.80, 0.42) * 0.75 * up * shade; // the light comes through from behind
                o = lerp(o, float3(1.0, 0.13, 0.004) * 0.8, Lane(i.world.xz, 0.3).x * (0.85 - 0.25 * up));
                return Film(Fog(o, i.world), 1.0);
            }
            ENDCG
        }
    }
}
