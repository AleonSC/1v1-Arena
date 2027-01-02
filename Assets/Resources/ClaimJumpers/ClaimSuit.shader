// The astronauts: as ClaimSkin, bent by ClaimMiner.cs. All of it is in ClaimSkin.cginc.
Shader "Arena/Claim Suit"
{
    Properties { _MainTex ("Plates", 2D) = "gray" {} _Team ("Whose", Vector) = (1, 1, 1, 1) _State ("Flash, heat, lamps, jammed", Vector) = (0, 0, 1, 0) _More ("Full, thin", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #define BENT
            #include "ClaimSkin.cginc"
            ENDCG
        }
    }
    Fallback Off
}
