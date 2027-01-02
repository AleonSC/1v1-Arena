// The four walls and the ceiling, and all of them once more below the floor. Glass that you see by its edges, where a ball is near
// and where one has just hit it.
Shader "Arena/Neon Glass"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = v.normal;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, n = i.normal, eye = _WorldSpaceCameraPos - p;
                float far = length(eye), t = _NeonClock.x;
                eye /= far;
                float face = dot(n, eye);
                half within = smoothstep(-0.02, 0.05, face); // from outside there is less of it: it would only be in the way
                p.y = abs(p.y);                              // below the floor it is the same upside down
                half3 side = Side(p.z);
                float pixel = far * 0.0011 / max(abs(face), 0.1);

                // Honeycomb, half a metre wide, along whichever wall this is
                float3 across = abs(n.x) > 0.5 ? float3(0, 0, 1) : float3(1, 0, 0), up = abs(n.y) > 0.5 ? float3(0, 0, 1) : float3(0, 1, 0);
                const float size = 0.62;
                float2 q = float2(dot(p, across), dot(p, up)) / size;
                float4 comb = Comb(q);
                float rim = Rim(comb.xy) * size;
                float3 cell = p + (across * -comb.x + up * -comb.y) * size;
                half edge = Thin(rim, 0.010, pixel) + exp(-rim * 34) * 0.22;
                float seed = Hash(comb.zw * 3.7 + dot(n, float3(5, 11, 17)));

                // Which it shows by itself: hardly at all, more towards the floor and the corners
                float3 off = COURT - float3(abs(p.x), abs(p.y - COURT.y * 0.5) + COURT.y * 0.5, abs(p.z));
                off += abs(n) * 100;
                float corner = min(off.x, min(off.y, off.z));
                half low = exp(-p.y * 0.8), rest = 0.030 + 0.10 * low + 0.10 * exp(-corner * 1.7);
                half blink = pow(saturate(sin(t * (0.5 + seed) + seed * 50)), 12) * 0.05;
                half3 c = side * (edge * rest + blink * smoothstep(0.02, 0.06, rim)) * (1 + 1.1 * _NeonClock.w * (0.5 + 0.5 * sin(t * 9 - p.y * 2)));

                // What a ball lights up as it passes
                half3 lamp = 0;
                for (int k = 0; k < BALLS; k++)
                {
                    float3 to = _NeonBalls[k].xyz - p;
                    lamp += Pick(_NeonBallColor[k].rgb) * _NeonBalls[k].w * exp(-dot(to, to) * 0.55);
                }
                c += lamp * (edge * 0.55 + 0.03);
                c += Waves(p, cell, edge) * lerp(0.55, 1, within);

                // The frame
                half frame = Thin(corner, 0.030, pixel) * 2.6 + exp(-corner * 12) * 0.30 + exp(-corner * 2.6) * 0.035;
                float beat = frac(p.z * 0.125 * sign(p.z) - t * 0.22);
                frame *= 0.8 + 0.5 * exp(-beat * 6);
                frame *= smoothstep(0.7, 3.2, far); // the edges right next to the eye would only be in the way
                c += lerp(side, 1, Thin(corner, 0.012, pixel) * 0.5) * frame;

                c *= lerp(0.16, 1, within) * smoothstep(0.2, 1.5, far);
                half shine = pow(1 - saturate(abs(face)), 4) * 0.10 * within;
                c += side * shine;
                return Out(c, saturate(0.05 + shine) * within);
            }
            ENDCG
        }
    }
    Fallback Off
}
