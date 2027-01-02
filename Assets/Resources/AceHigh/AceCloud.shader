// The clouds you can fly into. AcesClouds.cs builds a mesh of points for each eye, farthest first; here they turn to face it.
// Blender has lit each puff from six sides (Art/AceHigh/clouds.py), and the sun is mixed from those.
//   vertex = the middle.  uv = which corner (-1..1), which puff, how it is turned.  uv1 = size, height in its cloud (0..1), how solid, how tight round the middle
Shader "Arena/Ace Cloud"
{
    Properties
    {
        _MainTex ("Light from the right, left, above; solid", 2D) = "white" {}
        _Under ("Light from below, behind, in front", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ace.cginc"

            sampler2D _MainTex, _Under;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 sun : TEXCOORD1; float3 world : TEXCOORD2; float4 more : TEXCOORD3; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz, to = _WorldSpaceCameraPos - p;
                float far = length(to);
                to /= max(far, 1e-3);
                float3 side = UNITY_MATRIX_V[0].xyz, up = normalize(cross(side, to));
                side = cross(to, up);
                float s = sin(v.uv.w), c = cos(v.uv.w);
                float3 keep = side;
                side = side * c + up * s; up = up * c - keep * s;
                float3 at = p + (side * v.uv.x + up * v.uv.y) * v.more.x + to * min(v.more.x * 0.4, far * 0.3);
                o.world = at;
                o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                float which = v.uv.z;
                float2 corner = v.uv.xy * 0.5 + 0.5;
                o.uv = (corner + float2(fmod(which, 2), 1 - floor(which / 2))) * 0.5;
                o.sun = float3(dot(_AceSun.xyz, side), dot(_AceSun.xyz, up), dot(_AceSun.xyz, to));
                // Thin when it is right in front of the eye, or it would be a sheet of paper
                o.more = float4(v.more.y, v.more.z * smoothstep(0.15, 1.1, far / v.more.x), far, 0);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                half4 a = tex2D(_MainTex, i.uv), b = tex2D(_Under, i.uv);
                a.rgb *= a.rgb; b.rgb *= b.rgb; // they were rooted, for finer steps in the dark
                float3 s = i.sun, k = s * s;
                half lit = k.x * (s.x > 0 ? a.r : a.g) + k.y * (s.y > 0 ? a.b : b.r) + k.z * (s.z > 0 ? b.b : b.g);
                half high = i.more.x;
                half3 c = SUNLIGHT * lit * lerp(1.15, 2.3, high) + lerp(half3(0.24, 0.35, 0.50), half3(0.44, 0.55, 0.70), high) * (0.55 + 0.6 * a.b);
                half solid = saturate(a.a * i.more.y);
                c = Haze(c, i.world);
                half4 o = Out(c, solid);
                return half4(o.rgb * solid, solid);
            }
            ENDCG
        }
    }
    Fallback Off
}
