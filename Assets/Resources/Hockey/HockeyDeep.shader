// The first of the three layers of the ice: what the room looks like in it. It marks the ice, and as it writes the farthest
// depth there is, HockeyMirror can then draw under the ice. HockeyIce goes over both.
Shader "Arena/HockeyDeep"
{
    SubShader
    {
        Tags { "RenderType" = "HockeyDeep" "Queue" = "Geometry-20" }
        Pass
        {
            ZTest Always
            Stencil { Ref 1 Pass Replace }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Hockey.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                #if defined(UNITY_REVERSED_Z)
                o.pos.z = o.pos.w * 0.00001;
                #else
                o.pos.z = o.pos.w * 0.99999;
                #endif
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                return Out(Around(i.world, reflect(-view, float3(0, 1, 0)), 0.5), 1);
            }
            ENDCG
        }
    }
}
