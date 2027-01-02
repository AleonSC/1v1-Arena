// Somebody made of a few stiff parts and four rubber hoses. FairToon.cs works out where they are; which face they make is a number of which each bit
// shows a part (Art/PopEm/toons.py has the list).
Shader "Arena/FairToon"
{
    Properties
    {
        _Own ("How light and whose colour; how much lighter; another key", Vector) = (0.7, 0, 0, 0)
        _Shown ("Which parts can be seen", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fair.cginc"

            float4 _Own;
            float _Shown;
            float4 _Rig[33]; // seven parts of three rows each, and four hoses: three rows with a point in each, and across them the fourth
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float2 limb : TEXCOORD1; };

            ink vert (appdata v)
            {
                int bone = (int)(v.uv.x + 0.5);
                float part = floor(v.uv.y + 0.5);
                float3 at, n;
                if (bone < 7)
                {
                    float4 a = _Rig[bone * 3], b = _Rig[bone * 3 + 1], c = _Rig[bone * 3 + 2];
                    float4 p = float4(v.vertex.xyz, 1);
                    at = float3(dot(a, p), dot(b, p), dot(c, p));
                    n = float3(dot(a.xyz, v.normal), dot(b.xyz, v.normal), dot(c.xyz, v.normal));
                }
                else
                {
                    float4 a = _Rig[21 + (bone - 8) * 3], b = _Rig[22 + (bone - 8) * 3], c = _Rig[23 + (bone - 8) * 3];
                    float3 d = float3(a.w, b.w, c.w); float t = v.limb.x, u = 1 - t;
                    float3 on = a.xyz * (u * u * u) + b.xyz * (3 * u * u * t) + c.xyz * (3 * u * t * t) + d * (t * t * t);
                    float3 ahead = normalize((b.xyz - a.xyz) * (u * u) + (c.xyz - b.xyz) * (2 * u * t) + (d - c.xyz) * (t * t) + float3(0, -1e-4, 0));
                    float3 side = normalize(cross(ahead, float3(0.21, 0.13, 0.97))), up = cross(side, ahead);
                    // The mesh has y and z the other way round from how it was made: its thickness is in x and z
                    at = on + side * v.vertex.x + up * v.vertex.z;
                    n = side * v.normal.x + up * v.normal.z + ahead * v.normal.y;
                }
                if (part > 0.5 && fmod(floor(_Shown / exp2(part) + 0.001), 2) < 0.5) at = float3(0, -1e4, 0);
                return Ink(mul(unity_ObjectToWorld, float4(at, 1)).xyz, UnityObjectToWorldNormal(n), v.color, _Own);
            }

            half4 frag (ink i) : SV_Target
            {
                float3 n = normalize(i.normal), view = _WorldSpaceCameraPos - i.world.xyz;
                return Draw(i, dot(n, view) < -0.2 ? -1 : 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
