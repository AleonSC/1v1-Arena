// What you see in You Watch It. Everything is a picture already (Art/YouWatchIt/render.py took them): the room all round you, a piece of it for your
// rival and one for whatever stands in it, and the lock with your head down. This puts them together, turns your head and dims the bulb.
Shader "Arena/Watch Film"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _Room ("Room", 2D) = "black" {}
        _Rival ("Rival", 2D) = "black" {}
        _Rival2 ("Rival, next", 2D) = "black" {}
        _It ("It", 2D) = "black" {}
        _Down ("Head down", 2D) = "black" {}
        _Down2 ("Head down, next", 2D) = "black" {}
        _Near ("Over you", 2D) = "black" {}
        _Eye ("Yaw, pitch, half the height at 1 m, width over height", Vector) = (0, 0, 0.4, 1.78)
        _Area ("Half the room's width, its bottom and its height in degrees, roll", Vector) = (60, -47, 75, 0)
        _RivalBox ("Rival at", Vector) = (0, 0, 1, 1)
        _ItBox ("It at", Vector) = (0, 0, 1, 1)
        _Half ("Half of a picture in two, and where the upper one starts: it, over you", Vector) = (0.5, 0.5, 0.5, 0.5)
        _On ("Rival's next, it there, next head down, somebody over you", Vector) = (0, 0, 0, 0)
        _Nod ("Head down, blur, zoom, shift", Vector) = (0, 0, 1, 0)
        _Light ("Bulb, all of it, fear, eyelids", Vector) = (1, 1, 0, 0)
        _Fine ("How much smaller the pictures are shown: room, lock. Size and place of the grain", Vector) = (0, 0, 1, 0)
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex, _Room, _Rival, _Rival2, _It, _Down, _Down2, _Near;
    float4 _MainTex_TexelSize, _Eye, _Area, _RivalBox, _ItBox, _Half, _On, _Nod, _Light, _Fine;

    float3 Lin(float3 c) { return pow(max(c, 0.0), 2.2); }
    #define GET(t, at, small) tex2Dlod(t, float4(at, 0.0, small)).rgb

    // Whatever stands there: what is left of the picture behind it, and what comes on top
    #define OVER(c, t, at, cut, small) (c * GET(t, float2((at).x, (at).y * (cut).x), small).r + GET(t, float2((at).x, (cut).y + (at).y * (cut).x), small))
    float Inside(float2 p) { float2 q = step(0.0, p) * step(p, 1.0); return q.x * q.y; }

    // Looking up: the room, in this direction
    float3 Up(float2 p)
    {
        float3 d = normalize(float3(p.x * _Eye.z * _Eye.w, 1.0, p.y * _Eye.z));
        float c = cos(_Area.w), s = sin(_Area.w);
        d.xz = float2(d.x * c - d.z * s, d.x * s + d.z * c);
        c = cos(_Eye.y); s = sin(_Eye.y);
        d.yz = float2(d.y * c - d.z * s, d.y * s + d.z * c);
        float2 at = degrees(float2(atan2(d.x, d.y) + _Eye.x, asin(d.z)));
        at = clamp(float2(at.x / _Area.x * 0.5 + 0.5, (at.y - _Area.y) / _Area.z), 0.001, 0.999);
        float3 room = GET(_Room, at, _Fine.x);
        float2 q = (at - _RivalBox.xy) / _RivalBox.zw;
        float2 in1 = clamp(q, 0.002, 0.998);
        room = lerp(room, lerp(GET(_Rival, in1, _Fine.x), GET(_Rival2, in1, _Fine.x), _On.x), Inside(q));
        q = (at - _ItBox.xy) / _ItBox.zw;
        room = lerp(room, OVER(room, _It, clamp(q, 0.003, 0.997), _Half.xy, _Fine.x), Inside(q) * _On.y);
        return Lin(room);
    }

    // Looking down: the lock, as large as it fits
    float3 Lock(float2 p)
    {
        float wide = _Eye.w / 1.7778;
        p.x *= wide;
        p = (p / max(1.0, wide)) / _Nod.z + float2(0.0, _Nod.w);
        p = clamp(p * 0.5 + 0.5, 0.001, 0.999);
        float3 c = lerp(GET(_Down, p, _Fine.y), GET(_Down2, p, _Fine.y), _On.z);
        c = lerp(c, OVER(c, _Near, p, _Half.zw, max(0.0, _Fine.y - 1.0)), _On.w);
        return Lin(c);
    }

    float Dust(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

    // Your eyes: dark corners, red ones when it's near, and lids
    float4 Eyes(float3 c, float2 uv)
    {
        float2 p = uv * 2.0 - 1.0;
        float e = dot(p * float2(0.5, 0.45), p * float2(0.5, 0.45));
        c *= 1.0 - e * (1.15 + _Light.z);
        c = lerp(c, c * float3(0.35, 0.5, 1.0), saturate(1.0 - _Light.x)) * _Light.x;
        c = lerp(c, dot(c, float3(0.3, 0.59, 0.11)) * float3(1.3, 0.72, 0.6), _Light.z * 0.5 * smoothstep(0.1, 0.5, e));
        float lid = abs(p.y + p.x * p.x * 0.08 * sign(p.y));
        c *= 1.0 - smoothstep(1.0 - _Light.w * 1.15, 1.06 - _Light.w * 1.1, lid) * step(0.001, _Light.w);
        c = pow(max(c, 0.0), 1.0 / 2.2);
        c += (Dust(floor(uv * _Fine.z * float2(_Eye.w, 1.0)) + _Fine.w) - 0.5) * 0.045;
        c = saturate(c * _Light.y);
        #ifndef UNITY_COLORSPACE_GAMMA
        c = GammaToLinearSpace(c);
        #endif
        return float4(c, 1.0);
    }

    float4 Still(v2f_img i) : SV_Target
    {
        float2 p = i.uv * 2.0 - 1.0;
        return Eyes(Up(p), i.uv);
    }
    float4 Busy(v2f_img i) : SV_Target
    {
        float2 p = i.uv * 2.0 - 1.0;
        return Eyes(Lock(p), i.uv);
    }
    // A head on its way up or down
    float4 Nod(v2f_img i) : SV_Target
    {
        float2 p = i.uv * 2.0 - 1.0;
        float3 c = 0.0;
        float more = Dust(floor(i.uv * _Fine.z * float2(_Eye.w, 1.0)) + _Fine.w + 31.0) - 4.5; // or it would be nine heads
        for (int n = 0; n < 9; n++)
        {
            float2 q = p + float2(0.0, (n + more) / 9.0 * _Nod.y);
            c += lerp(Up(q), Lock(q), _Nod.x);
        }
        return Eyes(c / 9.0, i.uv);
    }
    ENDCG
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Still
            ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Busy
            ENDCG }
        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Nod
            ENDCG }
    }
}
