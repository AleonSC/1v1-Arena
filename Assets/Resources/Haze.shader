// See-through glow, light beams, smoke, mist and flames for the sculpted models (see Model.cs). Unlit and soft: it
// thins out where it meets something solid, so nothing shows a hard edge.
Shader "Arena/Haze"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Fx ("extra brightness, -, -, seed", Vector) = (0, 0, 0, 0)
        _Mode ("0 beam, 1 glow, 2 smoke, 3 mist, 4 flame, 5 burst", Float) = 0
        _Add ("0 = covers what's behind, 1 = adds light", Range(0, 1)) = 1
        _Boost ("Brightness", Float) = 1
        _Soft ("Fades over this many metres in front of solid things", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "DisableBatching" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _GritTex;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _Mode, _Add, _Boost, _Soft;

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _Color)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Fx)
            UNITY_INSTANCING_BUFFER_END(Props)

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                float4 screen : TEXCOORD3;
                half4 color : COLOR;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                float3 world = mul(unity_ObjectToWorld, v.vertex).xyz;
                if (_Mode > 0.5 && (_Mode < 2.5 || _Mode > 3.5)) // cards: turn to face the camera
                {
                    float3 centre = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                    float width = length(mul((float3x3)unity_ObjectToWorld, float3(1, 0, 0))), height = length(mul((float3x3)unity_ObjectToWorld, float3(0, 1, 0)));
                    float3 away = normalize(centre - _WorldSpaceCameraPos);
                    float3 up = _Mode > 3.5 && _Mode < 4.5 ? float3(0, 1, 0) : normalize(UNITY_MATRIX_V[1].xyz); // flames stay upright
                    float3 right = normalize(cross(up, away));
                    up = _Mode > 3.5 && _Mode < 4.5 ? up : cross(away, right);
                    float turn = _Mode > 3.5 && _Mode < 4.5 ? 0 : UNITY_ACCESS_INSTANCED_PROP(Props, _Fx).w * 6.2832, s, c;
                    sincos(turn, s, c);
                    float2 at = float2(v.vertex.x * c - v.vertex.y * s, v.vertex.x * s + v.vertex.y * c);
                    world = centre + right * at.x * width + up * at.y * height;
                }
                o.world = world;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                o.screen = ComputeScreenPos(o.pos);
                o.screen.z = -mul(UNITY_MATRIX_V, float4(world, 1)).z;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tint = UNITY_ACCESS_INSTANCED_PROP(Props, _Color);
                float4 fx = UNITY_ACCESS_INSTANCED_PROP(Props, _Fx);
                float seed = fx.w;
                float2 c = i.uv * 2 - 1;
                half3 col = tint.rgb * _Boost * (1 + 3 * fx.x);
                half a = tint.a * i.color.a;
                half inside = saturate(1 - dot(c, c));

                if (_Mode < 0.5) // beam: thick through the middle, dust drifting in it
                {
                    half facing = abs(dot(normalize(i.normal), normalize(_WorldSpaceCameraPos - i.world)));
                    half dust = tex2D(_GritTex, i.world.xz * 0.12 + float2(i.world.y * 0.1, _Time.x * 0.6)).g;
                    a *= facing * facing * (0.35 + 1.3 * dust);
                    #ifndef UNITY_COLORSPACE_GAMMA
                    a *= 0.3; // faint light on black shows up much more in linear colour
                    #endif
                }
                else if (_Mode < 1.5) a *= inside * inside * inside;                                 // glow
                else if (_Mode < 2.5)                                                                 // smoke
                {
                    half n = tex2D(_GritTex, i.uv * 0.45 + seed * 7.0 + _Time.x * 0.15).g;
                    a *= smoothstep(0, 0.9, inside * (0.35 + 1.5 * n) - 0.25 * (1 - inside));
                    col *= 0.7 + 0.6 * n;
                }
                else if (_Mode < 3.5)                                                                 // mist
                {
                    half n = tex2D(_GritTex, i.world.xz * 0.045 + _Time.x * float2(0.14, 0.09)).g;
                    half m = tex2D(_GritTex, i.world.xz * 0.11 - _Time.x * float2(0.2, 0.05)).g;
                    a *= inside * smoothstep(0.28, 0.85, n * 0.65 + m * 0.4);
                    a *= saturate((i.screen.z - 0.8) * 0.4); // not right in your face
                }
                else if (_Mode < 4.5)                                                                 // flame
                {
                    float2 q = float2(c.x, i.uv.y);
                    half n = tex2D(_GritTex, float2(q.x * 0.22 + seed, q.y * 0.28 - _Time.y * 0.75)).g;
                    half m = tex2D(_GritTex, float2(q.x * 0.5 - seed, q.y * 0.5 - _Time.y * 1.3)).r;
                    half body = (1 - abs(q.x) * (0.95 + q.y)) * (1 - q.y) * saturate(q.y * 9);
                    half heat = saturate(body * 1.7 + (n - 0.5) * 1.5 * q.y + (m - 0.5) * 0.7 - 0.12);
                    col *= lerp(half3(0.9, 0.16, 0.02), half3(1.1, 0.75, 0.28), heat * heat) * (0.6 + heat);
                    a *= smoothstep(0.02, 0.3, heat);
                }
                else                                                                                  // burst: a spiky muzzle flash
                {
                    half angle = atan2(c.y, c.x);
                    half r = length(c);
                    half spikes = 0.42 + 0.4 * pow(abs(cos(angle * 2.5 + seed * 9)), 5) + 0.18 * cos(angle * 7 + seed * 31);
                    half flare = saturate(1 - r / max(spikes, 0.1));
                    col *= lerp(half3(1, 0.42, 0.1), half3(1, 0.95, 0.8), saturate(flare * 1.8));
                    a *= saturate(flare * 2.2);
                }

                float behind = LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(float4(i.screen.xy, 0, i.screen.w))));
                a *= saturate((behind - i.screen.z) / max(_Soft, 0.001));
                a = saturate(a);

                // Premultiplied, so one blend mode does both smoke (covers) and light (adds).
                half4 o = half4(col * a, a * (1 - _Add));
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                UNITY_CALC_FOG_FACTOR(i.fogCoord.x);
                half clear = saturate(unityFogFactor);
                o.rgb = lerp(unity_FogColor.rgb * o.a, o.rgb, lerp(clear, sqrt(clear), _Add)); // lights carry further through fog
                #endif
                return o;
            }
            ENDCG
        }
    }
    Fallback Off
}
