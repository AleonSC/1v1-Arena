// The machine, whatever moves on it and the statue. Paint and shine come with each corner (Art/Pushover/mesh.py):
//   colour = paint, and how open it is there; uv1 = smooth, metal, shines by itself, and which lamp of a chain it is
//   (or, on things that belong to somebody, how much of their colour it takes)
Shader "Push/Solid"
{
    Properties
    {
        _Main ("Picture", 2D) = "white" {}
        _Tint ("Whose colour, and how much of it there is", Color) = (1, 1, 1, 0)
        _Glow ("Light added to all of it", Color) = (0, 0, 0, 0)
        _Kind ("0 plain, 1 the table's top, 2 an end, 3 the ram, 4 the statue", Float) = 0
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Push.cginc"
    #include "AutoLight.cginc"
    sampler2D _Main;
    half4 _Tint, _Glow;
    float _Kind;

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float4 look : TEXCOORD1; };

    // Whoever sits behind an end looks through it.
    bool Behind(float3 world) { return _Kind > 1.5 && _Kind < 2.5 && _WorldSpaceCameraPos.z * sign(world.z) > 10.8; }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 look : TEXCOORD3;
                half4 color : COLOR;
                SHADOW_COORDS(4)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                if (Behind(o.world)) o.pos = float4(0, 0, -9, 1);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.look = v.look;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                TRANSFER_SHADOW(o)
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                if (_Kind > 2.5 && _Kind < 3.5) clip(END + 0.02 - abs(i.world.z));
                half3 n = normalize(i.normal), v = normalize(_WorldSpaceCameraPos - i.world), plain = n;
                bool own = _Tint.a > 0.5;
                Stuff s;
                s.paint = i.color.rgb * Lin(tex2D(_Main, i.uv).rgb); s.smooth = i.look.x; s.metal = i.look.y; s.open = i.color.a;
                if (own) s.paint *= lerp(half3(1, 1, 1), Lin(_Tint.rgb), i.look.w);
                half3 glow = Lin(_Glow.rgb);

                if (i.look.z > 0.01)
                {
                    half on = own ? 1 : _Kind > 3.5 ? 0.6 + _PushStatue.w * (1.2 + sin(_PushClock.x * 11)) : Chain(i.look.w);
                    if (_Kind > 3.5) s.paint = lerp(s.paint, half3(1, 0.03, 0.01), _PushStatue.w); // its eyes, when it gets close to an edge
                    glow += s.paint * i.look.z * on * (own ? 1.2 : 2.6) * (0.55 + 0.45 * saturate(dot(n, v)));
                }
                if (_Kind > 0.5 && _Kind < 1.5)
                {
                    // The magnets: rings that close in on the middle of a half
                    for (int k = 0; k < 2; k++)
                    {
                        float on = k == 0 ? _PushHold.x : _PushHold.y, side = k == 0 ? -1 : 1;
                        float2 q = float2(i.world.x, i.world.z - side * LONG * 0.5);
                        float far = length(q * float2(1, 0.8)), ring = pow(0.5 + 0.5 * sin(far * 5 + _PushClock.x * 13), 5);
                        glow += half3(0.75, 0.12, 1.0) * on * step(0, i.world.z * side) * (0.25 + 1.6 * ring) * saturate(1.3 - far / 5);
                    }
                    glow += Aimed(i.world) * 0.35;
                    s.smooth *= lerp(1, 1.1, _PushClock.z);
                }

                // Something small and round shows a sliver of everything: blurring what it mirrors keeps it from glittering
                half3 bend = fwidth(plain);
                s.smooth *= saturate(1.05 - dot(bend, bend) * 1.6);
                UNITY_LIGHT_ATTENUATION(shade, i, i.world);
                if (_Kind < 0.5 || _Kind > 1.5 && _Kind < 2.5) shade = 1; // nothing throws shade on the machine itself
                return Out(Calm(Lit(s, i.world, n, v, shade)) + glow, 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            struct v2s { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; };

            v2s vertShadow (appdata v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                if (Behind(o.world)) o.pos = float4(0, 0, -9, 1);
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target
            {
                if (_Kind > 2.5 && _Kind < 3.5) clip(END + 0.02 - abs(i.world.z));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
