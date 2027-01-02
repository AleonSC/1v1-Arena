// Everything far away, on the inside of a big ball that goes along with the camera: the sky, and the ground with all its fields. The
// ground is a picture (Ground.jpg, see Art/GoldenParachute/ground.py) laid out over and over, 2.4 km at a time. It's worked out for each spot
// on screen where that looks at the ground, so there's no mesh, no edge, and nothing flickers however far down it is.
Shader "Arena/Chute Sky"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Ground", 2D) = "gray" {}
        [NoScaleOffset] _Near ("Grass from nearby, round mid grey", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Chute.cginc"

            sampler2D _MainTex, _Near;
            float4 _Shade; // Where the divers' own shadows are on the ground: x, z, how dark, how wide

            struct v2f { float4 pos : SV_POSITION; float3 way : TEXCOORD0; };

            v2f vert(float4 vertex : POSITION)
            {
                v2f o;
                float3 p = mul((float3x3)unity_ObjectToWorld, vertex.xyz);
                o.way = p;
                o.pos = mul(UNITY_MATRIX_VP, float4(p + _WorldSpaceCameraPos, 1));
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 way = normalize(i.way), eye = _WorldSpaceCameraPos;
                // How much ground one dot on screen covers: told apart from the ways, not from the places, which jump at the edge of it all.
                float down = max(-way.y, 0.004), high = max(eye.y, 0.5), far = high / down;
                float2 right = ddx(way.xz / down) * high / TILE, up = ddy(way.xz / down) * high / TILE;
                half3 c = Day(way);
                float close = saturate(dot(way, SUN));
                if (way.y > 0)
                {
                    float2 p = way.xz / (way.y + 0.14) + _Time.y * 0.002;
                    float w = Heaps(float2(p.x * 1.0 + p.y * 0.5, p.y * 3.0) + Heaps(p * 2.1) * 0.9);
                    c = lerp(c, half3(0.96, 0.98, 1.0), smoothstep(0.50, 0.95, w) * 0.40 * smoothstep(0.05, 0.4, way.y));
                    c += SUNLIGHT * (smoothstep(0.99950, 0.99972, close) * 6 + pow(close, 1200) * 1.2);
                    return Out(c, 1);
                }

                float2 at = eye.xz + way.xz * far;
                half3 ground = tex2D(_MainTex, at / TILE, right, up).rgb;
                half grass = saturate((ground.g - ground.b) * 4);
                ground = Lin(ground);
                // From nearby there is more to see in it.
                float near = 1 - smoothstep(120, 520, far);
                if (near > 0)
                {
                    float k = TILE / 9.0;
                    half3 d = tex2D(_Near, at / 9.0, right * k, up * k).rgb * 0.6 + tex2D(_Near, at.yx / 37.0 + 0.3, right.yx * TILE / 37.0, up.yx * TILE / 37.0).rgb * 0.4;
                    ground *= lerp(1, d * 2.0, near * (0.35 + 0.65 * grass));
                }
                // The clouds' shadows, drifting: that hides that it's the same picture over and over.
                float2 q = at / 520.0 + _Time.y * 0.004;
                half shade = smoothstep(0.46, 0.66, Heaps(q + Heaps(q * 0.7 + 3.1)));
                half broad = Noise(at / 1700.0 + 11.3);
                ground *= lerp(half3(0.90, 0.95, 0.86), half3(1.12, 1.06, 0.96), broad);
                half dot_ = _Shade.z * (1 - smoothstep(_Shade.w * 0.4, _Shade.w, distance(at, _Shade.xy)));
                half3 lit = SUNLIGHT * 0.80 * lerp(1, 0.32, max(shade, dot_)) + half3(0.20, 0.27, 0.36);
                c = lerp(ground * lit, Day(normalize(float3(way.x, 0.015, way.z))), max(Thick(far, 0, high), smoothstep(0.045, 0.006, down)));
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
