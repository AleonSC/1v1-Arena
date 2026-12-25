// Everything solid in Broadside: ships, sailors, rocks. Paint comes from the vertex colours (alpha: how much of _Tint it takes),
// grain and bumps from textures. Shot holes are really cut out of the hull.
Shader "Broadside/Solid"
{
    Properties
    {
        [NoScaleOffset] _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        [NoScaleOffset] _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, kind (1 striped, 2 shines), gets wet", Vector) = (0.3, 0, 0, 0)
        _Tint ("Tint", Vector) = (1, 1, 1, 1)
        _Flash ("Extra light", Float) = 0
        _HoleCount ("Holes", Float) = 0
        _Cull ("Cull", Float) = 2
    }

    CGINCLUDE
    #pragma target 3.5
    #include "Ships.cginc"
    #include "AutoLight.cginc"

    sampler2D _Main, _Bumps;
    float4 _Look, _Tint;
    float _Flash, _HoleCount;
    float4x4 _ToShip;
    float4 _Holes[12]; // where in the ship, and how big

    struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float4 color : COLOR; };

    /// How near the nearest hole's edge is: 0 on it, 1 or more when there is nothing to see. Cuts the hole out.
    float ShipHoles(float3 world)
    {
        float edge = 9.0;
        if (_HoleCount < 0.5) return edge;
        float3 q = mul(_ToShip, float4(world, 1.0)).xyz;
        for (int i = 0; i < 12; i++)
        {
            if (i >= _HoleCount) break;
            float3 d = q - _Holes[i].xyz;
            bool astern = _Holes[i].z < -6.99;
            if (abs(astern ? d.z : d.x) > 0.42) continue;
            edge = min(edge, ShipTorn(astern ? d.xy : d.zy, _Holes[i].w, i * 1.7 + _Holes[i].z * 3.0));
        }
        clip(edge);
        return edge;
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight

            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 color : COLOR; SHADOW_COORDS(3) };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv;
                o.color = v.color;
                TRANSFER_SHADOW(o)
                return o;
            }

            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                float edge = ShipHoles(i.world);
                float3 n = normalize(i.normal);
                if (_Look.z > 1.5) return ShipOut(ArtLinear(i.color.rgb) * _Look.x, i.world, 1.0);
                float4 tex = tex2D(_Main, i.uv);
                // The textures are painted round mid grey, so that vertex colours come out as they were picked.
                float3 paint = ShipTex(tex.rgb) * 4.6 * ArtLinear(i.color.rgb);
                float takes = _Look.z > 0.5 ? step(frac(i.uv.y * 3.5714), 0.45) : i.color.a;
                paint *= lerp(float3(1.0, 1.0, 1.0), ArtLinear(_Tint.rgb), takes);
                float smooth = saturate(_Look.x * (0.55 + 0.9 * tex.a));

                ArtMatter m;
                if (facing < 0.0) { n = -n; paint *= 0.16; } // the inside of the planking, seen through a hole
                else n = ShipBumps(_Bumps, i.world, n, i.uv, 1.0);
                if (edge < 0.7)
                {
                    // Torn wood is pale and rough, then charred where the ball went through.
                    float raw = smoothstep(0.62, 0.12, edge + (tex.a - 0.5) * 0.5);
                    paint = lerp(paint, float3(0.50, 0.30, 0.14) * (0.5 + tex.r), raw * 0.85);
                    paint *= lerp(1.0, 0.25, smoothstep(0.14, 0.0, edge));
                    smooth *= 1.0 - raw;
                }
                if (_Look.w > 0.0)
                {
                    // Whatever the waves reach is dark and shiny.
                    float dry = i.world.y - SeaHeight(i.world.xz), wet = smoothstep(_Look.w * (1.0 + _ShipsSea.z), 0.0, dry + (tex.a - 0.5) * 0.5) * 0.8;
                    wet = max(wet, _ShipsSea.z * 0.55);
                    paint *= lerp(1.0, 0.52, wet);
                    smooth = lerp(smooth, 0.78, wet);
                }
                m.albedo = min(paint, float3(0.92, 0.92, 0.92));
                m.normal = n;
                m.rough = clamp(1.0 - smooth, 0.12, 1.0);
                m.metal = _Look.y;
                m.ao = 1.0;
                m.glow = m.albedo * _Flash;
                m.thin = 0.0;
                float3 v = normalize(_WorldSpaceCameraPos - i.world);
                return ShipOut(ArtLight(m, i.world, v, SHADOW_ATTENUATION(i)), i.world, 1.0);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster

            struct v2f { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                ShipHoles(i.world);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
