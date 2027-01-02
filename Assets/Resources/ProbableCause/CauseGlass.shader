// The windows of the car: nothing at all head on, a strip of sky at a slant, and two slashes of light across them, red or blue with the strobes.
Shader "Cause/Glass"
{
    SubShader
    {
        Tags { "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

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
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal), p = i.world - _CauseCar.xyz;
                float slant = Cut(1.0 - abs(dot(n, v)), 0.80, 0.0);
                // The slashes go along with whoever looks, a little.
                float across = (abs(n.x) > 0.6 ? p.z : p.x) + p.y * 0.55 + dot(_WorldSpaceCameraPos - _CauseCar.xyz, float3(0.10, 0.0, 0.10)), q = frac(across * 0.62) / 0.62;
                float slash = saturate((0.085 - abs(q - 0.50)) / max(fwidth(across), 0.002) + 0.5) + saturate((0.022 - abs(q - 0.66)) / max(fwidth(across), 0.002) + 0.5);
                float outside = 1.0 - Cabin(_WorldSpaceCameraPos), red = _CauseStrobe.x * step(p.z, 0.4), blue = _CauseStrobe.y * step(p.z, 0.4);
                float3 c = lerp(slant > 0.5 ? SKY_LOW : PALE, RED_PALE, step(0.5, red)); c = lerp(c, BLUE_PALE, step(0.5, blue));
                float a = saturate(slant * 0.34 + saturate(slash) * lerp(0.05, 0.13, outside));
                clip(a - 0.004);
                return CauseOut(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
