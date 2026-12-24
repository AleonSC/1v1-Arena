// Bloom + light shafts + colour grade + vignette + film grain (+ soft shade in corners, where asked for) for the Built-in render pipeline. Lives in Resources so it is
// always included in builds. Driven by PostFx.cs, which switches itself off if this can't run.
Shader "Hidden/Arena/Post"
{
    Properties { _MainTex ("Texture", 2D) = "black" {} }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;
    float _Threshold, _Bloom, _Vignette, _Saturation, _Contrast, _Rush;
    sampler2D _ShaftTex;
    UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
    float4 _Dark, _Light, _ShaftFrom; // _ShaftFrom: where the light is on screen, and how strong its rays are
    float _Grain, _Fringe, _ShaftStep;

    sampler2D _OccludeTex;
    float _Occlusion;
    float4 _View; // xy: half the view's size one metre ahead; zw: size of a pixel
    float4 _Step; // xy: direction to smooth in, one pixel long

    // Average of four bilinear taps, `r` texels out.
    half3 Box(float2 uv, float r)
    {
        float2 d = _MainTex_TexelSize.xy * r;
        half3 c = tex2D(_MainTex, uv + float2(-d.x, -d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(d.x, -d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(-d.x, d.y)).rgb;
        c += tex2D(_MainTex, uv + float2(d.x, d.y)).rgb;
        return c * 0.25;
    }

    half4 fragBright(v2f_img i) : SV_Target
    {
        half3 c = min(Box(i.uv, 1.0), 4.0);
        half peak = max(c.r, max(c.g, c.b));
        half knee = saturate((peak - _Threshold) / max(1.0 - _Threshold, 0.001));
        return half4(c * knee, 1.0);
    }

    half4 fragDown(v2f_img i) : SV_Target { return half4(Box(i.uv, 1.0), 1.0); }

    // Drawn additively onto the next larger level; each wider step counts a little less.
    half4 fragUp(v2f_img i) : SV_Target { return half4(Box(i.uv, 0.5) * 0.75, 1.0); }

    // Metres ahead of the camera.
    float Ahead(float2 uv) { return 1.0 / (_ZBufferParams.z * SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, uv) + _ZBufferParams.w); }

    // The middle of the depth pixel at a spot. The shading runs at half size, right where four of them meet.
    float2 Snap(float2 uv) { return (floor(uv / _View.zw + 0.25) + 0.5) * _View.zw; }
    float3 Spot(float2 uv, float z) { return float3((uv * 2.0 - 1.0) * _View.xy * z, z); }

    // How open each spot is: looks round it for things that rise above its surface within about half a metre.
    half4 fragOcclude(v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uv.y = 1.0 - uv.y;
        #endif
        uv = Snap(uv);
        float z = Ahead(uv);
        if (z > 90.0) return half4(1.0, 1.0, 1.0, 1.0);
        float3 p = Spot(uv, z);
        float2 e = _View.zw;
        float zl = Ahead(uv - float2(e.x, 0.0)), zr = Ahead(uv + float2(e.x, 0.0)), zd = Ahead(uv - float2(0.0, e.y)), zu = Ahead(uv + float2(0.0, e.y));
        float3 across = abs(zr - z) < abs(z - zl) ? Spot(uv + float2(e.x, 0.0), zr) - p : p - Spot(uv - float2(e.x, 0.0), zl);
        float3 up = abs(zu - z) < abs(z - zd) ? Spot(uv + float2(0.0, e.y), zu) - p : p - Spot(uv - float2(0.0, e.y), zd);
        float3 n = normalize(cross(up, across)); // towards the camera
        if (dot(n, p) > 0.0) n = -n;

        float turn = frac(52.9829189 * frac(dot(floor(uv / e * 0.5), float2(0.06711056, 0.00583715)))) * 6.2831853;
        float reach = min(0.6 / (z * _View.y * 2.0), 0.16);
        float sum = 0.0;
        for (int k = 0; k < 12; k++)
        {
            float a = turn + float(k) * 2.39996, r = (float(k) + 0.6) / 12.0;
            float2 at = Snap(uv + float2(cos(a) * _View.y / _View.x, sin(a)) * r * reach);
            float3 v = Spot(at, Ahead(at)) - p;
            float far2 = dot(v, v);
            sum += max(0.0, dot(v, n) - 0.012 - z * 0.0015) / (far2 + 0.02) * saturate(1.0 - far2 / 0.6);
        }
        float open = saturate(1.0 - sum * 0.095);
        open = lerp(open * open, 1.0, saturate(z / 60.0 - 0.35));
        return half4(open, open, open, 1.0);
    }

    // Blurs the grain away, but not across edges.
    half4 fragSmooth(v2f_img i) : SV_Target
    {
        float z = Ahead(Snap(i.uv)), sum = tex2D(_MainTex, i.uv).r, all = 1.0;
        for (int k = 1; k < 4; k++)
        {
            for (int s = -1; s < 2; s += 2)
            {
                float2 at = i.uv + _Step.xy * float(k * s);
                float w = saturate(1.0 - abs(Ahead(Snap(at)) - z) / (0.02 + z * 0.025));
                sum += tex2D(_MainTex, at).r * w;
                all += w;
            }
        }
        sum /= all;
        return half4(sum, sum, sum, 1.0);
    }

    // Light shafts: what's left of the bright sky once everything in front of it is cut out...
    half4 fragSky(v2f_img i) : SV_Target
    {
        float open = Linear01Depth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv)) > 0.6 ? 1.0 : 0.0;
        float2 away = (i.uv - _ShaftFrom.xy) * float2(_ScreenParams.x / _ScreenParams.y, 1.0);
        half3 c = min(Box(i.uv, 1.0), 2.0) * open;
        half2 rim = saturate(min(i.uv, 1.0 - i.uv) * 12.0); // fades out at the screen's edge rather than being cut off
        return half4(c * saturate(1.0 - length(away) * 1.1) * rim.x * rim.y, 1.0);
    }

    // ...smeared away from the light. Done twice, the second time to fill in between the first one's samples.
    half4 fragShafts(v2f_img i) : SV_Target
    {
        float2 d = (_ShaftFrom.xy - i.uv) * _ShaftStep;
        half3 c = 0.0;
        half w = 1.0, sum = 0.0;
        for (int k = 0; k < 8; k++)
        {
            c += tex2D(_MainTex, i.uv + d * k).rgb * w;
            sum += w;
            w *= 0.9;
        }
        return half4(c / sum, 1.0);
    }

    half4 fragFinal(v2f_img i) : SV_Target
    {
        float2 uvBloom = i.uv;
        #if UNITY_UV_STARTS_AT_TOP
        if (_MainTex_TexelSize.y < 0.0) uvBloom.y = 1.0 - uvBloom.y; // MSAA on Direct3D flips the source
        #endif
        half3 c = tex2D(_MainTex, i.uv).rgb;
        if (_Fringe > 0.0)
        {
            // Red and blue drift apart towards the edges.
            float2 split = (i.uv - 0.5) * dot(i.uv - 0.5, i.uv - 0.5) * _Fringe * 0.06;
            c.r = tex2D(_MainTex, i.uv + split).r;
            c.b = tex2D(_MainTex, i.uv - split).b;
        }
        if (_Rush > 0.0)
        {
            // Smear outwards, more towards the edges, so the road ahead stays sharp.
            float2 away = i.uv - 0.5;
            float2 pull = away * dot(away, away) * _Rush * 0.045;
            c += tex2D(_MainTex, i.uv - pull).rgb;
            c += tex2D(_MainTex, i.uv - pull * 2.0).rgb;
            c += tex2D(_MainTex, i.uv - pull * 3.0).rgb;
            c += tex2D(_MainTex, i.uv - pull * 4.0).rgb;
            c *= 0.2;
        }
        if (_Occlusion > 0.0)
        {
            half lit = dot(c, half3(0.299, 0.587, 0.114));
            c *= lerp(1.0, tex2D(_OccludeTex, uvBloom).r, _Occlusion * (1.0 - 0.45 * saturate(lit * 1.3))); // less in full sun
        }
        half3 b = tex2D(_BloomTex, uvBloom).rgb * _Bloom;
        c += b * (1.0 - saturate(c) * 0.6); // softer on already-bright pixels, so colours don't wash out
        c += tex2D(_ShaftTex, uvBloom).rgb * _ShaftFrom.z * (1.0 - saturate(c) * 0.7);

        half grey = dot(c, half3(0.299, 0.587, 0.114));
        c = lerp(half3(grey, grey, grey), c, _Saturation);
        half3 s = saturate(c);
        c = lerp(c, s * s * (3.0 - 2.0 * s), _Contrast);
        c *= lerp(_Dark.rgb, _Light.rgb, smoothstep(0.0, 0.55, dot(saturate(c), half3(0.299, 0.587, 0.114))));

        float2 v = i.uv - 0.5;
        c *= 1.0 - _Vignette * smoothstep(0.12, 0.62, dot(v, v) * 1.3);
        float2 speck = floor(i.uv * _ScreenParams.xy * 0.75);
        c += (frac(sin(dot(speck + frac(_Time.y * 7.0) * 61.0, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * _Grain * (1.0 - saturate(c) * 0.7);
        return half4(c, 1.0);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBright
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragDown
            ENDCG }

        Pass { Blend One One
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragUp
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragFinal
            #pragma target 3.0
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragSky
            ENDCG }

        Pass { CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragShafts
            #pragma target 3.0
            ENDCG }

        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragOcclude
            ENDCG }

        Pass { CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment fragSmooth
            ENDCG }
    }
    Fallback Off
}
