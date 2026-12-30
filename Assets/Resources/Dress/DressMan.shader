// The two of them: chrome, and what they wear. Light runs through the robes, and all of it can slip, come apart and form again out of little cubes.
// uv: their place in the picture, and which hand it is. uv1, uv2: four bones and how much a corner hangs on each; for loose cloth uv1 is where on it, and how it frays.
Shader "Arena/Dress Man"
{
    Properties
    {
        _MainTex ("Cloth", 2D) = "black" {}
        _Woven ("What shines in it", 2D) = "black" {}
        _Kind ("0 robe, 1 chrome, 2 loose cloth", Float) = 0
        _Flip ("-1: in the floor", Float) = 1
    }
    CGINCLUDE
    #include "Dress.cginc"
    float4 _Bones[57]; // three rows each
    float4 _Hands;     // x, y: whether each hand is open
    float4 _State;     // formed, slipping, flashing, worn
    float4 _Glow, _Glow2; // w: how bright; how much of a pearl it is
    float _Kind, _Flip;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 uv : TEXCOORD0; float4 bones : TEXCOORD1; float4 hangs : TEXCOORD2; };

    void Place(inout float4 at, inout float3 n, appdata v)
    {
        if (_Kind < 1.5)
        {
            int4 i = (int4)(v.bones + 0.5) * 3;
            float4 a = _Bones[i.x] * v.hangs.x + _Bones[i.y] * v.hangs.y + _Bones[i.z] * v.hangs.z + _Bones[i.w] * v.hangs.w;
            float4 b = _Bones[i.x + 1] * v.hangs.x + _Bones[i.y + 1] * v.hangs.y + _Bones[i.z + 1] * v.hangs.z + _Bones[i.w + 1] * v.hangs.w;
            float4 c = _Bones[i.x + 2] * v.hangs.x + _Bones[i.y + 2] * v.hangs.y + _Bones[i.z + 2] * v.hangs.z + _Bones[i.w + 2] * v.hangs.w;
            float4 p = float4(at.xyz, 1.0);
            // 1 and 2 are the leading fist and open hand, 3 and 4 the others: the ones not in use shrink away
            float hand = v.uv.z;
            if (hand > 0.5 && abs((hand > 2.5 ? _Hands.y : _Hands.x) - (hand > 1.5 && hand < 2.5 || hand > 3.5 ? 1.0 : 0.0)) > 0.5) p = 0.0;
            at = float4(dot(a, p), dot(b, p), dot(c, p), 1.0);
            if (p.w < 0.5) at = float4(0.0, -50.0, 0.0, 1.0);
            n = float3(dot(a.xyz, n), dot(b.xyz, n), dot(c.xyz, n));
        }
        float t = _DressNow.x, g = Any(float2(floor(at.y * 22.0 + floor(t * 24.0) * 3.0), floor(t * 24.0)));
        at.x += (g - 0.5) * step(0.62, g) * _State.y * 0.5;
        at.z += (frac(g * 7.0) - 0.5) * step(0.7, g) * _State.y * 0.35;
    }

    /// What is left out where they have not formed yet, or where the cloth is torn. Returns how near its edge this is, and how frayed.
    float2 Missing(float3 world, float4 own)
    {
        float3 cell = floor(world * 46.0);
        float any = Any(cell.xy + cell.z * 7.13), form = _State.x * 2.35 - world.y - any * 0.35, t = _DressNow.x, frayed = 0.0;
        clip(form);
        if (_Kind > 1.5)
        {
            float2 c = floor(own.xy * own.zw);
            float n = Any(c + floor(t * 3.0 + Any(c) * 9.0) * 0.13), k = own.y / (0.045 + _State.w * 0.42);
            clip(k < 1.0 && n > k * 0.9 + 0.12 ? -1.0 : 1.0);
            frayed = (1.0 - smoothstep(0.3, 1.25, k)) * 0.9 * (0.5 + any);
        }
        return float2((1.0 - smoothstep(0.0, 0.12, form)) * step(_State.x, 0.999), frayed);
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+50" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "AutoLight.cginc"

            sampler2D _MainTex, _Woven;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float4 own : TEXCOORD3;
                SHADOW_COORDS(4)
            };

            v2f vert(appdata v)
            {
                v2f o;
                Place(v.vertex, v.normal, v);
                o.world = v.vertex.xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world * float3(1.0, _Flip, 1.0), 1.0));
                o.normal = v.normal;
                o.uv = v.uv.xy;
                o.own = v.bones;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                OnlyInFloor(i.world, _Flip);
                float2 gone = Missing(i.world, i.own);
                float t = _DressNow.x;
                float3 n = normalize(i.normal), v = normalize(Eye(_Flip) - i.world), glow = _Glow.rgb;
                float shade = lerp(0.85, SHADOW_ATTENUATION(i), step(0.0, _Flip));
                if (dot(n, v) < -0.15) n = -n;
                float nv = abs(dot(n, v)), rim = pow(1.0 - nv, 3.0), silk = _Glow2.w;
                float3 pearl = 0.5 + 0.5 * cos(6.283 * (nv * 1.15 + i.world.y * 0.35 + float3(0.0, 0.33, 0.67)) + t * 0.25), c;

                float3 cloth = Paint(tex2D(_MainTex, i.uv).rgb);
                float woven = tex2D(_Woven, i.uv).r;
                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    c = Lit(float3(0.397, 0.419, 0.509), n, v, shade, 0.16, 1.0, 1.25);
                    c += lerp(glow, pearl, 0.35) * rim * 0.55;
                    c += glow * (smoothstep(0.86, 1.0, sin(i.world.y * 260.0 - t * 5.0) * 0.5 + 0.5) * 0.05 + smoothstep(0.985, 1.0, sin(i.world.y * 9.0 - t * 1.7) * 0.5 + 0.5) * 0.35);
                }
                else
                {
                    float along = saturate((i.uv.x + 1.0 - i.uv.y) * 0.5 + 0.25 * sin((1.0 - i.uv.y) * 7.0 + i.uv.x * 3.0));
                    float3 light = lerp(glow, _Glow2.rgb, along * along);
                    cloth = lerp(cloth, light, woven * 0.6);
                    cloth *= lerp(1.0, 0.55 + pearl * 0.9, silk * 0.55);
                    c = Lit(cloth, n, v, shade, silk > 0.9 ? 0.38 : 0.58, silk > 0.9 ? 0.15 : 0.08, silk > 0.9 ? 0.55 : 0.7);
                    float run = 0.62 + 0.55 * smoothstep(0.72, 1.0, sin(i.world.y * 5.0 + i.uv.x * 8.0 - t * 2.6) * 0.5 + 0.5) + 0.12 * sin(t * 3.0 + i.world.x * 4.0);
                    c += light * Paint(woven.xxx) * _Glow.w * run * (1.0 + _State.w * 0.5);
                    c += lerp(glow, pearl, 0.35 + 0.4 * silk) * rim * (0.30 + 0.5 * silk);
                }
                c += (glow * 2.6 + 0.5) * gone.x + lerp(glow, _Glow2.rgb, 0.5) * gone.y;
                c += lerp(glow, 1.0, 0.35) * _State.z * (0.16 + rim * 1.9);
                return float4(c * Dim(i.world, _Flip), 1.0);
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
            struct v2f { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; float4 own : TEXCOORD2; };
            v2f vert(appdata v) { v2f o; Place(v.vertex, v.normal, v); o.world = v.vertex.xyz; o.own = v.bones; TRANSFER_SHADOW_CASTER_NORMALOFFSET(o) return o; }
            float4 frag(v2f i) : SV_Target { Missing(i.world, i.own); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
}
