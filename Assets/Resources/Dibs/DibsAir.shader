// What one can see through in Shotgun. _Kind: 0 light (fire, sparks, rings on the ground), 1 a searchlight's beam, 2 rain, 3 glass, 4 smoke, 5 a glow with no edge
Shader "Arena/Dibs Air"
{
    Properties { _Own ("Colour, and how much of it", Vector) = (1, 1, 1, 1) _Kind ("What", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "DisableBatching" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DibsStorm.cginc"
            float4 _Own; float _Kind;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 corner : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; };

            v2f vert(appdata v)
            {
                v2f o;
                o.normal = UnityObjectToWorldNormal(v.normal); o.color = v.color;
                if (_Kind > 1.5 && _Kind < 2.5)
                {
                    // One box of drops that goes along with the camera, and round and round
                    float3 box = float3(26.0, 15.0, 26.0), eye = _WorldSpaceCameraPos, fall = float3(_DibsSky.w * 7.0 - 1.4, -19.0 - 5.0 * v.corner.z, -2.2);
                    float3 mid = eye + _DibsAhead.xyz * 10.0;
                    float3 p = mid + (frac((v.vertex.xyz * box + fall * _DibsSun.w - mid) / box) - 0.5) * box;
                    float3 way = normalize(fall), side = normalize(cross(way, p - eye));
                    float far = length(p - eye);
                    o.color.a = smoothstep(1.5, 5.0, far) * saturate(1.0 - far / 21.0);
                    if (p.z < 0.6 && (_DibsSky.z < 0.5 || abs(p.x) < 10.5 && p.y < 4.2)) o.color.a = 0.0; // not in the shop, nor over it as long as one looks in from above
                    p += way * v.corner.y * (0.62 + 0.4 * v.corner.z) + side * v.corner.x * (0.0016 + 0.00062 * far);
                    o.world = p;
                }
                else if (_Kind > 4.5)
                {
                    // Turned to the camera, whatever way it stands
                    float3 mid = mul(unity_ObjectToWorld, float4(0.0, 0.0, 0.0, 1.0)).xyz, to = normalize(_WorldSpaceCameraPos - mid), right = normalize(cross(float3(0.0, 1.0, 0.0), to)), up = cross(to, right); float big = length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0)));
                    o.color = float4(v.vertex.x, v.vertex.z, 0.0, 1.0);
                    o.world = mid + (right * v.vertex.x + up * v.vertex.z) * big + to * big * 0.5;
                }
                else o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                if (_Kind > 0.5 && _Kind < 1.5) o.color.a = 1.0 - v.vertex.y;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float3 look = normalize(i.world - _WorldSpaceCameraPos), n = normalize(i.normal);
                float3 c = Linear(i.color.rgb) * Linear(_Own.rgb) * _Own.a;
                if (_Kind < 0.5) return Out(c * 1.5, 0.0);
                if (_Kind < 1.5) return Out(c * i.color.a * i.color.a * (0.25 + 0.75 * pow(abs(dot(n, look)), 1.5)), 0.0);
                if (_Kind < 2.5) return Out((float3(0.075, 0.135, 0.165) + _DibsSky.x * 0.4) * i.color.a * _Own.a * 0.6, 0.0);
                if (_Kind < 3.5) { n *= dot(n, look) > 0.0 ? -1.0 : 1.0; float edge = pow(1.0 - saturate(-dot(look, n)), 4.0); return Out(Storm(reflect(look, n), 1.0) * (0.10 + 0.8 * edge) + c * 0.012, 0.10 + 0.3 * edge); }
                if (_Kind > 4.5) { float r = saturate(1.0 - length(i.color.xy)); return Out(Linear(_Own.rgb) * _Own.a * (r * r * 0.35 + 5.0 * r * r * r * r * r), 0.0); }
                float a = saturate(-dot(n, look)); a = _Own.a * a * sqrt(a);
                float3 s = Linear(_Own.rgb) * (0.10 + 0.25 * saturate(n.y * 0.5 + 0.5));
                for (int k = 0; k < 12; k++) { float3 d, l = Lamp(k, i.world, d); s += Linear(_Own.rgb) * l * (0.35 + 0.35 * dot(n, d)); } // fires shine through it
                s += Linear(_Own.rgb) * Cold * 0.35 * saturate(dot(n, _DibsSun.xyz) * 0.6 + 0.4);
                return float4(Out(s, 1.0).rgb * a, a);
            }
            ENDCG
        }
    }
}
