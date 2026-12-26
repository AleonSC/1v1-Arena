// The glass of the TV, and of the arcade in the corner. Until someone plugs in, the TV shows a round of one of the games,
// which GameManager.DenTv.cs picks. What's on the arcade comes from Den/DenArcade.cs.
Shader "Arena/DenScreen"
{
    Properties
    {
        _Show ("What's on: 0 a game, 1 the menu's sunset, 2 the arcade", Float) = 0
        [NoScaleOffset] _Menu ("The menu's sunset, or the arcade's picture", 2D) = "black" {}
        [NoScaleOffset] _Game ("A game's highlights, or the games' pixel pictures: all on one sheet", 2D) = "black" {}
        _Tile ("Where on it the one that's on is: left, bottom, width, height", Vector) = (0, 0, 1, 1)
        _On ("How bright, how disturbed, how far its clock is ahead", Vector) = (1, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Den.cginc"

            float _Show;
            sampler2D _Menu, _Game;
            float4 _On, _Tile;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            v2f vert (appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float Noise(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }

            half3 Shown(float2 uv) { return Lin(tex2D(_Game, _Tile.xy + saturate(uv) * _Tile.zw).rgb); }

            half4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv, off = uv - 0.5;
                uv = 0.5 + off * (1 + dot(off, off) * 0.09) * 1.02; // the picture bulges too
                float t = _Time.y + _On.z, row = floor(uv.y * 240);
                uv.x += _On.y * (Noise(float2(row, floor(t * 22))) - 0.5) * 0.12;
                half arcade = step(1.5, _Show), inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1), menu = saturate(_Show) * (1 - arcade);
                float2 apart = fwidth(uv) * 0.25; // four looks at every spot, or it would flicker on the small TV
                half3 game = (Shown(uv + apart) + Shown(uv - apart) + Shown(uv + float2(apart.x, -apart.y)) + Shown(uv - float2(apart.x, -apart.y))) * 0.175;
                half3 c = lerp(game, Lin(tex2D(_Menu, uv).rgb), arcade), sunset = Lin(tex2D(_Menu, 0.5 + (uv - 0.5) * 0.94).rgb) * 0.62; // no brighter than it was painted
                c = lerp(c * inside, sunset, menu); // it fills the glass to the edge
                half3 snow = Noise(floor(uv * float2(320, 240)) + frac(t * 13.7) * 91);
                c = lerp(c, snow * 0.7, saturate(_On.y));
                // Lines, only from close up. The menu brings its own (GameManager.DenTv.cs), and two sets would clash.
                float wide = fwidth(uv.y * 240);
                c *= lerp(1, 0.72 + 0.42 * sin(uv.y * 240 * 6.2831853) * 0.5 + 0.21, saturate(1.4 - wide * 2) * (1 - menu) * (1 - arcade * 0.55));
                c *= (1.25 - dot(off, off) * 0.9) * (0.98 + 0.02 * sin(t * 97)) * _On.x;

                half3 view = normalize(_WorldSpaceCameraPos - i.world), n = normalize(i.normal);
                half3 mirror = Around(i.world, reflect(-view, n), 1.5);
                c += mirror * ((0.03 + 0.5 * pow(1 - saturate(dot(n, view)), 5)) * (_Show > 0.5 ? 0.35 : 1)) + half3(0.002, 0.003, 0.003);
                return Out(c * 1.7, 1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
