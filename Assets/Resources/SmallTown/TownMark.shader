// Flat on the ground: the shadow under whoever is too small to cast one, and where the giant's hand would come down. The giant's marks
// show faintly through whatever stands in front of them.
Shader "SmallTown/Mark"
{
    Properties
    {
        _Color ("Colour", Vector) = (0, 0, 0, 1)
        _Shape ("0 a soft spot, 1 an outline; half as wide, half as long; how round its corners are", Vector) = (0, 1, 1, 1)
        _Faint ("How much of it shows through things", Float) = 0
    }

    CGINCLUDE
    #pragma target 3.0
    #include "Town.cginc"
    float4 _Color, _Shape;
    float _Faint;

    struct v2f { float4 pos : SV_POSITION; float2 at : TEXCOORD0; };

    v2f vert(float4 vertex : POSITION)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(vertex);
        o.at = vertex.xz * 2.0 * (_Shape.yz + 0.6); // the quad is a little larger than what's drawn on it
        return o;
    }

    float4 Drawn(float2 p)
    {
        if (_Shape.x < 0.5) return float4(_Color.rgb, _Color.a * pow(saturate(1.0 - length(p / (_Shape.yz + 0.6))), 1.3));
        float2 q = abs(p) - _Shape.yz + _Shape.w;
        float far = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - _Shape.w, soft = max(fwidth(far), 0.02);
        float edge = 1.0 - smoothstep(0.06, 0.06 + soft * 1.5, abs(far)), fill = 1.0 - smoothstep(0.0, soft, far);
        return float4(_Color.rgb, _Color.a * max(edge, fill * 0.16));
    }
    ENDCG

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -2, -2

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { return Drawn(i.at); }
            ENDCG
        }

        Pass
        {
            ZTest Greater
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { float4 c = Drawn(i.at); return float4(c.rgb, c.a * _Faint); }
            ENDCG
        }
    }
    Fallback Off
}
