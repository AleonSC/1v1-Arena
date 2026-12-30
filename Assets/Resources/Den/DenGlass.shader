// The sliding door's panes. All there is to glass is what it mirrors: from inside the room, from outside the evening sky.
Shader "Arena/DenGlass"
{
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Den.cginc"

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                if (dot(n, view) < 0) n = -n;
                half away = 1 - dot(n, view);
                half3 r = reflect(-view, n);
                half3 c = view.x > 0 ? lerp(half3(0.05, 0.05, 0.03), half3(0.10, 0.08, 0.20), saturate(r.y * 2 + 0.5)) : Around(i.world, r, 1.5);
                if (Upstairs(i.world)) c = AtticAround(i.world, r, 1);
                return Out(c, 0.06 + 0.6 * away * away * away * away * away);
            }
            ENDCG
        }
    }
}
