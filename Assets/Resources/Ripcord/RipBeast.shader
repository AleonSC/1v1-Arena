// A beast: made of light, but solid enough to make out every feather. How it moves is baked into its texture coordinates (see
// Art/Ripcord/beasts.py), and so is where it goes up in flames: the ends of feathers, manes and tails burn away and grow back.
Shader "Arena/Ripcord Beast"
{
    Properties
    {
        _Shine ("What it glows with", Color) = (1, 1, 1, 1)
        _Move ("Where in its movement it is, how far that goes, its size", Vector) = (0, 1, 1, 0)
        _Show ("How much of it is there, how solid, how bright", Vector) = (1, 1, 1, 0)
        _Aura ("What burns round it: how wide, how high it licks, how fast, how strong", Vector) = (0.05, 0.1, 1, 1)
    }
    CGINCLUDE
    #include "Rip.cginc"

    half4 _Shine;
    float4 _Move, _Show, _Aura;

    struct appdata
    {
        float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR;
        float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float2 uv3 : TEXCOORD3; float2 uv4 : TEXCOORD4; float2 uv5 : TEXCOORD5;
    };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float4 local : TEXCOORD2; half4 color : COLOR; half burn : TEXCOORD3; };

    // wide: how far off its skin, for what burns round it.
    v2f Place(appdata v, float wide)
    {
        v2f o;
        float s = sin(_Move.x - v.uv0.x) * _Move.y, k = cos(_Move.x - v.uv0.x) * _Move.y;
        // The mesh is mirrored on its way into Unity; these numbers aren't. And they are in metres, however the file was scaled.
        float3 to = float3(-v.uv1.x, v.uv1.y, v.uv2.x) * s + float3(-v.uv2.y, v.uv3.x, v.uv3.y) * (s * s) + float3(-v.uv4.x, v.uv4.y, v.uv5.x) * k;
        float size = length(float3(unity_ObjectToWorld[0][0], unity_ObjectToWorld[1][0], unity_ObjectToWorld[2][0])), metre = _Move.z / max(size, 1e-5);
        float3 rest = v.vertex.xyz / max(metre, 1e-5);
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.world = mul(unity_ObjectToWorld, v.vertex).xyz + mul((float3x3)unity_ObjectToWorld, to) * metre;
        half burn = v.uv5.y > 1.5 ? v.uv5.y - 2 : v.uv5.y; // 2 more: too thin to have anything burning round it
        // What burns flutters.
        float t = _RipTime.x * (2.2 + _Aura.z);
        float3 lick = float3(Noise(rest.yz * 3.1 + t) - 0.5, Noise(rest.xy * 3.7 + float2(5, -t)) * 0.7, Noise(rest.xz * 3.3 - t) - 0.5);
        o.world += lick * (burn * 0.13 * _Move.z);
        if (wide > 0)
        {
            float tongue = Noise(float2(rest.x * 6 + rest.y * 5, rest.z * 4 - t * 1.1)) * 0.65 + Noise(float2(rest.x * 13 - rest.y * 11, rest.z * 8 - t * 2)) * 0.35;
            o.world += (o.normal * (wide * (0.45 + 0.75 * tongue)) + float3(0, 1, 0) * (_Aura.y * tongue * tongue * saturate(o.normal.y + 0.65))) * _Move.z;
        }
        o.pos = wide > 0 && v.uv5.y > 1.5 ? float4(2, 2, 2, 1) : mul(UNITY_MATRIX_VP, float4(o.world, 1)); // off the screen
        o.local = float4(v.uv0.y, rest);
        o.color = v.color;
        o.burn = burn;
        return o;
    }

    // Below 0: not there yet. It comes out of the blade from the feet up.
    float There(v2f i)
    {
        float rough = Noise(i.local.yw * 7 + 3) * 0.6 + Noise(i.local.yw * 17 + i.local.x * 9) * 0.4;
        return _Show.x * 1.35 - i.local.x - rough * 0.3;
    }

    // How far a spot is from being burnt away, below 0 it is.
    float Left(v2f i)
    {
        float t = _RipTime.x * (1.6 + _Aura.z);
        float2 p = float2(i.local.y * 5 + i.local.z * 6, i.local.w * 5 - t);
        float fire = Noise(p) * 0.6 + Noise(p * 2.7 + float2(3, -t * 0.8)) * 0.4;
        return 1.08 - i.burn * (0.42 + 1.05 * fire);
    }
    ENDCG

    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass // only how near it is, so that its far side doesn't show through
        {
            ColorMask 0
            ZWrite On
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment none
            v2f vert(appdata v) { return Place(v, 0); }
            half4 none(v2f i) : SV_Target { clip(min(There(i), Left(i))); return 0; }
            ENDCG
        }

        Pass // what burns round it: the inside of a larger skin, seen past its edges. The brightest counts, so that feathers don't pile up
        {
            BlendOp Max
            Blend One One
            Cull Front
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            v2f vert(appdata v) { return Place(v, _Aura.x); }
            half4 frag(v2f i) : SV_Target
            {
                float there = There(i);
                clip(there);
                half in_ = saturate(-dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                float t = _RipTime.x * (1.2 + _Aura.z);
                float2 p = float2(i.local.y * 6 + i.local.z * 5, i.local.w * 4 - t);
                half fire = Noise(p) * 0.6 + Noise(p * 2.3 + float2(7, -t)) * 0.4;
                half k = smoothstep(0.0, 1.25, in_ * (0.35 + 1.3 * fire)) * (1 - 0.7 * i.burn);
                half surge = saturate(_Show.z * 1.5 - 1.5);
                half3 shine = Lin(_Shine.rgb), c = shine * (k * k * (0.55 + 0.6 * k));
                return Out(c * _Aura.w * (0.75 + 1.1 * surge) * saturate(_Show.y * 1.15), 0);
            }
            ENDCG
        }

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            v2f vert(appdata v) { return Place(v, 0); }

            half4 frag(v2f i) : SV_Target
            {
                float there = There(i), left = Left(i), t = _RipTime.x;
                clip(min(there, left));
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), shine = Lin(_Shine.rgb);
                half away = 1 - saturate(dot(n, view)), rim = away * away * sqrt(away), surge = saturate(_Show.z * 1.5 - 1.5);
                half3 base = Pick(i.color.rgb), pale = shine * 0.6 + 0.4;

                // Light from above, its own colour in the shade, and a hard light from behind that draws its outline.
                half key = saturate(dot(n, KEY) * 0.72 + 0.28), behind = saturate(dot(n, BACK));
                half3 c = base * (key * 1.55 * half3(1.06, 1, 0.92) + (shine * 0.7 + 0.3) * (0.16 + 0.12 * saturate(-n.y)));
                c += (base * 0.6 + shine * 0.25) * (behind * behind * 0.7);
                half3 h = normalize(KEY + view);
                c += pale * (pow(saturate(dot(n, h)), 26) * 0.34 * key);
                c += shine * (rim * (0.45 + 0.6 * saturate(n.y + 0.4)));

                // Veins of light run up through it, brighter when it uses its power.
                float2 a = i.local.yw * 5.5 + i.local.z * 1.7, b = i.local.zw * 5.5 - i.local.y * 1.3;
                float vein = 1 - abs(lerp(Noise(a), Noise(b + 11), 0.5 + 0.5 * sin(i.local.z * 4)) * 2 - 1);
                half run = pow(0.5 + 0.5 * sin(i.local.x * 9 - t * 3.1 + Noise(i.local.yz * 3) * 5), 3);
                c += shine * (smoothstep(0.90, 0.995, vein) * (0.03 + 0.30 * run + 1.2 * surge));

                // What glows by itself, and what burns.
                c = lerp(c, base * 1.5 + shine * (1.1 + 0.5 * sin(t * 5 + i.local.x * 8)), i.color.a);
                half edge = smoothstep(0.42, 0.0, left) * step(0.02, i.burn);
                c = lerp(c, c * 0.6 + base * 0.45 + shine * 0.40, i.burn * 0.8) + pale * shine * (edge * 1.6);

                c *= _Show.z;
                half hot = smoothstep(0.16, 0.0, there) * step(_Show.x, 0.999);
                c += (shine + 0.4) * hot * 3;
                // Its feet are only half here.
                half3 foot = shine * 0.8; half low = smoothstep(0.24, 0.0, i.local.x);
                c = lerp(c, foot * _Show.z, low * 0.45);
                half solid = _Show.y * (1 - 0.35 * low) * (1 - 0.35 * edge);
                return Out(c, saturate(solid + rim * 0.25 * _Show.y + i.color.a * 0.3 * _Show.y + hot));
            }
            ENDCG
        }
    }
    Fallback Off
}
