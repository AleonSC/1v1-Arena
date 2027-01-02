// A god of Big Crunch: a body full of nebula and stars. It bends here: each corner hangs on up to four of twelve bones (CrunchGod.cs).
// COLOR: the colour of what isn't skin, and how much of it is that. TEXCOORD0: how open it lies, how much it glows.
// TEXCOORD1: its bones. TEXCOORD2: how much each of them pulls.
Shader "Arena/Crunch/God"
{
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Back
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "Crunch.cginc"

            float4 _Bones[36]; // three rows each
            float4 _Team;
            float _Fade;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 own : TEXCOORD0; float4 bones : TEXCOORD1; float4 pulls : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 body : TEXCOORD2; float4 color : TEXCOORD3; float2 own : TEXCOORD4; };

            v2f vert(appdata v)
            {
                v2f o;
                float4 x = 0.0, y = 0.0, z = 0.0;
                for (int k = 0; k < 4; k++) { int b = (int)(v.bones[k] + 0.5) * 3; x += _Bones[b] * v.pulls[k]; y += _Bones[b + 1] * v.pulls[k]; z += _Bones[b + 2] * v.pulls[k]; }
                float4 p = float4(v.vertex.xyz, 1.0);
                o.world = float3(dot(x, p), dot(y, p), dot(z, p));
                o.normal = float3(dot(x.xyz, v.normal), dot(y.xyz, v.normal), dot(z.xyz, v.normal));
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.body = float3(v.vertex.xy, -v.vertex.z);
                o.color = v.color;
                o.own = v.own.xy;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                if (_Fade > 0.0) clip(Clouds3(i.world * 0.9) - _Fade * 0.95); // they come apart
                float3 v = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal), team = _Team.rgb;
                float f = pow(1.0 - max(0.0, dot(n, v)), 2.2), w = Clouds3(i.body * 2.1 + float3(0.0, -_Clock * 0.12, _Clock * 0.05)), w2 = Clouds3(i.body * 4.7 + w * 3.0);
                float3 deep = team.r > team.b ? float3(0.20, 0.03, 0.17) : float3(0.05, 0.05, 0.30);
                float3 c = lerp(deep, team * float3(1.35, 1.1, 1.25), smoothstep(0.40, 0.62, w) * 0.85);
                c += lerp(team, 1.0, 0.6) * pow(max(0.0, w2 - 0.42) * 2.4, 2.0) * 0.9;
                float l = max(0.0, dot(n, normalize(float3(-0.4, 0.8, -0.5))));
                c *= 0.6 + 1.15 * l;
                c *= 0.45 + 0.55 * i.own.x;
                c += lerp(team, 1.0, 0.55) * f * 1.25;
                float3 g = i.body * 13.0;
                float h = Hash3(floor(g));
                c += step(0.88, h) * smoothstep(0.30, 0.0, length(frac(g) - 0.5)) * 2.4 * (0.6 + 0.4 * sin(_Clock * 3.0 + h * 50.0));
                c += team * max(0.0, -n.y) * 0.45; // what their galaxy throws up at them
                return float4(lerp(c, i.color.rgb * (0.35 + l), i.color.a) + i.color.rgb * i.own.y, 1.0);
            }
            ENDCG
        }
    }
}
