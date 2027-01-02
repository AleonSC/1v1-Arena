using UnityEngine;

namespace Bull
{
    /// <summary>
    /// A cowboy, put together from rigid pieces (Art/TinBull/pack.py, rider) and posed anew every picture from where the hands and feet are:
    /// elbows and knees follow. They look along x; y is up, their right hand is on the side of the audience, and 0 is where their hips are.
    /// </summary>
    public sealed class BullRider
    {
        public struct Pose
        {
            /// <summary>The right one, nearer to the audience, first.</summary>
            public Vector3 Hip, RHand, LHand, RFoot, LFoot, Knee;
            /// <summary>Forwards; over to the audience; where they look, to the audience, and down. Degrees.</summary>
            public float Lean, Side, Look, Nod;
            public float Hat;
            public bool Open;

            public static Pose Mix(in Pose a, in Pose b, float t)
            {
                Vector3 V(Vector3 x, Vector3 y) => Vector3.LerpUnclamped(x, y, t); float F(float x, float y) => x + (y - x) * t;
                return new Pose { Hip = V(a.Hip, b.Hip), RHand = V(a.RHand, b.RHand), LHand = V(a.LHand, b.LHand), RFoot = V(a.RFoot, b.RFoot), LFoot = V(a.LFoot, b.LFoot), Knee = V(a.Knee, b.Knee), Lean = F(a.Lean, b.Lean), Side = F(a.Side, b.Side), Look = F(a.Look, b.Look), Nod = F(a.Nod, b.Nod), Hat = F(a.Hat, b.Hat), Open = b.Open };
            }
        }

        const float Thigh = 0.44f, Shin = 0.43f, Arm = 0.31f, Fore = 0.30f;
        readonly Transform home, root;
        readonly Prop trunk, face, mouth, hat;
        readonly Prop[] arm = new Prop[2], fore = new Prop[2], thigh = new Prop[2], shin = new Prop[2], boot = new Prop[2];
        Pose now;
        bool fresh = true;
        // A hat that has come off
        bool off; Vector3 hatAt, hatGoes; float hatSpin, hatFloor;

        public BullRider(Transform parent, Color hue)
        {
            home = parent;
            root = new GameObject("Rider").transform;
            root.SetParent(parent, false);
            trunk = new Prop(root, "Trunk"); face = new Prop(root, "Face"); mouth = new Prop(face.At, "Mouth", false); hat = new Prop(face.At, "Hat");
            for (int s = 0; s < 2; s++)
            {
                string side = s == 0 ? " right" : " left";
                arm[s] = new Prop(root, "Arm"); fore[s] = new Prop(root, "Fore"); thigh[s] = new Prop(root, "Thigh" + side); shin[s] = new Prop(root, "Shin" + side); boot[s] = new Prop(root, "Boot");
                arm[s].Hue = hue; fore[s].Hue = hue;
            }
            trunk.Hue = hue; hat.Hue = hue;
        }

        public void Jump() => fresh = true;
        public Vector3 Middle => root.position;

        /// <summary>Their hat goes its own way, down to that height. It is back on with the next On().</summary>
        public void Lose(Vector3 goes, float floor)
        {
            if (off) return;
            off = true;
            var at = hat.At.position;
            hat.At.SetParent(home, false);
            hatAt = at; hatGoes = goes; hatFloor = floor; hatSpin = 0f;
        }
        public void On() { if (!off) return; off = false; hat.At.SetParent(face.At, false); }

        /// <summary>on: what they sit on, or null for the stage. haste: how fast they get from one pose to the next.</summary>
        public void Show(Transform on, Vector3 at, Quaternion turn, float size, in Pose to, float haste, float dt)
        {
            root.SetParent(on != null ? on : home, false);
            root.localPosition = at; root.localRotation = turn; root.localScale = Vector3.one * size;
            now = fresh ? to : Pose.Mix(now, to, 1f - Mathf.Exp(-haste * dt));
            fresh = false;

            var r = Quaternion.AngleAxis(now.Side, Vector3.right) * Quaternion.AngleAxis(-now.Lean, Vector3.forward);
            Vector3 Of(float x, float y, float z) => now.Hip + r * new Vector3(x, y, z);
            trunk.Put(now.Hip, r);
            face.Put(Of(0.03f, 0.76f, 0f), r * Quaternion.AngleAxis(now.Lean * 0.6f, Vector3.forward) * Quaternion.AngleAxis(now.Look, Vector3.up) * Quaternion.AngleAxis(-now.Nod, Vector3.forward));
            mouth.Shown = now.Open;
            if (!off) hat.Put(new Vector3(-0.01f, 0.06f + 0.10f * now.Hat, 0f), Quaternion.AngleAxis(7f + 29f * now.Hat, Vector3.forward));
            else
            {
                hatGoes.y = Mathf.Max(hatGoes.y - 6f * dt, -1.6f); hatGoes.x *= Mathf.Exp(-0.5f * dt);
                bool lies = hatAt.y <= hatFloor;
                if (!lies) { hatAt += hatGoes * dt; hatSpin += dt; }
                float sway = lies ? 0f : Mathf.Sin(hatSpin * 5f);
                hat.Put(hatAt + new Vector3(0.18f * sway, 0f, 0f), Quaternion.AngleAxis(hatSpin * 150f, Vector3.up) * Quaternion.AngleAxis(22f * sway, Vector3.forward), size);
            }
            for (int s = 0; s < 2; s++)
            {
                float z = s == 0 ? -1f : 1f;
                Vector3 shoulder = Of(0f, 0.5f, 0.2f * z), hip = Of(0f, 0f, 0.11f * z);
                Joint(shoulder, s == 0 ? now.RHand : now.LHand, Arm, Fore, r * new Vector3(-0.4f, -0.5f, 0.8f * z), out var elbow, out var hand);
                arm[s].Put(shoulder, Prop.Along(elbow - shoulder, Vector3.right)); fore[s].Put(elbow, Prop.Along(hand - elbow, Vector3.right));
                Joint(hip, s == 0 ? now.RFoot : now.LFoot, Thigh, Shin, new Vector3(now.Knee.x, now.Knee.y, now.Knee.z * z), out var knee, out var ankle);
                thigh[s].Put(hip, Prop.Along(knee - hip, Vector3.right)); shin[s].Put(knee, Prop.Along(ankle - knee, Vector3.right));
                var shaft = (knee - ankle).normalized;
                boot[s].Put(ankle, Prop.Along((shaft + (shaft.y > 0f ? Vector3.up * 0.8f : Vector3.zero)).normalized, new Vector3(1f, shaft.y < 0f ? 0.8f : -0.1f, 0.25f * z)));
            }
        }

        /// <summary>The knee or elbow between a and c, bent towards hint.</summary>
        static void Joint(Vector3 a, Vector3 c, float first, float second, Vector3 hint, out Vector3 joint, out Vector3 end)
        {
            var d = c - a;
            float far = Mathf.Clamp(d.magnitude, 0.1f, (first + second) * 0.995f);
            d = d.normalized;
            if (d == Vector3.zero) d = Vector3.down;
            end = a + d * far;
            float along = (first * first - second * second + far * far) / (2f * far);
            joint = a + d * along + (hint - d * Vector3.Dot(hint, d)).normalized * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
        }
    }
}
