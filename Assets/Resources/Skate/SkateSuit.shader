// Skaters, onlookers, lanterns and floes: every vertex says what colour it is, how shiny, and whose colour it takes.
Shader "Arena/SkateSuit"
{
    Properties
    {
        _Team ("The colour of the suit, or of the coat, as picked", Vector) = (1, 1, 1, 1)
        _Spot ("Where on the canal it is: s, x, and the way the canal goes there (sine, cosine)", Vector) = (0, 0, 0, 1)
        _Origin ("The same place on the map; w: how much it sways", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "SkateSuit.cginc"
            ENDCG
        }
    }
    Fallback "Diffuse"
}
