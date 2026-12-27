// Smoke in soft balls, one sheet each that turns to the camera: its corners are all at the middle, and how far they go out is in
// the normal. Lit by the moon and by whatever lamp is near. Painted in twenty-eight dots across and six shades of thickness.
Shader "Moonshadow/Smoke"
{
    Properties { _Color ("Colour and thickness", Vector) = (1, 1, 1, 1) }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+30" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Moon.cginc"

            float4 _Color;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; float3 world : TEXCOORD1; float4 screen : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                float2 out0 = (v.uv * 2.0 - 1.0) * v.normal.x;
                o.world = v.vertex.xyz + UNITY_MATRIX_V[0].xyz * out0.x + UNITY_MATRIX_V[1].xyz * out0.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.screen = ComputeScreenPos(o.pos);
                o.uv = v.uv;
                o.color = v.color; // rg: which one it is, b: how it's turned, a: how thick
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 q = (floor(i.uv * 28.0) + 0.5) / 14.0 - 1.0;
                float r = length(q), s, c;
                sincos(i.color.b * 6.28 + _MoonWay.w * (i.color.r - 0.5) * 0.5, s, c);
                float2 t = float2(q.x * c - q.y * s, q.x * s + q.y * c) * 1.7 + i.color.rg * 40.0;
                float puff = MoonFbm(t);
                float a = smoothstep(1.0, 0.35, r + (puff - 0.5) * 0.75);
                a = floor(a * 6.0 + 0.5) / 6.0 * i.color.a * _Color.a;
                // Thinner where a sheet runs into the ground or a wall, or it would end there in a line
                a *= saturate((LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.screen.xy / i.screen.w)) - i.screen.w) * 2.0);
                clip(a - 0.004);
                float3 n = normalize(float3(q * 0.9, 0.0).x * UNITY_MATRIX_V[0].xyz + q.y * 0.9 * UNITY_MATRIX_V[1].xyz + sqrt(saturate(1.0 - r * r)) * UNITY_MATRIX_V[2].xyz + float3(0.0, 0.001, 0.0));
                int room = MoonRoom(i.world);
                float3 light = MoonShineColor * (room >= 0 ? 0.03 : 0.26) * (0.45 + 0.55 * dot(n, _MoonWay.xyz)) + (room >= 0 ? MoonLampColor * _MoonRoomLo[room].w : float3(0.024, 0.036, 0.062));
                for (int k = 0; k < MOON_LAMPS; k++)
                {
                    float4 lamp = _MoonLampAt[k];
                    float3 d = lamp.xyz - i.world;
                    float d2 = dot(d, d);
                    if (lamp.w <= 0.0 || (int)_MoonLampIn[k].x != room || d2 > 60.0) continue;
                    d2 = sqrt(d2);
                    light += MoonLampColor * (lamp.w * MoonFall(d2, _MoonLampIn[k].y) * (0.6 + 0.4 * dot(n, d / d2)) * 0.6);
                }
                return MoonEnd(light * _Color.rgb * (0.65 + 0.6 * puff), i.world, a);
            }
            ENDCG
        }
    }
}
