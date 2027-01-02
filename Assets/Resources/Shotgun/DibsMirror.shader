// The same things once more, upside down below the ground: what the puddles show of them. DibsGround is drawn over it and lets through as much as it is wet.
Shader "Arena/Dibs Mirror"
{
    Properties { _Own ("A colour over its own, and how much of it", Vector) = (0, 0, 0, 0) _Glow ("How much more it glows by itself", Float) = 0 _Skin ("Has bones", Float) = 0 _Hot ("It burns, and how hot", Float) = 0 _Paint ("A car's colour", Vector) = (1, 1, 1, 1) _Painted ("Has a picture on; 2: and folds", Float) = 0 _Main ("Its picture", 2D) = "white" {} _Bumps ("Its folds", 2D) = "bump" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+100" "DisableBatching" = "True" }
        Pass
        {
            Tags { "LightMode" = "Always" }
            Cull Front
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "DibsStorm.cginc"
            #include "DibsSkin.cginc"
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 color : TEXCOORD2; float4 paint : TEXCOORD3; float3 tint : TEXCOORD4; };
            v2f vert(appdata v)
            {
                v2f o;
                Bend(v);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world.x, -o.world.y, o.world.z, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal); o.color = v.color; o.paint = v.paint; o.tint = Tint(v.paint.z);
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                clip(i.world.y - 0.012);
                // Seen from as far below the ground as the camera is above it
                float3 p = i.world, eye = _WorldSpaceCameraPos * float3(1.0, -1.0, 1.0);
                float kind = floor(i.color.a * 255.0 + 0.5), glows = kind > 100.0 && kind < 201.0 ? (kind - 100.0) * 0.01 : 0.0;
                float3 c = Linear(i.color.rgb);
                if (_Painted * i.paint.w > 0.5) c *= Picture(i.paint.xy, i.tint);
                if (kind > 240.5 && kind < 241.5) c *= Linear(_Paint.rgb);
                c = lerp(c, Linear(_Own.rgb), _Own.a);
                float3 o = Lit(c, p, normalize(i.normal), normalize(p - eye), 0.8, 0.3, 0.0, length(p - eye));
                o = lerp(o, c * (1.0 + 4.5 * glows), saturate(glows * 1.6)) + c * _Glow;
                if (_Hot > 0.0) o = Burns(c, normalize(i.normal), normalize(p - eye), _Hot);
                return Out(Mist(o, p, eye), 1.0);
            }
            ENDCG
        }
    }
}
