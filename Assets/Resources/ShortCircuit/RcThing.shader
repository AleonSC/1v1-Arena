// Whatever moves in Short Circuit: cars, the remote, the cat. The points' colour: red, green, blue, and what it is: 40 for each kind (0 dull,
// 1 lacquer, 2 metal, 3 shines by itself), and how rough it is, from 0 to 39. See what() in Art/ShortCircuit/pack.py.
Shader "Arena/Rc Thing"
{
    Properties
    {
        _Own ("Another colour, and how much of it", Vector) = (0, 0, 0, 0)
        _Held ("1: it is in the player's hands, where nothing in the world puts it in the shade", Vector) = (0, 0, 0, 0)
    }
    CGINCLUDE
    #pragma target 3.5
    #include "UnityCG.cginc"
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; };
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Cull Off // some of the little parts are open, or face the other way

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"
            #include "RcLight.cginc"
            float4 _Own, _Held;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 color : TEXCOORD2;
                float4 is : TEXCOORD3; // lacquer, metal, shines, rough
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                float3 c = lerp(v.color.rgb, _Own.rgb, _Own.a);
                o.color = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); // into light
                float n = floor(v.color.a * 255.0 + 0.5), kind = floor(n / 40.0);
                o.is = float4(kind == 1.0 ? 1.0 : 0.0, kind == 2.0 ? 1.0 : 0.0, kind == 3.0 ? 1.0 : 0.0, (n - kind * 40.0) / 39.0);
                TRANSFER_SHADOW(o)
                return o;
            }

            // What is mirrored: the sky, brighter low down, and the ground
            float3 Around(float3 r) { return lerp(_RcGround.rgb * 0.8, _RcSky.rgb * lerp(1.5, 0.85, saturate(r.y * 1.6)), smoothstep(-0.12, 0.14, r.y)); }
            float Glint(float h, float power) { return (power + 2.0) / 8.0 * pow(max(h, 0.0001), power); }

            float4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), l = _RcSun.xyz, a = i.color;
                if (dot(n, v) < 0.0) n = -n;
                float3 r = reflect(-v, n);
                float held = _Held.x, sun = lerp(min(1.0, SHADOW_ATTENUATION(i)) * Sunny(i.world), 1.0, held), face = saturate(dot(n, l)), h = saturate(dot(n, normalize(l + v))), rim = pow(1.0 - saturate(dot(n, v)), 5.0);
                float3 light = _RcSunLook.rgb * (face * sun), fill = lerp(_RcGround.rgb * lerp(0.55, 1.0, held), _RcSky.rgb, n.y * 0.5 + 0.5);
                float rough = max(0.12, i.is.w), power = min(900.0, 2.0 / (rough * rough * rough * rough));
                float3 c = a * (light + fill) * (1.0 - i.is.y);
                // Its own shine, then the lacquer's
                float3 bare = lerp(float3(0.04, 0.04, 0.04), a, i.is.y);
                c += bare * light * Glint(h, power) * 0.7 + bare * Around(r) * lerp(0.3, 1.0, i.is.y) * (1.0 - 0.6 * rough);
                float f = (0.045 + 0.75 * rim) * i.is.x;
                c = c * (1.0 - f) + f * Around(r) + i.is.x * 0.05 * light * min(26.0, Glint(h, 620.0));
                c = lerp(c, a * 1.25 + c * 0.15, i.is.z);
                return float4(Shown(Film(c)), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            struct v2f { V2F_SHADOW_CASTER; };
            v2f vert(appdata v) { v2f o; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
