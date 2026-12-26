// A ball. Out: dark, with a white band that breathes, so that it can be found. Lit: it burns in the colour of whoever threw it.
Shader "Arena/Neon Ball"
{
    Properties
    {
        _Team ("Whose", Vector) = (1, 1, 1, 1)
        _State ("Lit, band, there, wound up", Vector) = (0, 1, 1, 0)
        _Flip ("Up or down", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            float4 _Team, _State;
            float _Flip;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 own : TEXCOORD2; };
            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
                o.own = v.normal;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world.x, o.world.y * _Flip, o.world.z, 1));
                return o;
            }
            half4 frag(v2f i) : SV_Target
            {
                float3 p = i.world, n = normalize(i.normal), own = normalize(i.own), eye = normalize(float3(_WorldSpaceCameraPos.x, _WorldSpaceCameraPos.y * _Flip, _WorldSpaceCameraPos.z) - p);
                float t = _NeonClock.x;
                clip(_State.z - Hash(floor(own.xy * 9) + floor(own.z * 9) * 3.3) * 0.999);
                half face = saturate(dot(n, eye)), near = 1 - face;
                half3 team = Pick(_Team.rgb);
                // Two halves of a shell, with a groove round the middle and a ring at either pole
                float soft = fwidth(own.y) + 1e-4;
                half band = saturate((0.085 - abs(own.y)) / soft + 0.5), pole = saturate((0.030 - abs(length(own.xz) - 0.42)) / soft + 0.5), seam = saturate((0.02 - abs(abs(own.y) - 0.13)) / soft + 0.5);
                half marks = max(band, pole);
                half3 c = half3(0.020, 0.022, 0.026) * (0.4 + n.y * 0.6 + 0.6) * (1 - 0.8 * seam) + Glance(p, reflect(-eye, n)) * (0.08 + 0.7 * near * near * near) * 0.8;
                c += Lamps(p, n) * 0.03;
                c += lerp(half3(0.85, 0.97, 1), team, _State.x) * marks * _State.y * 2.0;
                c += team * _State.w * (0.35 + 1.4 * near);
                // On fire: white in the middle, the colour at the rim
                half3 hot = lerp(team * 2.6, half3(4.2, 4.1, 3.9), smoothstep(0.25, 0.95, face) * 0.75 + marks * 0.25);
                c = lerp(c, hot, _State.x);
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
