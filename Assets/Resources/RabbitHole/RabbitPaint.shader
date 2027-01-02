// Alice, the White Rabbit, their ribbons, and the things that float about: painted, with a line of ink round them.
Shader "Arena/RabbitPaint"
{
    Properties { _Glow ("White, 0 to 1: they have just been hit", Float) = 0 }
    CGINCLUDE
    #include "Rabbit.cginc"

    float _Glow;

    // Colours are the square root of light, or dark ones would be too coarse. Alpha: how much of a line round it.
    // uv: which pattern, how fine, how shiny (below 0: silk, with no light round its edge), how much it glows by itself. uv1: where on its own shape it is, for the pattern. uv2: the other colour of that.
    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 uv1 : TEXCOORD1; float4 uv2 : TEXCOORD2; };
    struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float4 how : TEXCOORD2; float3 on : TEXCOORD3; float3 other : TEXCOORD4; float3 color : TEXCOORD5; };

    v2f vert (appdata v)
    {
        v2f o;
        o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
        o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.how = v.uv; o.on = v.uv1.xyz; o.other = v.uv2.xyz * v.uv2.xyz; o.color = v.color.rgb * v.color.rgb;
        return o;
    }

    half4 frag (v2f i) : SV_Target
    {
        float3 view = _WorldSpaceCameraPos - i.world, n = normalize(i.normal), c = i.color;
        float far = length(view); view /= far;
        if (dot(n, view) < 0) n = -n; // skirts have two sides
        if (i.how.x > 0.5)
        {
            float bands = sin(i.on.y * i.how.y * TAU);
            if (i.how.x > 1.5) bands *= sin(atan2(i.on.z, i.on.x) * 4); // or checks
            c = lerp(c, i.other, saturate((bands - 0.12) / (fwidth(bands) * 1.2 + 0.001) + 0.5));
        }
        float3 lamp = normalize(float3(-0.35, 0.65, -0.7));
        float lit = 0.5 + 0.5 * dot(n, lamp), rim = pow(1 - saturate(dot(n, view)), 3), glint = pow(saturate(dot(n, normalize(lamp + view))), 30);
        float3 o = c * (lit * lit * 1.15 + 0.12) + (Mist * 0.8 + 0.12) * rim * 0.8 * step(0, i.how.z) + float3(1, 0.92, 0.8) * max(i.how.z, 0) * glint * 0.8 + c * i.how.w;
        return Film(Misty(lerp(o, 1, _Glow), far), 1);
    }

    v2f vertInk (appdata v)
    {
        v2f o = vert(v);
        o.world += o.normal * (0.012 + 0.0014 * distance(_WorldSpaceCameraPos, o.world)) * v.color.a;
        o.pos = v.color.a < 0.01 ? float4(0, 0, 0, 0) : mul(UNITY_MATRIX_VP, float4(o.world, 1));
        return o;
    }
    half4 fragInk (v2f i) : SV_Target { return Film(Misty(float3(0.012, 0.008, 0.010), distance(_WorldSpaceCameraPos, i.world)), 1); }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "DisableBatching" = "True" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            ENDCG
        }
        Pass
        {
            Cull Front
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertInk
            #pragma fragment fragInk
            ENDCG
        }
    }
}
