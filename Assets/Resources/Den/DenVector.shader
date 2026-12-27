// The picture on the arcade cabinet: the game's triangles (Den/Sim/VectorPicture.cs), added up in the colours they were picked in,
// whichever way the project is set. DenVectorGlass.shader makes the finished picture of it. That can't be a second pass in here:
// a camera draws every pass of what it sees, so it would paint the whole game over with black.
Shader "Arena/DenVector"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float3 soft : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 soft : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.soft = v.soft;
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half near = saturate(1 - length(i.soft.xy)), a = i.color.a * near * near;
                return half4(i.color.rgb * a, a * (1 - i.soft.z)); // z: 1 only adds light
            }
            ENDCG
        }
    }
}
