// Everything in Pop 'Em that doesn't bend.
Shader "Arena/FairWorld"
{
    Properties
    {
        _Own ("How light and whose colour; how much lighter; another key", Vector) = (0.7, 0, 0, 0)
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
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; };

            ink vert (appdata v) { return Ink(mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz, UnityObjectToWorldNormal(v.normal), v.color, _Own); }

            half4 frag (ink i) : SV_Target
            {
                float3 n = normalize(i.normal), view = _WorldSpaceCameraPos - i.world.xyz;
                return Draw(i, dot(n, view) < 0 ? -1 : 1);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
