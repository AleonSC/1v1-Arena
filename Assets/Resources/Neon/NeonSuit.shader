// The two players: black suits with strips of light, bent by NeonBody.cs. SuitWay says which way the surface looks before it is
// bent, SuitMade how far it is to the nearest strip, what it is made of, and how open it is. Both cover the right half; the left one
// is its mirror image. _Flip -1 draws them upside down below the floor.
Shader "Arena/Neon Suit"
{
    Properties
    {
        _MainTex ("How far to a strip, made of, open", 2D) = "white" {}
        _Way ("Which way it looks", 2D) = "bump" {}
        _Team ("Whose", Vector) = (1, 1, 1, 1)
        _Parts ("Lit: left leg, right leg, left arm, right arm", Vector) = (1, 1, 1, 1)
        _State ("Lit: the rest; flash; there; heat", Vector) = (1, 0, 1, 0)
        _Struck ("Where it was hit, and how long ago", Vector) = (0, 0, 0, 9)
        _Flip ("Up or down", Float) = 1
        _Side ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull [_Side]
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Neon.cginc"
            sampler2D _MainTex, _Way;
            float4 _Team, _Parts, _State, _Struck;
            float _Flip;
            float4x4 _Bones[17], _Lies; // how it lies in its file
            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float2 bones : TEXCOORD1; float2 weight : TEXCOORD2; };
            struct v2f { float4 pos : SV_POSITION; float4 parts : COLOR; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float4 a : TEXCOORD2; float4 b : TEXCOORD3; float4 c : TEXCOORD4; };

            v2f vert(appdata v)
            {
                v2f o;
                int2 which = (int2)floor(v.bones * 32);
                float w = saturate(v.weight.x);
                float4x4 m = _Bones[which.x] * (1 - w) + _Bones[which.y] * w;
                float4 rest = mul(_Lies, v.vertex);
                float3 p = mul(m, rest).xyz;
                o.world = p;
                p.y *= _Flip;
                o.pos = mul(UNITY_MATRIX_VP, float4(p, 1));
                o.uv = v.uv; o.parts = v.color;
                // How it is turned here, and where it was before it was bent
                o.a = float4(m[0].xyz, rest.x); o.b = float4(m[1].xyz, rest.y); o.c = float4(m[2].xyz, rest.z);
                return o;
            }

            half4 frag(v2f i) : SV_Target
            {
                float t = _NeonClock.x;
                float3 p = i.world;
                clip(p.y + 0.02);
                // Comes and goes in little blocks, from the feet up
                float3 block = floor(p * 22);
                float there = _State.z * 1.35 - 0.12, scatter = Hash(block.xz + block.y * 7.7), at = saturate(p.y / 2.1) * 0.75 + scatter * 0.25, left = there - at;
                clip(left);

                half3 made = tex2D(_MainTex, i.uv).rgb;
                float3 own = tex2D(_Way, i.uv).xyz * 2 - 1;
                float3 rest = float3(i.a.w, i.b.w, i.c.w);
                own.x *= rest.x < 0 ? -1 : 1; // the picture is of the right half
                float3 n = normalize(float3(dot(i.a.xyz, own), dot(i.b.xyz, own), dot(i.c.xyz, own)));
                float3 eye = float3(_WorldSpaceCameraPos.x, _WorldSpaceCameraPos.y * _Flip, _WorldSpaceCameraPos.z) - p;
                eye = normalize(eye);
                half open = made.b, near = 1 - saturate(dot(n, eye)), glass = step(0.75, made.g), plate = step(0.25, made.g) * (1 - glass);
                half3 team = Pick(_Team.rgb);

                // Cloth is dull, plates are lacquered, the visor is a mirror
                half3 paint = lerp(half3(0.0085, 0.0095, 0.011), half3(0.022, 0.024, 0.028), plate);
                half weave = 1 - plate - glass;
                float2 tiny = Comb(rest.xy * 160).xy;
                paint *= 1 + weave * 0.8 * (dot(tiny, tiny) * 5 - 0.6);
                half gloss = lerp(0.10, 0.62, plate) + glass * 0.8;
                half3 back = Glance(p, reflect(-eye, n));
                half edge = near * near * near;
                half3 above = half3(0.55, 0.75, 0.9) * (saturate(n.y * 0.6 + 0.4) * 0.9 + 0.12) + Side(p.z) * saturate(0.5 - n.y * 0.5) * 0.8;
                half3 lamps = Lamps(p, n);
                half3 c = paint * (above * 2.4 + lamps * 5) * open;
                c += back * (0.035 + 0.55 * edge + 0.22 * glass) * gloss * open;
                half3 h = normalize(eye + float3(0.25, 0.9, -0.2 * sign(p.z)));
                c += half3(0.6, 0.8, 1) * (pow(saturate(dot(n, h)), lerp(14, 70, plate)) * lerp(0.018, 0.16, plate) + glass * pow(saturate(dot(n, h)), 200) * 1.2) * open;
                c += team * edge * (0.05 + 0.55 * near) * (0.4 + 0.6 * open); // stands out from the dark
                c += glass * team * (0.012 + 0.05 * pow(saturate(1 - abs(n.y - 0.15) * 2.2), 6));

                // The strips. A part that is out flickers for a moment and stays dark
                half rest_ = saturate(1 - dot(i.parts, 1));
                half lit = dot(i.parts, _Parts) + rest_ * _State.x;
                float far = (made.r - 0.5) * 0.048;
                float soft = max(fwidth(far) * 0.7, 0.0002);
                far -= clamp(length(_WorldSpaceCameraPos - i.world) * 0.0006 - 0.001, 0.0005, 0.005); // wider from afar, or they'd be lost
                half strip = saturate(0.5 - far / soft), hot = smoothstep(0.0005, -0.0045, far), halo = exp(-max(far, 0) * 170) * 0.13 + exp(-max(far, 0) * 48) * 0.050;
                half flow = 0.86 + 0.14 * sin(t * 3.1 - p.y * 5);
                half3 light = (team * (strip * 1.9 + halo * 1.7) + lerp(team, 1, 0.35) * hot * 1.1) * flow;
                c = lerp(c, 0, strip * 0.8) + light * lit + team * strip * 0.035;
                c += team * _State.w * (0.05 + 0.35 * edge + 1.5 * strip); // hands that have just caught one

                // A hit runs over the suit as a wave
                float run = _Struck.w, off = distance(p, _Struck.xyz), wave = exp(-pow((off - run * 3.4) * 7, 2)) * exp(-run * 2.6);
                half3 hurt = lerp(team, 1, 0.5);
                c += hurt * (wave * (0.5 + 2.4 * step(0.86, Hash(floor(p.xy * 40) + floor(p.z * 40) * 3.1 + floor(t * 24)))) + exp(-off * off * 30) * exp(-run * 6) * 4);
                c = lerp(c, half3(1.7, 1.8, 1.9) * (0.3 + 0.7 * near), saturate(_State.y));

                // Its rim burns while it comes together
                c += lerp(team, 1, 0.4) * smoothstep(0.09, 0.0, left) * step(_State.z, 0.999) * 5;
                return Out(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
