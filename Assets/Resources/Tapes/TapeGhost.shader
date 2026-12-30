// What is on the tape and not in the yard: whoever ran there before (_Kind 0), the strip of tape they left behind (1), and flat pictures: rings and dust (2).
Shader "Arena/Tape Ghost"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "white" {}
        _Tint ("Colour, a: how much of it is there", Vector) = (1, 0.4, 0.3, 1)
        _Kind ("What it is, where on the tape it is (seconds), how loud, 0", Vector) = (0, 0, 0, 0)
    }
    CGINCLUDE
    #include "Tapes.cginc"
    sampler2D _MainTex;
    float4 _Tint, _Kind;
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; };
    struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };
    v2f vert(appdata v)
    {
        v2f o;
        o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
        if (_Kind.x < 0.5)
        {
            // A slice of them slips to the side now and then
            float slice = floor(o.world.y * 9.0 + _TapeNow.y * 7.0), beat = floor(_TapeNow.y * 14.0);
            float slip = step(0.80, TapeHash(float2(slice, beat))) * (TapeHash(float2(slice * 3.1, beat)) - 0.5);
            float3 side = normalize(cross(float3(0, 1, 0), o.world - _WorldSpaceCameraPos));
            o.world += side * slip * 0.34 * (1.5 - _Tint.a);
        }
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.color = v.color; o.uv = v.uv;
        return o;
    }
    ENDCG
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            Blend One OneMinusSrcAlpha
            ZTest [_Test]
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target
            {
                float dots = Spread(i.pos.xy), row = floor(i.pos.y / max(_TapeNow.x, 1.0));
                if (_Kind.x > 1.5) // a flat picture
                {
                    float4 p = tex2D(_MainTex, i.uv.xy);
                    clip(p.a - 0.5); clip(_Tint.a - dots);
                    return float4(p.rgb * _Tint.rgb * i.color.rgb, 1.0);
                }
                if (_Kind.x > 0.5) // tape. uv: seconds, and which edge
                {
                    float d = i.uv.x - _Kind.y, there = smoothstep(-0.6, 0.1, d) * smoothstep(3.4, 1.8, d);
                    clip(there * _Tint.a - dots * 0.98);
                    float edge = step(0.60, abs(i.uv.y)), shine = step(0.86, sin(i.uv.x * 7.0 - _TapeNow.y * 9.0 + i.uv.y * 1.2));
                    return float4(lerp(lerp(float3(0.16, 0.09, 0.10), float3(0.74, 0.56, 0.52), shine), _Tint.rgb * 1.15, edge), 1.0);
                }
                float4 p = tex2D(_MainTex, i.uv.xy);
                clip(p.a - 0.5); clip(_Tint.a - dots);
                float3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world);
                float rim = 1.0 - abs(dot(n, v)), grey = dot(p.rgb * i.color.rgb, float3(0.35, 0.5, 0.15));
                float3 c = _Tint.rgb * (0.45 + 0.75 * floor(grey * 4.0 + 0.5) / 4.0);
                c = lerp(c, float3(1.0, 1.0, 0.96), step(0.62, rim + (dots - 0.5) * 0.2) * 0.8);
                float a = fmod(row + floor(_TapeNow.y * 12.0), 3.0) < 1.0 ? 0.45 : 0.86;
                return float4(c * a, a);
            }
            ENDCG
        }
    }
}
