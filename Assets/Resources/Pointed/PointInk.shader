// Pointed Out: the hall and its crowd in 55 colours. PointedOut/PointEye.cs says what is drawn when: first how far everything is from the
// sun (passes 2 and 3), then the picture in big dots with how far each is from the eye (0 and 1), and then that goes on the screen (4).
// The hall's meshes have the number of a colour in their first texture coordinate, and visitors which part of them it is and which of
// their colours. Who stands where is in the texture _PointFolk, four dots to each.
Shader "Hidden/Pointed/Ink"
{
    Properties { _MainTex ("", 2D) = "white" {} }
    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D_float _PointFolk, _PointDark, _PointFar;
    sampler2D _PointInks, _PointArrow, _PointPicture, _PointTable;
    float4x4 _PointLook, _PointSunLook, _PointSunMap;
    float4 _PointSun;                               // towards it; w: it is the one who hides
    float4 _PointEye, _PointAhead;                  // the eye, w: this near visitors are left out. Which way it looks, w: only a portrait
    float4 _PointTip, _PointAx, _PointAy, _PointAn; // the pointer over the hall; w of the first: how dark its shadow is, of the last: it is an hourglass
    float4 _PointDoom;                              // where the light comes from that throws its shadow
    float4 _PointMine;                              // x: the first visitor of these, y: how far the sun has to come off
    float4 _PointSize;                              // the picture, and how many of its dots go on the screen
    float4 _PointMood;                              // fear, seconds
    float4 _PointBack;                              // what is behind a portrait

    struct Corner { float4 at : POSITION; float3 normal : NORMAL; float2 mark : TEXCOORD0; };
    struct Seen { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 ink : TEXCOORD2; float2 glow : TEXCOORD3; };

    float3 Ink(float n) { return tex2Dlod(_PointInks, float4((n + 0.5) / 64, 0.5, 0, 0)).rgb; }
    float2 Turn(float2 v, float a) { float s = sin(a), c = cos(a); return float2(v.x * c - v.y * s, v.x * s + v.y * c); }

    // ---- What stands still

    Seen Still(Corner v, float4x4 look)
    {
        Seen o;
        float4 w = mul(unity_ObjectToWorld, float4(v.at.xyz, 1));
        o.world = w.xyz;
        o.normal = normalize(mul((float3x3)unity_ObjectToWorld, v.normal));
        float glow = step(99.5, v.mark.x);
        o.glow = float2(glow, 0);
        o.ink = Ink(v.mark.x - 100 * glow);
        o.pos = mul(look, w);
        return o;
    }

    // ---- Visitors

    float4 Of(float who, float k) { return tex2Dlod(_PointFolk, float4((fmod(who, 128) * 4 + k + 0.5) / 512, (floor(who / 128) + 0.5) / 32, 0, 0)); }

    Seen Visitor(Corner v, uint id, float4x4 look, float skip)
    {
        Seen o;
        float who = _PointMine.x + id;
        float4 at = Of(who, 0), how = Of(who, 1);
        float part = floor(v.mark.x + 0.5), slot = floor(v.mark.y + 0.5), swing = sin(how.x) * how.y, a = 0, y0 = 0.82;
        float3 p = v.at.xyz, n = v.normal;
        if (part == 2) a = swing;
        else if (part == 3) a = -swing;
        else if (part == 4) { a = -swing * 0.8; y0 = 1.4; }
        else if (part == 5) { a = swing * 0.8 + how.z; y0 = 1.4; }
        // Of the one whose eyes these are, only the arms, held out: see PointEye.Arms
        bool mine = how.z > 5;
        float up = how.z - 9;
        if (mine)
        {
            a = (part == 4 ? -1 : 1) * swing * 0.12 - 1.72 - up * 0.7;
            float c = sign(p.x) * 0.267;
            p.x = c * 1.15 + (p.x - c) * 0.7;
            p.z *= 0.7;
        }
        if (part > 1) { p.y -= y0; p.yz = Turn(p.yz, a); n.yz = Turn(n.yz, a); p.y += y0; }
        if (mine) { p.z += 0.3; p.y += up * 0.62 - 0.13; }
        p.y += abs(cos(how.x)) * how.y * 0.07;
        p *= at.w;
        p.xz = Turn(p.xz, -at.z);
        n.xz = Turn(n.xz, -at.z);
        o.world = p + float3(at.x, how.w, at.y);
        o.normal = n;
        o.glow = float2(0, mine ? 1 : 0);
        float4 c0 = Of(who, 2), c1 = Of(who, 3);
        float4 pick = float4(slot == 0 || slot == 4, slot == 1 || slot == 5, slot == 2 || slot == 6, slot == 3 || slot == 7);
        o.ink = Ink(slot > 8.5 ? 16 : slot > 7.5 ? 1 : dot(slot < 3.5 ? c0 : c1, pick));
        o.pos = mul(look, float4(o.world, 1));
        if (mine && part < 4 || skip > 0 && distance(_PointEye.xz, at.xy) < skip) o.pos = float4(2, 2, 2, 1);
        return o;
    }

    // ---- Light

    float Sunny(float3 world, float3 n)
    {
        float3 w = world + n * (0.07 + 0.05 * _PointSun.w) + _PointSun.xyz * _PointMine.y * _PointSun.w;
        float2 p = mul(_PointSunMap, float4(w, 1)).xy;
        if (any(p < 0) || any(p > 1)) return 1;
        float h = dot(w, _PointSun.xyz) + 0.143, s = 0;
        for (int i = 0; i < 4; i++) s += step(tex2Dlod(_PointDark, float4(p + float2(i % 2, i / 2) / 3072.0 - 0.00016, 0, 0)).r, h);
        return s * 0.25;
    }

    /// The pointer's own shadow, which always falls towards the one who hides: follow the light back up to it, and look which of its cubes is in the way.
    float Doom(float3 world)
    {
        float s = 0;
        for (int i = 0; i < 2; i++)
        {
            float3 from = _PointTip.xyz + _PointAn.xyz * (i == 0 ? 0.8 : -0.8);
            float t = dot(from - world, _PointAn.xyz) / dot(_PointDoom.xyz, _PointAn.xyz);
            float3 r = world + _PointDoom.xyz * t - from;
            float2 g = float2(dot(r, _PointAx.xyz), dot(r, _PointAy.xyz)) / dot(_PointAx.xyz, _PointAx.xyz);
            float y = abs(g.y - 8);
            float glass = step(y, 8) * step(abs(g.x), y > 6.3 ? 4.5 : 0.6 + y * 0.5);
            float arrow = step(0, g.x) * step(0, g.y) * step(g.x, 11) * step(g.y, 18) * tex2Dlod(_PointArrow, float4(g.x / 11, g.y / 18, 0, 0)).r;
            s = max(s, step(0, t) * (_PointAn.w > 0.5 ? glass : arrow));
        }
        return s;
    }

    struct Both { float4 ink : SV_Target0; float4 far : SV_Target1; };

    Both Lit(Seen i)
    {
        Both o;
        float3 n = normalize(i.normal), c = i.ink;
        o.far = max(0.001, dot(i.world - _PointEye.xyz, _PointAhead.xyz));
        if (_PointAhead.w > 0.5) { o.ink = float4(c * lerp(0.62, 1.1, max(0, dot(n, normalize(float3(-0.6, 0.6, 0.7))))), 1); return o; }
        float up = n.y * 0.5 + 0.5, lit = smoothstep(0.02, 0.5, dot(n, _PointSun.xyz)) * (i.glow.y > 0.5 ? 0.8 : Sunny(i.world, n)); // their own arms are too near for the shadows
        if (_PointSun.w < 0.5)
        {
            float3 day = c * lerp(float3(0.52, 0.52, 0.64) * (0.72 + 0.4 * up), float3(1.1, 1.07, 1.02), lit);
            o.ink = float4(lerp(day, c * 1.05, i.glow.x), 1);
            return o;
        }
        float3 q = lerp(c * lerp(float3(0.5, 0.48, 0.64), float3(0.8, 0.76, 0.9), up), c * float3(1.14, 1.06, 1), lit);
        q = lerp(q, c * float3(0.3, 0.25, 0.42), Doom(i.world) * _PointTip.w);
        // The pointer's white is what lights the place up
        q = lerp(q, c * lerp(0.8, 1.08, saturate(abs(dot(n, _PointAn.xyz)) + n.y * 0.5)), i.glow.x);
        float fog = smoothstep(16, 58, distance(i.world, _PointEye.xyz)) * (1 - 0.8 * i.glow.x);
        o.ink = float4(lerp(q, float3(0.15, 0.12, 0.24), fog), 1 - i.glow.x);
        return o;
    }

    float4 High(Seen i) { return dot(i.world, _PointSun.xyz); }
    ENDCG

    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass // 0: the hall
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Seen vert(Corner v) { return Still(v, _PointLook); }
            Both frag(Seen i) { return Lit(i); }
            ENDCG
        }
        Pass // 1: visitors
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Seen vert(Corner v, uint id : SV_InstanceID) { return Visitor(v, id, _PointLook, _PointMine.z); }
            Both frag(Seen i) { return Lit(i); }
            ENDCG
        }
        Pass // 2: the hall, from the sun
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Seen vert(Corner v) { return Still(v, _PointSunLook); }
            float4 frag(Seen i) : SV_Target { return High(i); }
            ENDCG
        }
        Pass // 3: visitors, from the sun
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            Seen vert(Corner v, uint id : SV_InstanceID) { return Visitor(v, id, _PointSunLook, 0); }
            float4 frag(Seen i) : SV_Target { return High(i); }
            ENDCG
        }
        Pass // 4: onto the screen
        {
            ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag

            float Far(float2 p) { float d = tex2Dlod(_PointFar, float4((clamp(p, 0, _PointSize.xy - 1) + 0.5) / _PointSize.xy, 0, 0)).r; return d <= 0 ? 999 : d; }
            float Bayer(float2 p)
            {
                float2 a = fmod(p, 2), b = fmod(floor(p / 2), 2);
                return ((abs(a.x - a.y) * 2 + a.y) * 4 + abs(b.x - b.y) * 2 + b.y + 0.5) / 16 - 0.5;
            }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = clamp(floor((i.uv - 0.5) * _PointSize.zw + _PointSize.xy * 0.5), 0, _PointSize.xy - 1), uv = (p + 0.5) / _PointSize.xy;
                float4 t = tex2Dlod(_PointPicture, float4(uv, 0, 0));
                float3 c = t.rgb;
                float d = Far(p), near = min(min(Far(p + float2(1, 0)), Far(p - float2(1, 0))), min(Far(p + float2(0, 1)), Far(p - float2(0, 1))));
                bool hides = _PointSun.w > 0.5, empty = d > 900;
                if (!empty && d - near > (hides ? 0.12 + d * 0.035 : 0.55)) c *= hides ? 0.55 : 0.5; // a line round everything
                if (empty) c = _PointBack.rgb;
                if (hides && _PointAhead.w < 0.5)
                {
                    if (empty) { c = lerp(float3(0.16, 0.13, 0.25), float3(0.085, 0.07, 0.14), smoothstep(0.42, 0.85, uv.y)); t.a = 1; }
                    float r = length((uv - 0.5) * float2(1.25, 1));
                    c *= 1 - 0.5 * smoothstep(0.42, 0.82, r) * t.a;
                    c = lerp(c, float3(0.52, 0.06, 0.1), smoothstep(0.44, 0.84, r) * _PointMood.x * t.a * (0.55 + 0.2 * sin(_PointMood.y * 9)));
                    c += Bayer(p) * 0.035 * smoothstep(9, 40, empty ? 99 : d);
                }
                // The nearest of the 55
                float3 q = floor(saturate(c) * 39 + 0.5);
                float3 o = tex2Dlod(_PointTable, float4((q.r + q.b * 40 + 0.5) / 1600, (q.g + 0.5) / 40, 0, 0)).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                o = GammaToLinearSpace(o);
                #endif
                return float4(o, 1);
            }
            ENDCG
        }
    }
}
