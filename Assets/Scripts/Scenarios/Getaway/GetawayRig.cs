using Pursuit.Sim;
using UnityEngine;

namespace Pursuit
{
    /// <summary>One car on screen: its body on four wheels, which steer and turn, and how it leans, dips and jumps.</summary>
    public sealed class GetawayRig
    {
        /// <summary>Where the wheels go: half as far apart, in front and behind, and how big they are.</summary>
        struct Under { public string Wheel; public float Wide, Front, Rear, Radius; }
        static Under Of(string what) => what switch
        {
            "Van" => new Under { Wheel = "VanWheel", Wide = 0.89f, Front = 1.60f, Rear = -1.55f, Radius = 0.34f },
            "Coupe" => new Under { Wheel = "Wheel", Wide = 0.83f, Front = 1.40f, Rear = -1.38f, Radius = 0.31f },
            "Robber" => new Under { Wheel = "RobberWheel", Wide = 0.89f, Front = 1.36f, Rear = -1.40f, Radius = 0.36f },
            _ => new Under { Wheel = "Wheel", Wide = 0.80f, Front = 1.32f, Rear = -1.31f, Radius = 0.31f },
        };

        public readonly Transform Root;
        readonly Transform tilt;
        readonly MeshRenderer body;
        readonly Transform[] wheels = new Transform[4];
        readonly MeshRenderer[] rims = new MeshRenderer[4];
        readonly Under under;
        readonly bool strong;

        /// <summary>Which way it is going to lean and how fast it's getting there, forwards and sideways; how far it has sunk into its springs.</summary>
        Vector2 leaning, swaying, before;
        float sunk, sinking, spun, kerb, pitch;
        bool known;

        public string What { get; }
        public Vector3 At => Root.position;

        public GetawayRig(string what, Transform parent)
        {
            What = what;
            under = Of(what);
            strong = what == "Police" || what == "Robber";
            Root = GetawayLook.Joint(what, parent);
            tilt = GetawayLook.Joint("Body", Root);
            body = GetawayLook.Part("Cars", what, tilt);
            Wheels(what, Root, wheels, rims);
        }

        public static void Wheels(string what, Transform parent, Transform[] joints, MeshRenderer[] shown)
        {
            var u = Of(what);
            for (int i = 0; i < 4; i++)
            {
                bool left = i % 2 == 0;
                var j = GetawayLook.Joint("Wheel", parent, new Vector3(left ? -u.Wide : u.Wide, u.Radius, i < 2 ? u.Front : u.Rear));
                j.localRotation = Quaternion.Euler(0f, left ? 180f : 0f, 0f);
                var r = GetawayLook.Part("Cars", u.Wheel, j);
                if (joints != null) { joints[i] = j; shown[i] = r; }
            }
        }

        public void Show(bool on) { if (Root.gameObject.activeSelf != on) Root.gameObject.SetActive(on); }

        /// <summary>Paint, lamps (head, brake, siren red and blue), the player's colour and how much of it glows, soot.</summary>
        public void Paint(Color own, Vector4 lamps, Color player = default, float glow = 0f, float soot = 0f, float added = 0f)
        {
            GetawayLook.Paint(body, own, lamps, player, glow, soot, added);
            foreach (var r in rims) GetawayLook.Paint(r, own, default, player, glow, 0f, added);
        }

        /// <summary>A bump on the springs: landing, a kerb, a ram.</summary>
        public void Bump(float hard) => sinking -= Mathf.Clamp(hard, -6f, 6f);
        public void Shove(Vector2 way, float yaw) => swaying += new Vector2(Vector2.Dot(way, Car.Nose(yaw)), Vector2.Dot(way, Car.Right(yaw)));

        /// <summary>A spot on it, in its own metres.</summary>
        public Vector3 Spot(float right, float up, float front) => Root.TransformPoint(new Vector3(right, up, front));
        public Vector3 Way => Root.forward;

        /// <summary>going: over the ground, and rising: upwards. flat: a tyre is gone. wild: added to how it lies, in degrees.</summary>
        public void Place(Vector2 at, float yaw, float high, Vector2 going, float rising, bool flying, float wheel, float flat, Vector2 wild, float dt)
        {
            Vector2 nose = Car.Nose(yaw), right = Car.Right(yaw);
            if (!known) { known = true; before = going; kerb = City.Kerb(at); }
            // What pushes a body about is how fast its speed changes.
            if (dt > 0.0001f)
            {
                Vector2 push = Vector2.ClampMagnitude((going - before) / dt, 60f), want = new Vector2(Vector2.Dot(push, nose), Vector2.Dot(push, right)) * (strong ? 0.0021f : 0.0030f);
                want = Vector2.ClampMagnitude(want, 0.12f);
                float step = Mathf.Min(dt, 0.033f);
                swaying += ((want - leaning) * 170f - swaying * 15f) * step;
                leaning += swaying * step;
                sinking += (-sunk * 210f - sinking * 13f) * step;
                sunk = Mathf.Clamp(sunk + sinking * step, -0.13f, 0.12f);
                kerb = Mathf.Lerp(kerb, high > 0.05f ? 0f : City.Kerb(at), 1f - Mathf.Exp(-22f * dt));
            }
            before = going;

            float forward = Vector2.Dot(going, nose), slope;
            if (flying) slope = Mathf.Clamp(Mathf.Atan2(rising, Mathf.Max(8f, Mathf.Abs(forward))) * 0.55f, -0.35f, 0.4f);
            else
            {
                float front = City.Ground(at + nose * 1.4f), back = City.Ground(at - nose * 1.4f);
                slope = Mathf.Abs(front - back) < 1.5f ? Mathf.Atan2(front - back, 2.8f) : 0f;
            }
            pitch = Mathf.Lerp(pitch, slope, dt <= 0f ? 1f : 1f - Mathf.Exp(-(flying ? 5f : 16f) * dt));
            float shiver = flat > 0f ? Mathf.Sin(spun * 1.3f) * 1.1f * Mathf.Clamp01(Mathf.Abs(forward) / 10f) : 0f;
            Root.SetPositionAndRotation(new Vector3(at.x, high + kerb, at.y), Quaternion.Euler(-pitch * Mathf.Rad2Deg + wild.x, yaw * Mathf.Rad2Deg, wild.y));
            tilt.localPosition = new Vector3(0f, sunk - (flat > 0f ? 0.05f : 0f), 0f);
            tilt.localRotation = Quaternion.Euler(-leaning.x * Mathf.Rad2Deg, 0f, leaning.y * Mathf.Rad2Deg + shiver);

            spun = Mathf.Repeat(spun + forward / under.Radius * dt, Mathf.PI * 2f * 60f);
            for (int i = 0; i < 4; i++)
            {
                bool left = i % 2 == 0;
                float steer = i < 2 ? wheel * Mathf.Rad2Deg : 0f, roll = spun * Mathf.Rad2Deg;
                wheels[i].localRotation = Quaternion.Euler(0f, steer + (left ? 180f : 0f), 0f) * Quaternion.Euler(left ? -roll : roll, 0f, 0f);
                wheels[i].localPosition = new Vector3(left ? -under.Wide : under.Wide, under.Radius - (flat > 0f ? 0.06f : 0f) - (flying ? 0.08f : 0f), i < 2 ? under.Front : under.Rear);
            }
        }
    }
}
