// Everything in the store of Floor Model, laid out of pieces of wood. ShowLook.cs writes the corners.
// Colour: what it is made of (ShowWoods.cs), which part of the thing, which thing. uv0: where it is on the thing, uv1: which way it faces there, and in both w where the thing stands.
Shader "Arena/Show Inlay"
{
    // Without this Unity doesn't know that the material uses these pictures, and the clean-up between two games unloads the grain
    Properties { _Woods ("", 2D) = "white" {} _Grain ("", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Inlay.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 uv : TEXCOORD0; float4 more : TEXCOORD1; };
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float3 own : TEXCOORD2; float3 way : TEXCOORD3; float2 stands : TEXCOORD4; };

            v2f vert(appdata v)
            {
                v2f o;
                o.world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1.0)).xyz;
                o.pos = mul(UNITY_MATRIX_VP, float4(o.world, 1.0));
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color; o.own = v.uv.xyz; o.way = v.more.xyz; o.stands = float2(v.uv.w, v.more.w);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float role = floor(i.color.r * 255.0 + 0.5), part = floor(i.color.g * 255.0 + 0.5), thing = floor(i.color.b * 255.0 + 0.5);
                float3 n = normalize(i.normal), side = abs(i.way);
                float dist = length(i.world - _WorldSpaceCameraPos), foot = sqrt(max(length(cross(ddx(i.world), ddy(i.world))), 1e-9));
                float light = dot(n, float3(0.521, 0.710, 0.474)), tone = light < 0.18 ? 0.0 : light < 0.70 ? 1.0 : 2.0;
                // Whatever is between the camera and whoever it looks at goes: small things as a whole, large ones where they are in the way
                if (_See.w > 0.0 && thing > 59.5 && thing < 149.5)
                {
                    float3 to = _See.xyz - _WorldSpaceCameraPos, p = i.world - _WorldSpaceCameraPos;
                    float far = length(to), along = dot(p, to) / far;
                    float2 line2 = to.xz / max(length(to.xz), 0.01), c = i.stands - _WorldSpaceCameraPos.xz;
                    float ahead = dot(c, line2), beside = abs(c.x * line2.y - c.y * line2.x);
                    if (ahead > -0.5 && ahead < length(to.xz) - 0.75 && beside < _See.w * 0.9) discard;
                    if (length(p) < 1.35 || along < far - 0.75 && length(p - to * (along / far)) < _See.w * (0.35 + 0.65 * saturate(along / far))) discard;
                }

                float2 b = float2(i.world.x + i.world.z, i.world.z - i.world.x) * 0.7071 / 0.255, soft = fwidth(b), at;
                float id, turn, flat = 0.0, blur = 0.0;

                if (role < 0.5) // the floor: herringbone
                {
                    float2 c = floor(b);
                    float r = c.x - c.y; r -= 8.0 * floor(r / 8.0);
                    float along = step(r, 3.5);
                    c = along > 0.5 ? float2(c.x - r, c.y) : float2(c.x, c.y - 7.0 + r);
                    id = Hash3(float3(c + 200.0, along * 7.0 + 1.0));
                    at = along > 0.5 ? b * 0.255 : b.yx * 0.255;
                    turn = 0.0; flat = 1.0; tone = 1.0;
                    blur = saturate(max(soft.x, soft.y) * 1.8 - 0.25);
                    role = blur > 0.98 ? 58.0 : 57.0 + floor(id * 3.999);
                }
                else if (role < 2.5) // walls: tall sheets, every second one turned over. The ceiling: boards
                {
                    float along = side.x > 0.5 ? i.world.z : i.world.x, up = i.world.y;
                    if (side.y > 0.5) { along = i.world.z; up = i.world.x; }
                    float2 c = float2(floor(along / (role < 1.5 ? 1.1 : 0.52)), side.y > 0.5 ? floor(up / 4.0) : step(1.0, up));
                    id = Hash3(float3(c + 100.0, side.x * 3.0 + side.y * 5.0 + role + thing));
                    at = float2(up, along);
                    float other = c.x - 2.0 * floor(c.x / 2.0);
                    turn = 0.06 * (other * 2.0 - 1.0); flat = 1.0; tone = min(tone, 1.0);
                    role = (role < 1.5 ? 61.0 : 63.0) + other;
                }
                else
                {
                    float axis = side.x > side.y && side.x > side.z ? 0.0 : side.y > side.z ? 1.0 : 2.0;
                    at = axis < 0.5 ? i.own.zy : axis < 1.5 ? i.own.xz : i.own.xy;
                    id = Hash3(float3(part * 3.0 + 1.0, thing * 5.0 + 2.0, axis * 11.0 + tone * 37.0 + role));
                    turn = (Hash1(id * 71.0) - 0.5) * 0.9 + step(0.5, Hash1(part * 1.7 + thing * 0.31 + role)) * 1.5708;
                }

                // The lights go out piece by piece
                float on = step(Hash1(id * 41.3 + 0.7), _Room.x - 0.001), lit = on > 0.5 ? 0.0 : Lit(i.world, n), air = on + lit > 0.5 ? 0.0 : Air(i.world);
                float row = on > 0.5 ? 8.0 + tone : lit > 0.5 ? 3.0 : air > 0.5 ? 4.0 + tone : tone;
                id = frac(id + lit * 0.37 + air * 0.21);
                float3 c = Veneer(role, row, at, turn, id, dist, foot);

                // Through the guard's eyes the dark is dark. Signs and lamps shine by themselves
                bool shines = role > 6.5 && role < 8.5 || role > 47.5 && role < 48.5;
                if (shines) c *= 1.15;
                else if (lit > 0.5) c *= lerp(1.10, 0.72, saturate(length(i.world - _TorchAt.xyz) / _TorchUp.w));
                else if (on < 0.5) c *= _TorchMore.z > 0.5 ? lerp(0.62, 0.17, smoothstep(1.2, 9.0, dist)) : 0.94;

                float piece = flat > 0.5 ? 0.02 + 0.30 * lerp(id, 0.5, blur) : 0.36 + 0.64 * id;
                return InlayOut(c, piece);
            }
            ENDCG
        }
    }
}
