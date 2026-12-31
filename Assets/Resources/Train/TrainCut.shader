// What the intro does to a page once it's printed (_MainTex), by what TrainSolid wrote down for it (_Keys): see TrainCut.cs.
//     1   smears the train as it goes past the camera
//     2   lets the last carriage take the picture with it, and the next one comes from behind it
//     3   swings from one picture to the next, as quick as a whip
//     4   puts the title on the ground, under the train
Shader "Arena/Train Cut"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment frag
            #include "Train.cginc"

            sampler2D _MainTex, _Keys, _Kept, _Title;
            float4 _Do;      // which of them, two numbers for it, and how wide the picture is for its height
            float4 _Size;    // how many points _Keys has across and down, and a point of the screen in shares of the picture
            float4 _Eye, _Ahead, _Aside, _Above;             // the camera, and from the middle of the picture to its right and upper edge
            float4 _EyeWas, _AheadWas, _AsideWas, _AboveWas; // and as it was when the shutter opened. _EyeWas.w: how far the train came since
            float4 _Spot[9]; // where each letter is: left, bottom, width, height, in shares of the picture
            float4 _Cell[9]; // and the same on _Title

            #define RAIL -4.3
            // The paper's edge stays where it is
            #define RIM (float2(23.0 / 1080 / _Do.w, 23.0 / 1080))

            float4 Key(float2 uv) { return tex2Dlod(_Keys, float4((floor(uv * _Size.xy) + 0.5) / _Size.xy, 0, 0)); }
            half3 Page(float2 uv) { return tex2Dlod(_MainTex, float4(clamp(uv, RIM, 1 - RIM), 0, 0)).rgb; }

            // Where in the world a point of the picture is, and whether that's the train above that height
            float3 Place(float2 uv, float4 key) { float2 look = uv * 2 - 1; return _Eye.xyz + (key.g < 0.5 ? 900 : exp2(key.b)) * (_Ahead.xyz + _Aside.xyz * look.x + _Above.xyz * look.y); }
            float Aboard(float3 p, float4 key, float high) { return key.g > 0.5 && abs(p.x) < 1.9 && p.y > RAIL + high ? 1 : 0; }

            // How far what's seen there moved while the shutter was open. z: it's the train
            float3 Moved(float2 uv)
            {
                float4 key = Key(uv);
                float3 p = Place(uv, key);
                float train = Aboard(p, key, 0.02);
                p.z -= train * _EyeWas.w;
                p -= _EyeWas.xyz;
                float2 was = float2(dot(p, _AsideWas.xyz) / dot(_AsideWas.xyz, _AsideWas.xyz), dot(p, _AboveWas.xyz) / dot(_AboveWas.xyz, _AboveWas.xyz)) / max(dot(p, _AheadWas.xyz), 0.05);
                float2 go = uv - (was * 0.5 + 0.5);
                float far = length(go * float2(1, 1 / _Do.w));
                return float3(go * min(1, 0.16 / max(far, 1e-5)), train);
            }

            half3 Smeared(float2 uv, float jitter)
            {
                float3 go = Moved(uv);
                half3 own = Page(uv), sum = 0;
                float beside = 0; int k;
                if (go.z < 0.5)
                {
                    // What's just in front of or behind the train gets some of it, too
                    float most = 0;
                    for (k = -9; k <= 9; k++)
                    {
                        float off = k / 9.0 * 0.08;
                        float3 there = Moved(float2(uv.x + off, uv.y));
                        if (there.z > 0.5 && abs(there.x) * 0.5 > abs(off) && abs(there.x) > abs(most)) most = there.x;
                    }
                    if (most != 0) { beside = 1; go.xy = float2(most, 0); }
                }
                for (k = 0; k < 22; k++)
                {
                    float2 at = uv + go.xy * ((k + jitter) / 22 - 0.5);
                    half3 c = Page(at);
                    if (beside > 0.5) { float4 key = Key(at); c = lerp(own, c, Aboard(Place(at, key), key, 0.02)); }
                    sum += c;
                }
                return sum / 22;
            }

            // A picture goes on past its sides, turned round
            float Folded(float x) { x = (x - RIM.x) / (1 - 2 * RIM.x); return RIM.x + (1 - 2 * RIM.x) * abs(frac(x * 0.5 + 0.5) * 2 - 1); }

            half3 Wiped(float2 uv, float jitter)
            {
                half3 last = 0;
                for (int k = 0; k < 16; k++) last += tex2Dlod(_Kept, float4(float2(Folded(uv.x - _Do.z + ((k + jitter) / 16 - 0.5) * 0.12), uv.y), 0, 0)).rgb;
                return lerp(Page(uv), last / 16, saturate((uv.x - _Do.y) / 0.10 + 0.5));
            }

            half3 Whipped(float2 uv, float jitter)
            {
                half3 sum = 0;
                for (int k = 0; k < 32; k++) sum += Page(float2(Folded(uv.x + _Do.y + ((k + jitter) / 32 - 0.5) * _Do.z), uv.y));
                return sum / 32;
            }

            half3 Titled(float2 uv)
            {
                half3 c = Page(uv);
                float open = 0; int k;
                for (k = 0; k < 4; k++) { float2 at = uv + _Size.zw * (float2(k % 2, k / 2) - 0.5) * 0.5; float4 key = Key(at); open += 0.25 - 0.25 * Aboard(Place(at, key), key, 1.0); }
                for (k = 0; k < 9; k++)
                {
                    float2 on = (uv - _Spot[k].xy) / _Spot[k].zw;
                    half4 ink = tex2Dlod(_Title, float4(_Cell[k].xy + saturate(on) * _Cell[k].zw, 0, _Do.y));
                    c = lerp(c, ink.rgb, ink.a * open * step(0, min(min(on.x, on.y), min(1 - on.x, 1 - on.y))));
                }
                return c;
            }

            half4 frag(v2f_img i) : SV_Target
            {
                float2 in_ = min(i.uv, 1 - i.uv) - RIM;
                half3 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)).rgb;
                float jitter = Hash(float3(i.uv / _Size.zw, 3));
                if (min(in_.x, in_.y) > 0)
                {
                    if (_Do.x < 1.5) c = Smeared(i.uv, jitter);
                    else if (_Do.x < 2.5) c = Wiped(i.uv, jitter);
                    else if (_Do.x < 3.5) c = Whipped(i.uv, jitter);
                    else c = Titled(i.uv);
                }
                return half4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
