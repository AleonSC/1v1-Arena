// Apex Rush's wormholes: the tunnel a player is flung down, and the portals at either end of it.
Shader "Arena/Apex Wormhole"
{
    Properties
    {
        _Kind ("0: tunnel, 1: portal", Float) = 0
        _Color ("The portal's rim, as an amount of light", Vector) = (0.2, 1.6, 0.8, 1)
        _Power ("How far the portal is open", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "ApexWorm.cginc"

            float4 _Color;
            float _Kind, _Power;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 own : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.own = v.vertex.xyz;
                return o;
            }

            /// The way out is at z = 0, and so bright that nothing beyond it can be seen.
            float4 Tunnel(v2f i)
            {
                float away = length(_WorldSpaceCameraPos - i.world), end = saturate(exp(i.own.z / 16.0));
                float3 light = ApexWorm(atan2(i.own.x, -i.own.y) / 6.2832, i.own.z, away);
                return float4(ApexOut(lerp(light, ApexWormCore * 2.2 + 0.7, end)), 1.0);
            }

            /// A disc one unit across the middle, that is a window on the tunnel behind it. From behind it is the same.
            float4 Portal(v2f i)
            {
                float2 p = i.own.xy;
                float r = length(p), turn = atan2(p.x, -p.y) / 6.2832, t = _ApexTime;
                // The rim never holds still.
                float wave = tex2Dlod(_ApexNoise, float4(turn * 2.0 + t * 0.21, t * 0.13, 0.0, 1.0)).g + tex2Dlod(_ApexNoise, float4(turn * 3.0 - t * 0.34, 0.5 + t * 0.09, 0.0, 1.0)).g - 1.0;
                float rim = 0.93 + 0.055 * wave, off = r - rim, soft = max(fwidth(r), 0.004);

                float3 d = normalize(mul((float3x3)unity_WorldToObject, i.world - _WorldSpaceCameraPos));
                d.z = max(abs(d.z), 0.02);
                // Whirls in towards the middle.
                float a = 5.5 * (1.0 - min(r, 1.0)) * (1.0 - min(r, 1.0)) - t * 1.1, s = sin(a), c = cos(a);
                float3 from = float3(p.x * c - p.y * s, p.x * s + p.y * c, 0.0), way = float3(d.x * c - d.y * s, d.x * s + d.y * c, d.z);
                from.xy *= min(1.0, 0.999 / max(r, 0.001));
                from.z = t * 34.0;
                float3 inside = ApexWormFrom(from, way, 1.0, 8.0) * 1.15;
                inside += _Color.rgb * exp(off * 10.0) * 0.45;

                float arcs = pow(saturate(tex2Dlod(_ApexNoise, float4(turn * 3.0 - t * 0.9, r * 0.35 - t * 0.6, 0.0, 0.5)).g * 1.25), 4.0);
                float band = exp(-off * off * 900.0) * (0.55 + 1.6 * arcs), halo = exp(-max(off, 0.0) * 9.0) * saturate((1.5 - r) * 3.0) * (0.13 + 0.5 * arcs * exp(-max(off, 0.0) * 6.0));
                float full = saturate(0.5 - off / soft);
                float3 light = ApexOut(inside) * full + ApexOut(_Color.rgb * band * 1.1 + 0.22 * band * band) + ApexOut(_Color.rgb * 0.7) * halo * (1.0 - full);

                float far = length(i.world - _WorldSpaceCameraPos), air = exp(-far * far * 0.0000016 - far * 0.0004) * saturate(_Power * 4.0);
                return float4(light * air, saturate(full + band) * air);
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Kind < 0.5) return Tunnel(i);
                return Portal(i);
            }
            ENDCG
        }
    }
    Fallback Off
}
