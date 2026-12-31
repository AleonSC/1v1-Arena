// Everything solid in the living room, and everyone in it. No Unity lights: its light comes from pictures baked in Blender (see Den.cginc).
//   colour.rgb = paint. colour.a, on what moves: 1 takes _Tint, 0.5 takes _Trim (hair has everything between them), 0 neither.
//   On lamps that belong to the room it says what feeds them: 0 = always on, 0.2 = the floor lamp's switch, 0.25 = that of the room they're in, 0.35 = the switch of the lamp on the long table, 0.5 = the porch. In the garage it's either 0.25, or always on
Shader "Arena/Den"
{
    Properties
    {
        _Main ("Texture, smoothness in alpha", 2D) = "gray" {}
        _Bumps ("Bumps", 2D) = "bump" {}
        _Look ("Smoothness, metal, texture (0 painted round grey, 0.75 a picture with smoothness in alpha, 1 a picture, 2 where the trim goes), kind (0 solid, 1 shines, 2 lamp shade, 3 cut out, 4 what's outside, -1 all of it gilded)", Vector) = (0.5, 0, 0, 0)
        _Still ("Part of the room: 5 the basement, 4 the attic, 3 the garage, 2 the yard, 1 baked, 0.6 what was hidden behind something, 0.3 the bedroom, 0.2 what stands in there, 0.15 what has been moved out of the baked room, 0.03 the front door and what's in front of it, 0 everything else", Float) = 0
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Trim ("Second tint", Color) = (1, 1, 1, 1)
        _Dye ("What can be painted another colour: 1 wallpaper, 2 trim and boards", Float) = 0
        _Glow ("Extra glow, and how strong lamps are", Color) = (0, 0, 0, 1)
        _Cell ("Texture size and place", Vector) = (1, 1, 0, 0)
        _Turned ("In the garage: how far it has been turned round the table's axle since its light was baked", Float) = 0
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

            sampler2D _Main, _Bumps;
            half4 _Look, _Tint, _Trim, _Glow;
            float4 _Cell;
            float _Still, _Dye, _Turned;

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
                float4 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half4 color : COLOR;
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.uv = float4(v.uv * _Cell.xy + _Cell.zw, v.uv1);
                o.color = half4(Dyed(v.color.rgb, _Dye, _Still), v.color.a);
                return o;
            }

            // The bumps' own axes, worked out from how the texture runs across the screen.
            half3 Bumped(float3 p, half3 n, float2 uv)
            {
                half3 b = UnpackNormal(tex2D(_Bumps, uv));
                float3 dx = ddx(p), dy = ddy(p);
                float2 ux = ddx(uv), uy = ddy(uv);
                float3 a = cross(dy, n), c = cross(n, dx);
                float3 t = a * ux.x + c * uy.x, s = a * ux.y + c * uy.y;
                float k = max(dot(t, t), dot(s, s));
                if (k < 1e-12) return n;
                k = rsqrt(k) * (dot(dx, a) < 0 ? -1 : 1); // some machines count the screen's rows from the bottom
                return normalize(t * k * b.x + s * k * b.y + n * b.z);
            }

            // Which lamp something at p goes with.
            int Own(float3 p, half a)
            {
                if (Garaged(p)) return 6;
                if (Cellared(p)) return 8;
                if (a > 0.15 && a < 0.225) return 0;
                if (a > 0.3 && a < 0.4) return 1;
                if (p.z < NOOK.w) return p.x < BESIDE.x ? 5 : p.x < BESIDE.y ? 4 : 2;
                return p.x < BETWEEN ? 3 : a > 0.225 && a < 0.3 ? 7 : 0;
            }

            half4 frag (v2f i) : SV_Target
            {
                bool cellar = _Still > 4.5, attic = _Still > 3.5 && !cellar, garage = _Still > 2.5 && _Still < 3.5, yard = _Still > 1.5 && _Still < 2.5;
                if ((_Still > 0.5 && _Still < 1.5 && i.world.z > 2.42 || _Still > 0.02 && _Still < 0.05) && Torn(i.world)) discard; // where the wormhole is there's no door, and nothing behind it
                if (Walled(i.world, _Still)) discard; // it's out there and you're in here, or the other way round
                half4 tex = tex2D(_Main, i.uv.xy);
                half a = i.color.a;
                half3 tint = a > 0.25 ? lerp(Lin(_Trim.rgb), Lin(_Tint.rgb), saturate(a * 2 - 1)) : 1;
                if (_Look.w > 0.5)
                {
                    if (_Look.w < 1.5) // it shines by itself
                    {
                        half feed = _Still < 0.5 && abs(_Still - 0.15) > 0.02 || attic || (garage || cellar) && (a < 0.2 || a > 0.3) ? 1 : a > 0.4 ? _DenPorch : a > 0.15 ? _DenLampOf[Own(i.world, a)].w * 1.6 : 1;
                        return Out(i.color.rgb * (_Still < 0.5 ? tint : 1) * (feed * _Glow.a) + i.color.rgb * 0.05 + Lin(_Glow.rgb), 1);
                    }
                    if (_Look.w < 2.5) // the bulb shows through
                    {
                        int own = Own(i.world, a);
                        half on = _DenLampOf[own].w, dim = saturate(0.725 + (on - 0.5) * 3.4);
                        on = saturate(on * 4) * (0.55 + 0.35 * on); // bright enough for PostFx to make it glow (see DenRoom.Eye)
                        if (own < 2) on = min(on, dim); // but the living room's two lamps, turned down below cosy, get too dark for that
                        half3 weave = lerp(1, Lin(tex.rgb) * 4.6, 0.3), bulb = i.color.rgb / max(max(i.color.r, max(i.color.g, i.color.b)), 0.01); // a dark shade glows too, in its own colour
                        return Out(weave * (bulb * half3(1.4, 0.88, 0.80) * on + i.color.rgb * ((_Still > 0.5 ? Baked(i.uv.zw, i.world, i.normal, 0, Here(i.world)) : AirLight(i.world, i.normal)) * 0.1 + 0.03)), 1);
                    }
                    if (_Look.w > 3.5) return Out(Outside(i.world, normalize(i.normal), i.color, _Still) * _Glow.a, 1);
                    clip(tex.a - 0.5);
                }
                // The textures are painted round mid grey, so that colours come out as they were picked.
                half3 paint;
                if (_Look.z > 1.5) paint = a > 0.75 ? lerp(Lin(_Tint.rgb), Lin(_Trim.rgb), tex.r) : tint * i.color.rgb;
                else
                {
                    paint = Lin(tex.rgb) * (_Look.z > 0.5 ? 1 : 4.6) * i.color.rgb;
                    if (_Still < 0.5) paint *= tint;
                }
                if (_Look.w < -0.5) paint = Lin(_Tint.rgb) * (0.62 + 0.38 * saturate(dot(i.color.rgb, 0.4))); // whatever it was made of
                paint = min(paint, 0.92);
                half metal = _Look.y, smooth = saturate(_Look.x * (_Look.z > 0.9 ? 1 : _Look.z > 0.5 ? tex.a : 0.55 + 0.9 * tex.a));
                half3 spec = lerp(half3(0.04, 0.04, 0.04), paint, metal), diff = paint * (0.96 - 0.96 * metal);
                half3 plain = normalize(i.normal), n = Bumped(i.world, plain, i.uv.xy), view = normalize(_WorldSpaceCameraPos - i.world);
                if (_DenStage.x > 4.5) return Out(Calm(InYard(n, view, diff, spec, smooth)) + Lin(_Glow.rgb), 1); // out in the sun
                if (_DenStage.x > 3.5) return Out(Calm(InStation(i.world, n, view, diff, spec, smooth)) + Lin(_Glow.rgb), 1); // out in space
                if (_DenStage.x > 2.5) return Out(Calm(InShop(i.world, n, view, diff, spec, smooth)) + Lin(_Glow.rgb), 1); // out shopping
                if (_DenStage.x > 1.5) return Out(Calm(InHouse(i.world, n, view, diff, spec, smooth)) + Lin(_Glow.rgb), 1); // out playing, where the floor is lava
                if (_DenStage.x > 0.5) return Out(Calm(OnStage(i.world, n, view, diff, spec, smooth)) + Lin(_Glow.rgb), 1); // before a match, not in the room at all
                // Down in the basement. In the doorway one light goes over into the other.
                half sunk = cellar ? 1 : _Still > 0.5 ? 0 : Sunk(i.world, plain);
                half3 deeper = sunk > 0 ? Stored(i.world, plain, n, view, diff, spec, smooth, i.uv.zw, cellar, _Still < 0.1) : 0;
                if (sunk >= 1) return Out(Calm(deeper) + Lin(_Glow.rgb), 1);
                if (sunk > 0) i.world.z = max(i.world.z, NOOK.w + 0.02); // the other light is the kitchen's, whose near wall would be in its way
                // Up in the attic. On the stairs one light goes over into the other.
                half above = attic ? 1 : _Still > 0.5 || !Garaged(i.world) ? 0 : smoothstep(ATTIC_CEILING - 0.2, ATTIC_FLOOR + 0.2, i.world.y);
                half3 high = above > 0 ? InAttic(i.world, plain, n, view, diff, spec, smooth, metal, i.uv.zw, attic, _Still < 0.1) : 0;
                if (above >= 1) return Out(Calm(high) + Lin(_Glow.rgb), 1);
                // Out in the garage. In the doorway one light goes over into the other.
                half parked = garage ? 1 : _Still > 0.5 || !Garaged(float3(GARAGE_DOOR.x - 1, i.world.yz)) ? 0 : smoothstep(GARAGE_DOOR.x + 0.2, GARAGE_DOOR.x - 0.2, i.world.x + plain.x * 0.1);
                half3 there = parked > 0 ? Parked(i.world, plain, n, view, diff, spec, smooth, i.uv.zw, garage, _Still < 0.1, _Turned) : 0;
                if (parked >= 1) return Out(Calm(lerp(there, high, above)) + Lin(_Glow.rgb), 1);
                // Out in the yard. In the doorway one light goes over into the other.
                half outdoors = yard ? 1 : _Still > 0.5 ? 0 : smoothstep(YARD_DOOR.x - 0.2, YARD_DOOR.x + 0.2, i.world.x + plain.x * 0.1);
                half3 airy = outdoors > 0 ? OutBack(i.world, plain, n, view, diff, spec, smooth, i.uv.zw, yard, _Still < 0.1) : 0;
                if (outdoors >= 1) return Out(Calm(airy) + Lin(_Glow.rgb), 1);
                half shut = 1, hid = _Still > 0.5 && _Still < 0.8;
                if (_Still > 0.1 && _Still < 0.5)
                {
                    shut = Shade(i.world, plain);
                    if (InBed(i.world))
                    {
                        half shell = _Still > 0.25;
                        shut *= Corners(i.world, plain, shell);
                        if (shell > 0.5) BedOpen = Behind(i.world + plain * 0.01, BED_LAMP_AT);
                    }
                }
                Mood here = Here(i.world);
                half3 light = _Still > 0.5 ? Baked(i.uv.zw, i.world, plain, hid, here) : AirLight(i.world, n, here);
                if (_Still < 0.5) light += half3(0.085, 0.07, 0.06) * here.fall; // nobody gets lost in the dark
                light *= shut;
                // Every room behind a wall has a lamp of its own.
                half low = i.world.z < NOOK.w, cook = i.world.x < BETWEEN && low < 0.5, deep = max(cook, low), back = low > 0.5 && (i.world.x < BESIDE.y || i.world.z < BATH_WALL);
                float3 own = cook > 0.5 ? KITCHEN_LAMP_AT : back < 0.5 ? NOOK_LAMP_AT : i.world.x < BESIDE.x ? BED_LAMP_AT : i.world.x < BESIDE.y ? HALL_LAMP_AT : BATH_LAMP_AT;
                // The baked light has no direction: pretend it comes from the middle of the ceiling, just for the bumps.
                if (_Still > 0.5) light *= clamp(1 + dot(n - plain, normalize((back > 0.5 ? own : float3(0.75, 2.6, 0)) - i.world)) * 1.4, 0.2, 2);
                // Something thin and round shows a sliver of everything: blurring what it mirrors keeps it from glittering.
                half3 bend = fwidth(plain);
                smooth *= saturate(1.1 - dot(bend, bend) * 2);
                half rough = 1 - smooth, facing = saturate(dot(n, view));
                half seen = Dull(light, here);
                half3 mirror = Around(i.world, reflect(-view, n), back > 0.5 ? 7 : lerp(7, 1 + rough * 5.5, seen), here.glass * lerp(0.3, 1, seen)); // down the hallway it would show the wrong room, so there it's all steamed up, and so it is in the dark
                half3 shine = lerp(spec, saturate(smooth + metal), pow(1 - facing, 5)) / (1 + rough * rough * 3);
                half3 c = diff * light + mirror * shine;
                // The lamps and the TV, small and bright in whatever is smooth. In the nook you see its own lamp, and none of the others, and so it is in the other rooms.
                float3 bulb[5] = { FLOOR_LAMP_AT, TABLE_LAMP_AT, SCREEN_AT, own, FAN_LAMP_AT };
                half mine = low > 0.5 && i.world.x > BESIDE.y && i.world.z < BATH_WALL ? 0.5 : _DenLampOf[Own(i.world, 0)].w; // nobody switches the bathroom's off
                half3 burn[5] = { half3(1, 0.7, 0.4) * _DenLampOf[0].w * 1.6 * (1 - deep), half3(1, 0.7, 0.4) * _DenLampOf[1].w * (1 - deep), _DenTv.rgb * here.tv * 0.5 * (1 - deep), half3(1, 0.7, 0.4) * mine * 1.2 * deep, half3(1, 0.7, 0.4) * _DenLampOf[7].w * 1.3 * (1 - deep) };
                for (int k = 0; k < 5; k++)
                {
                    float3 to = bulb[k] - i.world;
                    float far = length(to);
                    to /= far;
                    half s = saturate(dot(n, normalize(to + view)));
                    c += spec * pow(s, 8 + 700 * smooth * smooth * smooth) * (0.15 + 4 * smooth * smooth) * saturate(dot(plain, to) * 4) * burn[k] * 2 / (0.5 + far);
                }
                c += WormShine(i.world, plain, n, view, spec, smooth);
                // Guests stand out a little from what's behind them.
                if (_Still < 0.1) c += diff * light * pow(1 - facing, 3) * 0.55;
                return Out(Calm(lerp(lerp(lerp(c, airy, outdoors), there, parked), deeper, sunk)) + Lin(_Glow.rgb), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            #include "DenDoor.cginc"

            float _Still;

            struct v2s { V2F_SHADOW_CASTER; float3 world : TEXCOORD1; };

            v2s vertShadow (appdata_base v)
            {
                v2s o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            half4 fragShadow (v2s i) : SV_Target
            {
                if (Walled(i.world, _Still)) discard; // the camera's depth has to be of the same picture
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
