// What one can see through: window panes, Mission Control's stamps, and the dust that floats about in there.
Shader "Arena/EndsGlow"
{
    Properties
    {
        _Kind ("0 glass, 1 a stamp, 2 dust", Float) = 0
        _Run ("Dust: how it draws out into lines, and how much of it is seen", Vector) = (0, 0, 0, 1)
        _How ("A stamp: 1 right or -1 wrong, how far it has come down. Dust: where the air has taken it", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Ends.cginc"

            float4 _How, _Run;
            float _Kind;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; half3 normal : TEXCOORD2; half4 color : COLOR; };

            v2f vert (appdata_full v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.uv = v.texcoord.xy;
                o.color = 1;
                if (_Kind > 1.5)
                {
                    // Each speck has a place in a box that repeats all round the camera. Its corner is in the normal.
                    const float box = 5;
                    float3 at = v.vertex.xyz * box + _How.xyz * (0.6 + 0.8 * v.color.a) + sin(_How.w * (0.2 + 0.3 * v.color.rgb) + v.color.gbr * 40) * 0.12;
                    at = _WorldSpaceCameraPos + (frac((at - _WorldSpaceCameraPos) / box + 0.5) - 0.5) * box;
                    float far = length(at - _WorldSpaceCameraPos), size = 0.0022 + 0.0035 * v.color.r;
                    size = max(size, far * 0.0011); // never thinner than about a pixel, but fainter
                    float3 right = UNITY_MATRIX_V[0].xyz, up = UNITY_MATRIX_V[1].xyz;
                    float3 run = _Run.xyz; // it draws out into a line when the engines fire
                    at += (right * v.normal.x + up * v.normal.y) * size + run * v.normal.y;
                    o.world = at;
                    o.uv = v.normal.xy;
                    o.color.rgb = AirLight(at, half3(0, 0, 0)) * 0.9;
                    o.color.a = _Run.w * saturate((far - 0.25) * 3) * saturate((2.5 - far) * 1.2) * (0.35 + 0.65 * v.color.g);
                    o.pos = mul(UNITY_MATRIX_VP, float4(at, 1));
                    return o;
                }
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float Line(float2 p, float2 a, float2 b) { float2 d = b - a; return length(p - a - d * saturate(dot(p - a, d) / dot(d, d))); }

            half4 frag (v2f i) : SV_Target
            {
                if (_Kind > 1.5) return Out(i.color.rgb, i.color.a * saturate(1 - dot(i.uv, i.uv)));
                if (_Kind < 0.5)
                {
                    half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                    half away = 1 - abs(dot(n, view));
                    half3 seen = Around(reflect(-view, dot(n, view) < 0 ? -n : n), 2.5);
                    half a = 0.05 + 0.6 * away * away * away * away;
                    return Out(seen * 0.8, a);
                }
                float2 p = i.uv * 2 - 1;
                float r = length(p), w = max(fwidth(r), 0.004);
                half ring = smoothstep(0.96, 0.96 - w, r), rim = smoothstep(0.80 - w, 0.80, r);
                float d = _How.x > 0 ? min(Line(p, float2(-0.40, 0.02), float2(-0.10, -0.32)), Line(p, float2(-0.10, -0.32), float2(0.44, 0.38)))
                                     : min(Line(p, float2(-0.34, -0.34), float2(0.34, 0.34)), Line(p, float2(-0.34, 0.34), float2(0.34, -0.34)));
                half sign = smoothstep(0.125, 0.125 - w, d);
                half3 good = _How.x > 0 ? half3(0.04, 0.52, 0.20) : half3(0.78, 0.06, 0.05);
                return Out(lerp(good * 1.25, half3(1, 1, 1), max(sign, rim * 0.85)), ring * _How.y * 0.95);
            }
            ENDCG
        }
    }
}
