// Water that isn't the sea. _Kind 0: what stands in the waist of a ship; it stays level while the ship rolls. 1: jets through its holes.
Shader "Broadside/Water"
{
    Properties { _Kind ("Kind", Float) = 0 _Flood ("How deep, how rough", Vector) = (0, 0, 0, 0) }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Offset -1, -1

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Ships.cginc"

            float _Kind;
            float4 _Flood;
            float4x4 _FromShip, _ToShip;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float3 ship : TEXCOORD3; float4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.uv = v.uv;
                o.color = v.color;
                o.normal = v.normal;
                o.ship = v.vertex.xyz;
                if (_Kind < 0.5)
                {
                    float3 s = v.vertex.xyz, up = mul((float3x3)_ToShip, float3(0.0, 1.0, 0.0));
                    float2 lean = clamp(up.xz / max(up.y, 0.2), -0.35, 0.35) * 0.85;
                    float slosh = sin(s.x * 1.9 + _ShipsSea.x * 2.3) * sin(s.z * 1.1 - _ShipsSea.x * 1.7) * 0.5 + sin(s.z * 2.7 + _ShipsSea.x * 3.1) * 0.25;
                    s.y = _Flood.x - dot(s.xz, lean) + slosh * _Flood.y;
                    o.ship = s;
                    o.world = mul(_FromShip, float4(s, 1.0)).xyz;
                    o.normal = float3(0.0, 1.0, 0.0);
                }
                else
                {
                    o.world = mul(_FromShip, float4(v.vertex.xyz, 1.0)).xyz;
                    o.normal = mul((float3x3)_FromShip, v.normal);
                }
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float t = _ShipsSea.x;
                float3 v = normalize(_WorldSpaceCameraPos - i.world), sky = lerp(_ArtHorizon.rgb, _ArtZenith.rgb, 0.5);
                float3 froth = float3(0.80, 0.84, 0.84) * (sky * 0.8 + _ArtSun.rgb * 0.4);
                if (_Kind < 0.5)
                {
                    float deep = i.ship.y, side = HullHalf(i.ship.z, max(i.ship.y, 0.0)) - 0.1 - abs(i.ship.x);
                    clip(min(deep - 0.004, side));
                    clip(min(i.ship.z + 3.42, 3.62 - i.ship.z));
                    float4 a = tex2D(_ShipsRipples, i.ship.xz * 0.34 + float2(t * 0.05, t * 0.03)), b = tex2D(_ShipsRipples, i.ship.zx * 0.71 + float2(-t * 0.06, t * 0.05));
                    float3 n = normalize(float3((a.r + b.g - 1.0) * 0.55, 1.0, (a.g + b.r - 1.0) * 0.55));
                    float edge = 0.03 + 0.97 * pow(1.0 - saturate(dot(n, v)), 5.0);
                    float3 r = reflect(-v, n);
                    r.y = abs(r.y);
                    float3 light = lerp(float3(0.020, 0.066, 0.066) * (sky * 1.5 + _ArtSun.rgb * 0.3), ArtSky(r) * 0.8, edge);
                    float shine = ArtGloss(n, v, _ArtSunDir.xyz, 0.16);
                    light += _ArtSun.rgb * edge * shine;
                    float foam = max(smoothstep(0.30, 0.0, side), smoothstep(0.08, 0.0, deep) * 0.7) + 0.16;
                    float white = smoothstep(1.0 - foam, 1.3 - foam, a.a * 0.6 + b.a * 0.4 + 0.1);
                    light = lerp(light, froth * 0.8, white * 0.8);
                    float hide = saturate(lerp(0.42, 0.95, saturate(deep / 0.55)) + white * 0.4 + edge * 0.5) * smoothstep(0.0, 0.03, deep);
                    return ShipOut(light, i.world, 1.0) * hide;
                }
                {
                    float streak = tex2D(_ShipsRipples, float2(i.uv.x * 0.5, i.uv.y * 0.45 - t * 1.5)).a * 0.6 + tex2D(_ShipsRipples, float2(i.uv.x * 0.9 + 0.3, i.uv.y * 0.8 - t * 2.3)).b * 0.6;
                    float edge = pow(1.0 - abs(dot(normalize(i.normal), v)), 2.0);
                    float white = saturate(streak * 1.1 + i.uv.y * 0.18 - 0.2);
                    float3 light = lerp(float3(0.05, 0.13, 0.13) * (sky + _ArtSun.rgb * 0.4), froth, saturate(white + edge * 0.4));
                    float hide = i.color.a * saturate(0.45 + white * 0.6 + edge * 0.4);
                    return ShipOut(light, i.world, 1.0) * hide;
                }
            }
            ENDCG
        }
    }
    Fallback Off
}
