// Rain, snow and dust in Apex Rush: a box of specks that goes along with the camera. Surroundings.cs makes the mesh:
//   vertex: where in the box, 0 to 1 each way; uv: corner, a number of its own
Shader "Arena/Apex Weather"
{
    Properties
    {
        _Kind ("0 rain, 1 snow, 2 dust", Float) = 0
        _Size ("Half a speck's width in metres", Float) = 0.01
        _Tint ("Light", Vector) = (1, 1, 1, 1)
        _Fall ("Metres a second", Vector) = (0, -1, 0, 0)
        _Drift ("How fast the camera goes", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _ApexTime, _Kind, _Size;
            float4 _Tint, _Fall, _Drift;

            struct appdata { float4 vertex : POSITION; float4 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                float own = v.uv.z, box = _Kind < 0.5 ? 46.0 : 60.0;
                float3 eye = _WorldSpaceCameraPos, p = v.vertex.xyz * box + _Fall.xyz * _ApexTime;
                if (_Kind > 0.5) p += float3(sin(_ApexTime * 1.3 + own * 500.0), 0.0, cos(_ApexTime * 1.1 + own * 850.0)) * 0.6;
                p = (frac((p - eye) / box) - 0.5) * box;
                float off = length(p), size = max(_Size * (0.6 + 0.8 * frac(own * 17.0)), off * 0.0011);
                // As long as it moves past the camera while the shutter is open.
                float3 way = _Kind < 0.5 ? (_Fall.xyz - _Drift.xyz) * 0.016 : _Kind < 1.5 ? _Fall.xyz * 0.002 - _Drift.xyz * 0.0045 : _Drift.xyz * -0.004;
                float reach = length(way);
                way = reach < size * 2.0 ? normalize(way + float3(0.0, 0.0001, 0.0)) * size * 2.0 : way;
                float3 across = normalize(cross(way, p) + 0.000001);
                p += eye + across * (v.uv.x * 2.0 - 1.0) * size + way * (v.uv.y - 0.5);
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1.0));
                o.uv = float3(v.uv.xy * 2.0 - 1.0, smoothstep(2.5, 6.0, off) * (1.0 - smoothstep(box * 0.3, box * 0.5, off)));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float a = (1.0 - i.uv.x * i.uv.x) * (1.0 - i.uv.y * i.uv.y) * i.uv.z * _Tint.w;
                float3 c = _Tint.rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                #endif
                return float4(c * a, a * 0.25);
            }
            ENDCG
        }
    }
    Fallback Off
}
