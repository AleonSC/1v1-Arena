// Weathered things standing still in Until Sunrise. Every surface gets its grain from its place in the world,
// so plain cubes and cylinders look worn, mossy and wet without any textures or UVs.
// _Kind: 0 plain stone, 1 stone blocks, 2 earth with puddles, 3 wood and bark, 4 hedge.
// Vertex colours tint it, so use meshes that have them (see Looks.Paint).
Shader "Arena/Night Stone"
{
    Properties
    {
        _Color ("Colour", Color) = (1, 1, 1, 1)
        _Kind ("Kind", Float) = 0
        _Glossiness ("Smoothness", Range(0, 1)) = 0.1
        _Metallic ("Metallic", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        half4 _Color;
        half _Kind, _Glossiness, _Metallic;
        sampler2D _NightNoise;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
            half4 color : COLOR;
            INTERNAL_DATA
        };

        // Noise seen from three sides, blended by which way the surface faces. rg: coarse and fine grain, ba: slope.
        half4 grain (float3 p, half3 side, half3 n, float scale, out half3 bump)
        {
            half4 x = tex2D(_NightNoise, p.zy * scale), y = tex2D(_NightNoise, p.xz * scale), z = tex2D(_NightNoise, p.xy * scale);
            bump = half3(0.0, x.a - 0.5, x.b - 0.5) * side.x + half3(y.b - 0.5, 0.0, y.a - 0.5) * side.y + half3(z.b - 0.5, z.a - 0.5, 0.0) * side.z;
            return x * side.x + y * side.y + z * side.z;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.worldPos;
            float3 tx = WorldNormalVector(IN, float3(1, 0, 0)), ty = WorldNormalVector(IN, float3(0, 1, 0)), n = normalize(WorldNormalVector(IN, float3(0, 0, 1)));
            half3 side = pow(abs(n), 4.0);
            side /= side.x + side.y + side.z;

            half3 bumpA, bumpB;
            float3 q = _Kind > 2.5 && _Kind < 3.5 ? float3(p.x, p.y * 0.16, p.z) * 1.7 : p; // wood grain runs upwards
            half4 broad = grain(q, side, n, 0.17, bumpA), close = grain(q, side, n, 0.9, bumpB);
            half3 c = IN.color.rgb; // painted for gamma colours: see the end
            half3 bump = bumpA * 0.9 + bumpB * 1.5;
            half gloss = _Glossiness, wall = saturate(1.0 - n.y * n.y * 2.0), damp = saturate(1.0 - p.y * 0.9);

            if (_Kind < 0.5 || (_Kind > 0.5 && _Kind < 1.5))
            {
                c *= 0.5 + broad.r * 0.62 + close.g * 0.42;
                if (_Kind > 0.5)
                {
                    // Courses of stone blocks, every other row shifted along.
                    float2 at = float2(abs(n.x) > abs(n.z) ? p.z : p.x, p.y) + (broad.ba - 0.5) * 0.1;
                    float row = floor(at.y / 0.42);
                    float2 block = float2(at.x / 0.86 + frac(row * 0.5) + row * 0.13, at.y / 0.42), in_ = frac(block);
                    float2 edge = min(in_, 1.0 - in_) * float2(0.86, 0.42);
                    half gap = smoothstep(0.012, 0.05, min(edge.x, edge.y));
                    half tone = frac(sin(dot(floor(block), float2(12.99, 78.23))) * 43758.5);
                    c *= lerp(1.0, lerp(0.34, 0.8 + tone * 0.36, gap), wall);
                    bump += float3(abs(n.z) > abs(n.x) ? 1.0 : 0.0, 0.0, abs(n.x) > abs(n.z) ? 1.0 : 0.0) * (in_.x < 0.5 ? -1.0 : 1.0) * (1.0 - smoothstep(0.02, 0.07, edge.x)) * wall * 0.5;
                    bump.y += (in_.y < 0.5 ? -1.0 : 1.0) * (1.0 - smoothstep(0.02, 0.07, edge.y)) * wall * 0.5;
                }
                // Streaks down the walls, moss on top and creeping up from the ground.
                half streak = tex2D(_NightNoise, float2((p.x + p.z) * 0.55, p.y * 0.05)).g;
                c *= lerp(1.0, 0.55 + streak * 0.9, wall * 0.6);
                half moss = smoothstep(0.48, 0.66, broad.r * 0.75 + close.r * 0.25 + saturate(n.y) * 0.13 + damp * 0.11);
                c = lerp(c, half3(0.12, 0.17, 0.07) * (0.6 + close.g * 0.9), moss * 0.85);
                gloss = lerp(gloss + broad.g * 0.18, 0.05, moss);
            }
            else if (_Kind < 2.5)
            {
                // Trodden earth: mud in the hollows, standing water in the lowest of them.
                half mud = smoothstep(0.4, 0.62, broad.r), water = smoothstep(0.345, 0.3, broad.r) * smoothstep(0.7, 0.95, n.y);
                c *= lerp(half3(0.72, 0.62, 0.52), half3(0.95, 1.12, 0.72), mud) * (0.42 + close.g * 0.7 + close.r * 0.4);
                c = lerp(c, c * 0.3, water);
                gloss = lerp(0.12 + (1.0 - mud) * 0.26, 0.93, water);
                bump *= lerp(1.5, 0.04, water);
            }
            else if (_Kind < 3.5)
            {
                c *= 0.42 + close.g * 0.75 + broad.r * 0.35;
                bump *= 1.7;
            }
            else
            {
                c *= 0.3 + close.g * 1.1 + broad.r * 0.25;
                bump *= 2.4;
            }

            float3 bent = normalize(n - (bump - n * dot(bump, n)) * 1.1);
            #ifndef UNITY_COLORSPACE_GAMMA
            c = GammaToLinearSpace(c);
            #endif
            o.Albedo = c * _Color.rgb;
            o.Normal = normalize(float3(dot(tx, bent), dot(ty, bent), dot(n, bent)));
            o.Smoothness = gloss;
            o.Metallic = _Metallic;
            o.Occlusion = 0.62 + 0.38 * saturate(p.y * 1.4 + saturate(n.y)); // darker where walls meet the ground
        }
        ENDCG
    }
    Fallback "Standard"
}
