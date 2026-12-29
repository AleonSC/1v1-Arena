// Living things in Until Sunrise. Mottled by their own shape rather than the world's, so the pattern moves with them,
// and edged with a faint light so they stand out from the dark. Vertex colours tint it (see Looks.Paint).
// Alpha is the ember glow: 0 none, 1 burning through every crack. All in black and white (see NightFilm.shader).
Shader "Arena/Night Hide"
{
    Properties
    {
        _Color ("Colour, alpha = embers", Color) = (1, 1, 1, 0)
        _Glossiness ("Smoothness", Range(0, 1)) = 0.2
        _Metallic ("Metallic", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        half4 _Color;
        half _Glossiness, _Metallic;
        sampler2D _NightNoise;

        struct Input
        {
            float3 local;
            float3 viewDir;
            float3 worldNormal;
            half4 color : COLOR;
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.local = v.vertex.xyz * float3(length(mul((float3x3)unity_ObjectToWorld, float3(1.0, 0.0, 0.0))), length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 1.0, 0.0))), length(mul((float3x3)unity_ObjectToWorld, float3(0.0, 0.0, 1.0))));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.local;
            half4 a = tex2D(_NightNoise, float2(p.x + p.z * 0.8, p.y * 0.45) * 1.7), b = tex2D(_NightNoise, float2(p.z - p.x * 0.6, p.y * 0.5 + p.x) * 0.9 + 0.4);
            half3 c = IN.color.rgb;
            c *= 0.35 + a.g * 0.8 + b.r * 0.45;
            half edge = pow(1.0 - saturate(dot(normalize(IN.viewDir), normalize(IN.worldNormal))), 3.5);

            // Cracks where the two patterns meet, widening as the embers catch.
            half crack = 1.0 - smoothstep(0.0, 0.012 + _Color.a * 0.09, abs(a.r - b.r + 0.01));
            half heat = crack * _Color.a; // black to the last, against the flames
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c); // painted for gamma colours
            #endif
            o.Albedo = c * _Color.rgb;
            o.Smoothness = _Glossiness * (0.6 + b.g * 0.6);
            o.Metallic = _Metallic;
            // A light behind every villain, a little above them.
            half rim = 0.42 * sqrt(edge * saturate(normalize(IN.worldNormal).y * 0.8 + 0.35));
            #ifndef UNITY_COLORSPACE_GAMMA
            rim = GammaToLinearSpace(rim.xxx).r;
            #endif
            o.Emission = (1.5 * heat + rim).xxx;
        }
        ENDCG
    }
    Fallback "Standard"
}
