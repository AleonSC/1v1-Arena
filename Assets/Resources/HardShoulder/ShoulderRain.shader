// Rain round the camera: the same few thousand drops, always wrapped into a box round it. _Fall: how they move against the truck.
Shader "Arena/Shoulder Rain"
{
    Properties { _Fall ("Metres a second", Vector) = (0, -9, -20, 0) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" }
        Cull Off ZWrite Off Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Shoulder.cginc"
            float4 _Fall;
            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 glow : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                float3 box = float3(18.0, 11.0, 26.0), eye = _WorldSpaceCameraPos, p = v.vertex.xyz * box + _Fall.xyz * _ShNow.x;
                p = frac((p - eye) / box + 0.5) * box - box * 0.5 + eye + float3(0.0, 0.0, 4.0);
                float3 way = normalize(_Fall.xyz), to = p - eye, side = normalize(cross(way, to) + 0.0001);
                float far = length(to), wide = 0.0032 + far * 0.00055, long_ = 0.022 * length(_Fall.xyz);
                p += side * (v.uv.x - 0.5) * wide * 2.0 + way * (v.uv.y - 0.5) * long_;
                // none under a roof
                bool dry = abs(p.x) < 1.15 && p.y < 3.4 && p.z > -0.75 && p.z < 1.95 || abs(p.x) < 1.3 && p.y < 4.0 && p.z > -13.6 && p.z < -1.5;
                o.pos = dry ? float4(0.0, 0.0, 2.0, 1.0) : mul(UNITY_MATRIX_VP, float4(p, 1.0));
                o.uv = v.uv.xy;
                o.glow = (tex2Dlod(_ShWall, float4((p.z + 10.0 + _ShNow.y) / 144.0, to.x < 0.0 ? 0.2 : 0.7, 0.0, 5.0)).rgb * 0.55 + float3(0.055, 0.05, 0.05)) * smoothstep(0.3, 1.5, far) * smoothstep(16.0, 8.0, far) * 0.5;
                return o;
            }
            float4 frag(v2f i) : SV_Target { float a = saturate(1.0 - abs(i.uv.x - 0.5) * 2.0) * smoothstep(0.0, 0.3, i.uv.y) * smoothstep(1.0, 0.7, i.uv.y); return Out(i.glow * a, 0.0); }
            ENDCG
        }
    }
}
