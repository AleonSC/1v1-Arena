// For the opening film's passing trains: smears them along the way they go, and nothing else. In every shot with a train, along the
// track is sideways on the screen. Run by PostFx before everything else, as HushBlur is.
Shader "Hidden/Arena/HushSmear"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex, _Source; // _Source: the picture as it was, for the second pass
    float4 _MainTex_TexelSize;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float _Smear; // how far a train gets while the picture is taken, as a share of the picture's width
    float4 _Eye, _Ahead, _Right, _Up; // the camera. The last two are as long as half the picture is wide and tall, a metre off
    float4 _Trains; // the middles of the two trains: x across and z along, for each
    float _Above; // 1: seen from above

    // A train of four cars, out from its middle: see car() in Art/Hush/station.py. Its low side is above the rails.
    #define HALF_WIDE 1.4
    #define HALF_LONG 24.4
    #define LOW -0.84
    #define HIGH 2.4

    float Inside(float3 p, float2 middle)
    {
        return abs(p.x - middle.x) < HALF_WIDE && abs(p.z - middle.y) < HALF_LONG && p.y > LOW && p.y < HIGH ? 1 : 0;
    }

    // 1 if the line of sight goes through that train at all.
    float Hit(float3 ray, float2 middle)
    {
        float3 by = 1 / (ray + 0.000001);
        float3 one = (float3(middle.x - HALF_WIDE, LOW, middle.y - HALF_LONG) - _Eye.xyz) * by;
        float3 two = (float3(middle.x + HALF_WIDE, HIGH, middle.y + HALF_LONG) - _Eye.xyz) * by;
        float3 enters = min(one, two), leaves = max(one, two);
        return max(max(enters.x, enters.y), enters.z) <= min(min(leaves.x, leaves.y), leaves.z) ? 1 : 0;
    }

    // 1 where the spot on the screen is a train.
    float Train(float2 uv)
    {
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
        #endif
        float2 n = uv * 2 - 1;
        float3 ray = _Ahead.xyz + _Right.xyz * n.x + _Up.xyz * n.y;
        // From above, what the film has cut away is still there in the depth: go by where the trains are. Nothing is in front of them.
        if (_Above > 0.5) return max(Hit(ray, _Trains.xy), Hit(ray, _Trains.zw));
        // From the side, by how far off it is: what shows through a window is not the train, and stays sharp.
        float3 p = _Eye.xyz + ray * LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture, float4(uv, 0, 0)));
        return max(Inside(p, _Trains.xy), Inside(p, _Trains.zw));
    }

    // What of the trains comes by each spot while the picture is taken, in big steps: their colour, weighted by how much of the time
    // they are there, and that share in the alpha, with 2 on top where the spot itself is a train.
    float4 fragSmear(v2f_img i) : SV_Target
    {
        float3 sum = 0;
        float share = 0;
        for (int k = -8; k <= 8; k++)
        {
            float2 uv = float2(saturate(i.uv.x + k / 16.0 * _Smear), i.uv.y);
            float train = Train(uv);
            sum += tex2Dlod(_MainTex, float4(uv, 0, 0)).rgb * train;
            share += train;
        }
        return float4(sum / 17, share / 17 + 2 * Train(i.uv));
    }

    // Smooths over the steps of the first pass, and lays that over the picture: what isn't a train shows through it, sharp.
    float4 fragOver(v2f_img i) : SV_Target
    {
        float wide = _MainTex_TexelSize.z, pixel = abs(_MainTex_TexelSize.x); // whole pixels only: the alphas mustn't run together
        float4 train = 0;
        for (int k = -4; k <= 4; k++)
        {
            float4 there = tex2Dlod(_MainTex, float4(i.uv.x + round(k / 24.0 * _Smear * wide) * pixel, i.uv.y, 0, 0));
            train += float4(there.rgb, there.a > 1.5 ? there.a - 2 : there.a);
        }
        train /= 9;
        float3 behind = tex2D(_Source, i.uv).rgb;
        if (tex2D(_MainTex, i.uv).a > 1.5)
        {
            // What is behind a spot of a train can't be seen: take what shows to either side of it.
            float3 sum = 0;
            float found = 0;
            for (int k = -8; k <= 8; k++)
            {
                float2 uv = float2(saturate(i.uv.x + round(k / 12.0 * _Smear * wide) * pixel), i.uv.y);
                float open = tex2Dlod(_MainTex, float4(uv, 0, 0)).a > 1.5 ? 0 : 1;
                sum += tex2Dlod(_Source, float4(uv, 0, 0)).rgb * open;
                found += open;
            }
            behind = found > 0 ? sum / found : train.rgb / max(train.a, 0.001);
        }
        return float4(train.rgb + (1 - train.a) * behind, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragSmear
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragOver
            ENDCG
        }
    }
}
