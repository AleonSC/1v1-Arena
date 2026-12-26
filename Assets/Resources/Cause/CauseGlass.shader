// The windows of the car: next to nothing head on, the sky and somebody's strobes at a slant, and smears where a torch catches them.
Shader "Cause/Glass"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            // Or the Editor draws it plain light blue until it has been compiled.
            #pragma editor_sync_compilation
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Cause.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // A window that has been wound down is inside the door.
                clip(i.world.y - 1.035 + step(i.world.z - _CauseCar.z, -1.40) * 0.1);
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal), r = reflect(-v, n);
                float edge = pow(1.0 - saturate(abs(dot(n, v))), 4.0), f = 0.045 + 0.80 * edge;
                float3 c = CauseHeaven(normalize(float3(r.x, max(r.y, 0.02), r.z))) * (2.0 * f);
                c += _CauseMoonLook.rgb * (CauseGloss(n, v, _CauseMoon.xyz, 0.08) * 0.05);
                float2 q = i.uv;
                float wiped = smoothstep(0.10, 0.02, abs(length(q - float2(0.32, -0.15)) - 0.62)), dirt = smoothstep(0.45, 0.80, Fbm(i.world * 7.0)) * 0.6 + wiped * step(0.6, i.world.z - _CauseCar.z) * 0.35;
                float3 lit = float3(0, 0, 0);
                [unroll] for (int k = 0; k < 4; k++)
                {
                    float3 to = _CauseLamp[k].xyz - i.world;
                    float far = dot(to, to);
                    to /= sqrt(max(far, 1e-3));
                    lit += _CauseLampLook[k].rgb * ((CauseGloss(n, v, to, 0.14) * 0.03 + 0.02 * dirt) / (1.0 + far * 0.10));
                }
                c += lit;
                return float4(CauseOut(c, 1.0).rgb, saturate(0.05 + 0.45 * edge + 0.10 * dirt));
            }
            ENDCG
        }
    }
    Fallback Off
}
