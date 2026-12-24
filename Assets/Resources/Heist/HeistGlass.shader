// The glass over a case, and the hole the thief cuts in it: a white-hot line that runs round, then a round gap.
Shader "Arena/Heist Glass"
{
    Properties
    {
        _Tint ("Tint", Color) = (0.8, 0.95, 1, 1)
        _Cut ("How far round, and which way the cut side faces (x, z)", Vector) = (0, 0, 1, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Heist.cginc"

            half4 _Tint;
            float4 _Cut;

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 local : TEXCOORD2; };

            v2f vert (float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.world = mul(unity_ObjectToWorld, vertex).xyz;
                o.normal = UnityObjectToWorldNormal(normal);
                o.local = o.world - mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                n = dot(n, view) < 0 ? -n : n;
                half3 glow = 0;
                if (_Cut.x > 0.001 && dot(i.local.xz, _Cut.yz) > 0.37)
                {
                    float2 at = float2(dot(i.local.xz, float2(_Cut.z, -_Cut.y)), i.local.y - 1.42);
                    float r = length(at), round_ = frac(atan2(at.x, at.y) * 0.15915494 + 1);
                    if (_Cut.x >= 1) clip(r - 0.17);
                    float behind = _Cut.x - round_;
                    float ring = smoothstep(0.012, 0.002, abs(r - 0.17)) * step(0, behind);
                    glow = ring * lerp(half3(0.9, 0.16, 0.03), half3(4.5, 2.3, 0.9), saturate(1 - behind * 5) * step(_Cut.x, 0.999)) * (_Cut.x >= 1 ? 0.25 : 1);
                    glow += half3(1, 0.45, 0.15) * 0.006 / (0.0015 + dot(at - 0.17 * float2(sin(_Cut.x * 6.2831853), cos(_Cut.x * 6.2831853)), at - 0.17 * float2(sin(_Cut.x * 6.2831853), cos(_Cut.x * 6.2831853)))) * step(_Cut.x, 0.999);
                }
                half facing = saturate(dot(n, view)), f = 0.05 + 0.75 * pow(1 - facing, 4);
                half3 mirror = Around(i.world, reflect(-view, n), RoomOf(i.world), 0);
                half4 c = Over(mirror * f * 1.4 + glow, 1, 0.12);
                c.a = saturate(f * 0.5 + 0.05);
                c.rgb += AirLight(i.world, n, RoomOf(i.world)) * _Tint.rgb * 0.035;
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
