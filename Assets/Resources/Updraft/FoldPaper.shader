// The paper planes: see FoldPlane.cs for the mesh. Light shines through the paper.
//   uv = across the wing (-1..1), along the sheet in centimetres
//   color.r = how many sheets lie on top of each other here, g = how near a fold, b = 1 where the player's stripes go
//   color.a = which part: 0 the keel, 0.25 a fin, 0.5 the folds in the nose, 0.75 a wing, 1 a flap
Shader "Arena/Updraft Paper"
{
    Properties
    {
        _Tint ("The player's colour", Color) = (1, 0.3, 0.3, 1)
        _Kind ("0 tissue, 1 out of a notebook, 2 card; how crumpled; how much of the sun gets here; glow", Vector) = (1, 0, 1, 0)
        _Part ("The parts that are lit: from, to; how strongly", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Fold.cginc"

            half4 _Tint;
            float4 _Kind, _Part;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; float2 uv : TEXCOORD2; half4 color : COLOR; };

            v2f vert(appdata v)
            {
                v2f o;
                float3 p = v.vertex.xyz;
                float k = _Kind.y;
                // Crumpled from the nose backwards.
                p += v.normal * ((Noise(v.uv * 0.9 + 3) - 0.5) * 0.16 * k);
                p.y += 0.10 * k * (Noise(v.uv.yx * 0.7) - 0.5);
                o.world = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv; o.color = v.color;
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world);
                half3 n = normalize(i.normal);
                float side = dot(n, view) < 0 ? -1 : 1;
                // Small creases.
                float rough = (_Kind.x < 0.5 ? 0.30 : 0.10) + _Kind.y * 0.8;
                float2 q = i.uv * float2(3.0, 0.8) + 11;
                n = normalize(n + (float3(Noise(q * 1.7), Noise(q * 1.3 + 5), Noise(q * 2.1 + 9)) - 0.5) * rough);
                half3 m = n * side;

                half3 paper = _Kind.x < 0.5 ? half3(0.86, 0.80, 0.78) : _Kind.x < 1.5 ? half3(0.86, 0.86, 0.82) : half3(0.62, 0.47, 0.31);
                float w = fwidth(i.uv.y);
                if (_Kind.x > 0.5 && _Kind.x < 1.5) // ruled
                {
                    float line_ = Cover(i.uv.y / 0.8, 0.0, 0.09, w / 0.8);
                    paper = lerp(paper, half3(0.20, 0.38, 0.72), line_ * 0.6);
                }
                else if (_Kind.x > 1.5) paper *= 0.82 + 0.36 * Noise(i.uv * float2(40, 7));
                // The player's colours: broad brush strokes across the wings.
                half3 ink = Lin(_Tint.rgb);
                float brush = i.color.b * smoothstep(0.30, 0.42, i.color.b + (Noise(i.uv * float2(9, 2.2)) - 0.5) * 0.35);
                paper = lerp(paper, ink * 0.92, saturate(brush) * 0.94);

                half sun = _Kind.z < 0 ? Sunny(i.world, half3(0, 1, 0)) : _Kind.z;
                half3 c = Lit(paper, i.world, m, sun, 1.15);
                // Through the paper: the light on its other side, less with every sheet.
                float thin = (_Kind.x < 0.5 ? 0.62 : _Kind.x < 1.5 ? 0.34 : 0.08) / max(1, i.color.r * 8);
                c += paper * paper * SUNLIGHT * (saturate(dot(-m, SUN)) * thin * sun);
                c *= 1 - 0.42 * i.color.g; // along the folds
                half away = 1 - saturate(dot(m, view));
                c += SUNLIGHT * (sun * pow(away, 5) * 0.10);
                c += ink * _Kind.w;
                // What is being changed.
                half lit = _Part.z * step(_Part.x, i.color.a) * step(i.color.a, _Part.y);
                c = c * (1 + 5 * lit) + half3(1.0, 0.80, 0.42) * (0.22 * lit);
                return Out(Haze(c, i.world), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
