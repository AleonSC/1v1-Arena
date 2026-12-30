// The two of them in Hang Time, and the cloth they wear: black and white, but for the one thing each has in a colour.
// Colour alpha: 1/255 white whatever the light, 2/255 their own colour. Bodies: uv0 which bones, uv1 how much of each. Cloth is in place already.
Shader "Arena/Hang Person"
{
    Properties
    {
        _Own ("Their own colour", Vector) = (1, 0, 0, 0)
        _How ("1 a body with bones, 0 cloth; how white they flash; 1 the back of the cloth is in their colour", Vector) = (0, 0, 0, 0)
    }
    CGINCLUDE
    #include "Hang.cginc"
    float4 _Own, _How;
    float4 _Bones[51]; // three rows each
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };

    void Pose(inout float4 at, inout float3 n, float4 which, float4 much)
    {
        if (_How.x < 0.5) return;
        float4 a = 0.0, b = 0.0, c = 0.0;
        for (int i = 0; i < 4; i++)
        {
            int k = (int)(which[i] + 0.5) * 3;
            a += _Bones[k] * much[i]; b += _Bones[k + 1] * much[i]; c += _Bones[k + 2] * much[i];
        }
        float4 p = float4(at.xyz, 1.0);
        at = float4(dot(a, p), dot(b, p), dot(c, p), 1.0);
        n = float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n));
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                Pose(v.vertex, v.normal, v.uv, v.more);
                o.world = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = v.normal;
                o.color = v.color;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float tag = floor(i.color.a * 255.0 + 0.5), back = 0.0;
                if (_How.x < 0.5 && dot(n, v) < 0.0) { n = -n; back = _How.z; }
                if (back > 0.5) tag = 2.0;
                float moon = saturate(dot(n, _WorldSpaceLightPos0.xyz)), rim = pow(1.0 - saturate(dot(n, v)), 2.6), up = saturate(n.y);
                if (tag > 1.5) return HangOut(_Own.rgb * (0.62 + moon * 0.6 + 0.3 * up + rim * 0.15), 0.0);
                float light = pow(Grey(i.color.rgb), 1.25) * (0.50 + moon * 0.75 + 0.30 * up) + rim * (0.20 + 0.22 * saturate(n.y + 0.2));
                if (tag > 0.5) light = 1.0;
                return HangOut(lerp(light, 1.0, _How.y).xxx, 0.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; Pose(v.vertex, v.normal, v.uv, v.more); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
