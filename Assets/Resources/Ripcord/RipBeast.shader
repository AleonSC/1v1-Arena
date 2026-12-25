// A beast: a thing of light, but one you can make out. How it moves is baked into its texture coordinates (see Art/Ripcord/beasts.py):
// two poses either side of the one it stands in, and a phase that makes the movement run along it.
Shader "Arena/Ripcord Beast"
{
    Properties
    {
        _Shine ("What it glows with", Color) = (1, 1, 1, 1)
        _Move ("Where in its movement it is, how far that goes, its size", Vector) = (0, 1, 1, 0)
        _Show ("How much of it is there, how solid, how bright", Vector) = (1, 1, 1, 0)
    }
    CGINCLUDE
    #include "Rip.cginc"

    half4 _Shine;
    float4 _Move, _Show;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float2 uv2 : TEXCOORD2; float2 uv3 : TEXCOORD3; };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float3 local : TEXCOORD2; half4 color : COLOR; };

    v2f vert(appdata v)
    {
        v2f o;
        float s = sin(_Move.x - v.uv0.x) * _Move.y;
        // The mesh is mirrored on its way into Unity; these numbers aren't. And they are in metres, however the file was scaled.
        float3 to = float3(-v.uv1.x, v.uv1.y, v.uv2.x) * s + float3(-v.uv2.y, v.uv3.x, v.uv3.y) * (s * s);
        float size = length(float3(unity_ObjectToWorld[0][0], unity_ObjectToWorld[1][0], unity_ObjectToWorld[2][0]));
        o.world = mul(unity_ObjectToWorld, v.vertex).xyz + mul((float3x3)unity_ObjectToWorld, to) * (_Move.z / max(size, 1e-5));
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.local = float3(v.uv0.y, v.vertex.xy / max(1e-5, _Move.z / size));
        o.color = v.color;
        return o;
    }

    // Below 0: not there yet. It comes out of the blade from the feet up.
    float There(v2f i)
    {
        float rough = Noise(i.local.yz * 7 + 3) * 0.6 + Noise(i.local.yz * 17 + i.local.x * 9) * 0.4;
        return _Show.x * 1.35 - i.local.x - rough * 0.3;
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
            half4 none(v2f i) : SV_Target { clip(There(i)); return 0; }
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

            half4 frag(v2f i) : SV_Target
            {
                float there = There(i);
                clip(there);
                half3 n = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world), shine = Lin(_Shine.rgb);
                half away = 1 - saturate(dot(n, view)), rim = away * away;
                half3 base = Pick(i.color.rgb);
                half light = 0.42 + 0.58 * saturate(dot(n, KEY) * 0.6 + 0.4);
                // Light runs up through it.
                half run = pow(0.5 + 0.5 * sin(i.local.x * 13 - _RipTime.x * 3.4 + Noise(i.local.yz * 4 + _RipTime.x * 0.5) * 5), 6);
                half3 c = base * light * 1.05 + shine * (rim * 1.7 + 0.07 + run * 0.28);
                c = lerp(c, base * 1.2 + shine * 1.6, i.color.a); // its eyes
                c *= _Show.z;
                half hot = smoothstep(0.16, 0.0, there) * step(_Show.x, 0.999);
                c += (shine + 0.4) * hot * 3;
                half a = saturate(_Show.y * (0.66 + 0.34 * rim + run * 0.12) + hot);
                return Out(c, a);
            }
            ENDCG
        }
    }
    Fallback Off
}
