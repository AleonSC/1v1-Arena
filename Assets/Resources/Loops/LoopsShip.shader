// The painted ship: its light was worked out in Blender, here it is put on in steps and strokes.
Shader "Arena/LoopsShip"
{
    Properties
    {
        _Signs ("Signs", 2D) = "white" {}
        _Light ("Light", 2D) = "grey" {}
        _Own ("No light of its own on Light.png", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Shine ("Shine", Float) = 0
        _Lamps ("Lamps", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Loops.cginc"

            sampler2D _Signs, _Light;
            float _Own, _Shine, _Lamps;
            float4 _Tint;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 uv1 : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 uv : TEXCOORD0; float3 at : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; };

            v2f vert (appdata v)
            {
                v2f o;
                o.at = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.at, 1));
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.uv = float4(v.uv, v.uv1);
                o.color = v.color;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.normal), see = _WorldSpaceCameraPos - i.at;
                float far = length(see), front = dot(n, see / far);
                float2 on = Along(i.at, n);
                float3 big = tex2D(_LoopsBrush, on * 0.21).rgb, small = tex2D(_LoopsBrush, on.yx * 0.63 + 0.37).rgb;
                float brush = lerp(small.r, big.r, 0.65);
                float3 colour = Linear(i.color.rgb * _Tint.rgb * tex2D(_Signs, i.uv.xy).rgb);

                float3 round, key, rim; Zone(i.at.z, round, key, rim);
                float3 baked = tex2D(_Light, i.uv.zw + (small.rb - 0.5) * 0.0011).rgb;
                float3 light = lerp(baked * baked * 5.0, round * (1.15 + 0.35 * n.y) + key * 0.8 * saturate(dot(n, normalize(float3(-0.2, 0.75, -0.6)))), _Own);
                float red = smoothstep(33.5, 36.5, i.at.z) * (1.0 - smoothstep(44.0, 46.5, i.at.z));
                light.r *= 1.0 + 0.55 * red * _LoopsClock.z;
                light *= lerp(1.0, _Lamps, 0.8);
                light = lerp(light, Steps(light, brush, 0.85), 0.82) + float3(0.012, 0.010, 0.026);

                // A coat of paint isn't even
                colour *= 1.0 + (brush - 0.5) * 0.26 + (big.b - 0.5) * 0.24;
                colour = lerp(colour, colour.brg * 0.5 + colour * 0.5, (big.b - 0.5) * 0.16);
                float shines = saturate(1.0 - i.color.a * 4.0);
                float3 c = Paint(colour * light * 1.25);
                c = lerp(c, i.color.rgb * _Tint.rgb * (0.94 + 0.12 * brush) * lerp(0.35, 1.0, _Lamps), shines) + _Shine * i.color.rgb * _Tint.rgb;

                // Round things have no edges, so their rim is inked
                float soft = saturate(1.0 - abs(i.color.a - 0.5) * 8.0), edge = fwidth(front) + 1e-4;
                c = lerp(c, INK, soft * (1.0 - smoothstep(0.9, 1.9, front / edge)) * saturate(1.3 - far * 0.045));

                // Far off it all gets a little closer to the colour of the air there
                c = lerp(c, Paint(round * 0.55 + rim * 0.10), saturate((far - 9.0) * 0.0085) * (1.0 - shines));
                return float4(c, 1);
            }
            ENDCG
        }
    }
}
