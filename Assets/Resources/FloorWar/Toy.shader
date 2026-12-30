// Everything in Floor War that the living room didn't have yet: the soldiers, what lies about, Mom, the dog and the vacuum cleaner.
// It takes the room's light, and that of this game's own lamps and explosions (see ToyLight.cginc). The bedroom and the sandbox, with
// everything in them that never moves, are drawn by it as well.
//   colour.rgb = paint. colour.a: 1 takes _Tint, 0 doesn't. The soldiers are all _Tint
Shader "Arena/Toy"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Look ("Smoothness, metal, texture (0 painted round grey, 1 a picture), kind (0 solid, 1 shines, 2 a soldier's plastic, 3 never moves, 4 grass)", Vector) = (0.5, 0, 0, 0)
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Foot ("Where a soldier stands, and how tall he is", Vector) = (0, 0, 0, 0.1)
        _Melt ("How far he has melted", Range(0, 1)) = 0
        _Show ("How much of it can be seen", Range(0, 1)) = 1
    }
    CGINCLUDE
    #include "UnityCG.cginc"

    float4 _Foot;
    half _Melt, _Show;

    // Plastic that gets too hot: it sags, spreads at the bottom, and leans over.
    float3 Sag(float3 p)
    {
        if (_Melt <= 0) return p;
        float3 q = p - _Foot.xyz;
        float up = saturate(q.y / _Foot.w), k = _Melt * _Melt * (3 - 2 * _Melt);
        float2 lean = float2(sin(_Foot.x * 91 + _Foot.z * 57), cos(_Foot.x * 43 - _Foot.z * 71));
        q.xz *= 1 + k * (1.1 * (1 - up) * (1 - up) + 0.15 + 0.10 * sin(atan2(q.z, q.x) * 5 + _Foot.x * 40));
        q.xz += lean * (up * up * k * _Foot.w * 0.55);
        q.y *= lerp(1, 0.20 + 0.12 * up, k);
        return _Foot.xyz + q;
    }

    static const float Order[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

    // Lets whatever is half hidden show through in a fine pattern.
    void Veil(float4 screen)
    {
        if (_Show >= 0.999) return;
        float2 at = floor(fmod(screen.xy, 4));
        clip(_Show - (Order[(int)(at.x + at.y * 4)] + 0.5) / 16);
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "ToyLight.cginc"

            sampler2D _Main;
            half4 _Look, _Tint, _Glow;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 uv1 : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                float2 lit : TEXCOORD3;
                half4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                float3 p = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.world = Sag(p);
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1));
                half3 n = UnityObjectToWorldNormal(v.normal);
                n.y += _Melt * 1.2;
                o.normal = n;
                o.uv = v.uv;
                o.lit = v.uv1;
                o.color = half4(Pick(v.color.rgb), v.color.a);
                return o;
            }

            half4 frag (v2f i) : SV_Target
            {
                Veil(i.pos);
                half4 tex = tex2D(_Main, i.uv);
                half3 tint = Lin(_Tint.rgb), glow = Lin(_Glow.rgb);
                if (_Look.w > 0.5 && _Look.w < 1.5) return Out(i.color.rgb * _Glow.a + glow, 1);
                bool toy = _Look.w > 1.5 && _Look.w < 2.5, still = _Look.w > 2.5 && _Look.w < 3.5, grass = _Look.w > 3.5, away = _ToyPlace > 0.5;
                half3 paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
                paint = min(paint * lerp(half3(1, 1, 1), tint, toy ? 1 : i.color.a), 0.92);
                half metal = _Look.y, smooth = saturate(_Look.x * (_Look.z > 0.5 ? 1 : 0.55 + 0.9 * tex.a) + _Melt * 0.2);
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
                half3 n = grass ? half3(0, 1, 0) : normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                // The room is dim, and these are small: they get a little more than their share.
                half3 light;
                if (still) light = PlaceLit(i.lit, i.world, n);
                else if (away) light = PlaceAir(i.world, n) * (grass ? 1 : 1.15) + _ToyHigh.rgb * (toy ? 0.5 : grass ? 0 : 0.2);
                else light = AirLight(i.world, n) * 1.4 + half3(0.15, 0.135, 0.13) * (toy ? 1.6 : 1);
                light += ToyLight(i.world, n);
                half facing = saturate(dot(n, view)), rough = 1 - smooth;
                half3 bend = fwidth(n);
                smooth *= saturate(1.1 - dot(bend, bend));
                half3 mirror = away ? PlaceMirror(reflect(-view, n)) : Around(i.world, reflect(-view, n), 1 + rough * 5.5);
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
                half3 c = diff * light + mirror * shine * (grass ? 0 : 1);
                // The lamps, small and bright in whatever is smooth.
                float3 bulb[4] = { away ? _ToyBulbs[0].xyz : FLOOR_LAMP_AT, away ? _ToyBulbs[1].xyz : TABLE_LAMP_AT, _ToyFrom[0].xyz, _ToyFrom[1].xyz };
                half3 burn[4] = { away ? _ToyBulbColors[0].rgb : half3(1, 0.7, 0.4) * _DenLampOf[0].w * 1.6, away ? _ToyBulbColors[1].rgb : half3(1, 0.7, 0.4) * _DenLampOf[1].w, _ToyColor[0].rgb * _ToyFrom[0].w, _ToyColor[1].rgb * _ToyFrom[1].w };
                for (int k = 0; k < 4; k++)
                {
                    float3 to = bulb[k] - i.world;
                    float far = length(to);
                    to /= far;
                    half s = saturate(dot(n, normalize(to + view)));
                    // Never below 0, even where it isn't used: the compiler works out both sides, and gives up (pink) on an index outside the array.
                    float4 pool = _ToyPool[max(k - 2, 0)];
                    half lit = k < 2 ? 1 : smoothstep(1.1, 0.8, length(i.world.xz - pool.xy) / max(pool.z, 0.01));
                    if (grass) lit = 0;
                    c += spec * pow(s, 8 + 500 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(n, to) * 4) * burn[k] * lit * 2 / (0.5 + far);
                }
                // Light goes a little way into a soldier, and comes out at his edges.
                half edge = pow(1 - facing, toy ? 2.5 : 3);
                c += diff * light * edge * (toy ? 1.1 : still || grass ? 0 : 0.55) + (toy ? tint * 0.08 : 0);
                // Red-hot, nearly.
                c += half3(1, 0.35, 0.08) * (_Melt * _Melt * 0.25);
                return Out(Calm(c) + glow, 1);
            }
            ENDCG
        }

        // Only for the depth that the soft shadows in corners are worked out from: nothing here casts a real one.
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster

            float4 vertShadow (float4 vertex : POSITION) : SV_POSITION { return mul(UNITY_MATRIX_VP, float4(Sag(mul(unity_ObjectToWorld, vertex).xyz), 1)); }
            half4 fragShadow (float4 pos : SV_POSITION) : SV_Target { Veil(pos); return 0; }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
