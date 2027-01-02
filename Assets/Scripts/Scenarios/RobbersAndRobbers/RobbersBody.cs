using Robbers.Sim;
using UnityEngine;

namespace Robbers
{
    /// <summary>
    /// A thief or a guard, put together from rigid pieces (Art/RobbersAndRobbers/pack.py, folk) and posed anew every picture from where the hands, feet,
    /// hips and chest are: knees and elbows follow. Ahead, left and up, in metres, before they are made as large as they are.
    /// </summary>
    public sealed class RobbersBody
    {
        struct Pose
        {
            public Vector3 Hip, Chest, LFoot, RFoot, LHand, RHand, LElbow, RElbow, Look;
            public float LHeel, RHeel;
            public static Pose Mix(in Pose a, in Pose b, float t) => new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), LFoot = Vector3.Lerp(a.LFoot, b.LFoot, t), RFoot = Vector3.Lerp(a.RFoot, b.RFoot, t), LHand = Vector3.Lerp(a.LHand, b.LHand, t),
                RHand = Vector3.Lerp(a.RHand, b.RHand, t), LElbow = Vector3.Lerp(a.LElbow, b.LElbow, t), RElbow = Vector3.Lerp(a.RElbow, b.RElbow, t), Look = Vector3.Lerp(a.Look, b.Look, t), LHeel = Mathf.Lerp(a.LHeel, b.LHeel, t), RHeel = Mathf.Lerp(a.RHeel, b.RHeel, t),
            };
        }

        readonly bool guard;
        readonly float size;
        readonly string name;
        readonly Transform root;
        readonly Prop trunk, head, sack, torch;
        readonly Prop[] thigh = new Prop[2], shin = new Prop[2], shoe = new Prop[2], arm = new Prop[2], fore = new Prop[2];
        Pose now;
        bool fresh = true;
        float phase, lift, tilt, sway;

        public Vector3 HandAt { get; private set; }
        /// <summary>Where the top of the head is.</summary>
        public Vector3 Top => root.localPosition + Vector3.up * (guard ? 2.25f : 2f);
        /// <summary>A foot has just come down: 1, or 2 when it runs.</summary>
        public int Stepped { get; private set; }

        public RobbersBody(Transform parent, int who)
        {
            guard = who > 1;
            size = guard ? 1.22f : 1.12f;
            name = who == 0 ? "Red " : who == 1 ? "Blue " : "Guard ";
            root = new GameObject(name + who).transform;
            root.SetParent(parent, false);
            int id = 60 + who * 70;
            Prop Part(string what, int n) => new Prop(root, what, id + n * 5, 1);
            trunk = Part(name + "trunk", 0); head = Part(name + "head", 1);
            for (int s = 0; s < 2; s++) { thigh[s] = Part(name + "thigh", 2 + s); shin[s] = Part(name + "shin", 2 + s); shoe[s] = Part(name + "shoe", 4 + s); arm[s] = Part(name + "arm", 6 + s); fore[s] = Part(name + "fore", 6 + s); }
            if (guard) torch = Part("Torch", 9); else sack = Part("Sack", 9);
        }

        public bool Shown { set => root.gameObject.SetActive(value); }
        public void Jump() => fresh = true;

        static Vector3 P(float ahead, float left, float up) => new Vector3(ahead, left, up);
        /// <summary>From that to Unity's own: right, up, ahead.</summary>
        static Vector3 L(Vector3 p) => new Vector3(-p.y, p.z, p.x);

        static Pose Stand => new Pose { Hip = P(0f, 0f, 0.74f), Chest = P(0.05f, 0f, 1.18f), LFoot = P(0.1f, 0.14f, 0f), RFoot = P(-0.1f, -0.14f, 0f), LHand = P(0.25f, 0.35f, 0.75f), RHand = P(0.25f, -0.35f, 0.75f), LElbow = P(-0.3f, 1f, -0.7f), RElbow = P(-0.3f, -1f, -0.7f) };

        /// <summary>One step after the other. far: half a step, high: how far the foot comes up, k: 0 to 1 a left and a right one.</summary>
        static void Walk(ref Pose p, float k, float far, float high, float mid = 0f)
        {
            for (int s = 0; s < 2; s++)
            {
                float t = Mathf.Repeat(k + s * 0.5f, 1f), x, z = 0f, heel = 0f;
                if (t < 0.55f) { x = Mathf.Lerp(far, -far, t / 0.55f); heel = Mathf.InverseLerp(0.38f, 0.55f, t) * 35f; }
                else { float u = (t - 0.55f) / 0.45f; x = Mathf.Lerp(-far, far, u * u * (3f - 2f * u)); z = high * Mathf.Sin(u * Mathf.PI); heel = Mathf.Lerp(50f, -20f, u); }
                var at = P(x + mid, s == 0 ? 0.13f : -0.13f, z);
                if (s == 0) { p.LFoot = at; p.LHeel = heel; } else { p.RFoot = at; p.RHeel = heel; }
            }
        }

        void March(float speed, float far, float dt)
        {
            float last = phase;
            phase = Mathf.Repeat(phase + speed / size / (2f * far / 0.55f) * dt, 1f);
            // Down comes one at 0, the other at a half
            Stepped = speed > 0.3f && (phase < last || last < 0.5f && phase >= 0.5f) ? 1 : 0;
        }

        // ---------------------------------------------------------------- what they are up to

        public void Thief(Game g, int who, Vector2 at, float yaw, float time, bool big, float dt)
        {
            var t = g.P[who];
            float speed = t.Vel.magnitude, wave = Mathf.Sin(time * 2.1f + who * 2f), load = Mathf.Clamp01(g.Load(who) / (float)Rules.Sack);
            var p = Stand;
            Stepped = 0;
            float up = 0f, lean = 0f, turn = 0f, haste = 16f;
            bool gasp = false;
            Vector3 low = P(-0.06f, 0f, 0.52f), ahead = P(0.12f, 0f, 0.94f);
            switch (t.Act)
            {
                case Act.Free when g.Over:
                    bool won = g.Winner == who;
                    p.LHand = won ? P(0.1f, 0.35f, 1.6f + 0.08f * wave) : P(0.32f, 0.1f, 1.0f); p.RHand = won ? P(0.1f, -0.35f, 1.6f - 0.08f * wave) : P(0.32f, -0.1f, 1.0f);
                    p.LElbow = P(0f, 1f, 0.2f); p.RElbow = P(0f, -1f, 0.2f); p.Look = P(0f, won ? -14f : 24f, 8f * wave);
                    if (won) up = 0.12f * Mathf.Abs(Mathf.Sin(time * 7f));
                    break;
                case Act.Free when speed > 0.25f && !big:
                {
                    float run = Mathf.InverseLerp(2.7f, 3.4f, speed), far = Mathf.Lerp(0.30f, 0.44f, run), beat = Mathf.Sin(phase * Mathf.PI * 4f);
                    March(speed, far, dt); if (Stepped > 0 && run > 0.5f) Stepped = 2;
                    p.Hip = Vector3.Lerp(P(-0.04f, 0f, 0.56f), P(0.02f, 0f, 0.66f), run) + P(0f, 0f, 0.03f * beat);
                    p.Chest = Vector3.Lerp(P(0.12f, 0f, 1.0f), P(0.22f, 0f, 1.07f), run) + P(0f, 0f, 0.03f * beat);
                    Walk(ref p, phase, far, Mathf.Lerp(0.32f, 0.26f, run));
                    float swing = Mathf.Cos(phase * Mathf.PI * 2f);
                    // On tiptoe with the paws up; running, the arms pump
                    p.LHand = Vector3.Lerp(P(0.44f, 0.17f, 1.02f + 0.07f * swing), P(0.14f - 0.34f * swing, 0.26f, 0.98f - 0.10f * swing), run);
                    p.RHand = Vector3.Lerp(P(0.44f, -0.17f, 1.02f - 0.07f * swing), P(0.14f + 0.34f * swing, -0.26f, 0.98f + 0.10f * swing), run);
                    p.Look = P(run > 0.5f ? 0f : 20f * Mathf.Sin(time * 1.7f), -10f, 0f);
                    haste = 40f;
                    break;
                }
                case Act.Free:
                    if (big)
                    {
                        March(speed, 0.28f, dt);
                        p.Hip = P(-0.06f, 0f, 0.66f); p.Chest = P(-0.10f, 0f, 1.10f);
                        if (speed > 0.25f) Walk(ref p, phase, 0.28f, 0.12f);
                        haste = 40f;
                    }
                    else
                    {
                        p.Hip = low; p.Chest = ahead; p.LFoot = P(0.20f, 0.16f, 0f); p.RFoot = P(-0.22f, -0.17f, 0f); p.RHeel = 35f;
                        p.LHand = P(0.34f, 0.26f, 0.86f); p.RHand = P(0.34f, -0.26f, 0.86f);
                        p.Look = P(38f * Mathf.Sin(time * 0.9f + who), -16f, 0f);
                    }
                    break;
                case Act.Shove:
                    float push = Mathf.Sin(Mathf.Clamp01(t.T / Rules.ShoveFor) * Mathf.PI);
                    p.Hip = P(0.02f, 0f, 0.66f); p.Chest = P(0.14f + 0.18f * push, 0f, 1.04f); p.LFoot = P(0.36f, 0.14f, 0f); p.RFoot = P(-0.42f, -0.15f, 0f); p.RHeel = 38f;
                    p.LHand = P(0.36f + 0.46f * push, 0.2f, 1.12f); p.RHand = P(0.36f + 0.46f * push, -0.22f, 1.10f); p.LElbow = P(0f, 1f, -0.2f); p.RElbow = P(0f, -1f, -0.2f); p.Look = P(0f, -20f, 0f);
                    haste = 45f;
                    break;
                case Act.Stumble:
                    float k = Mathf.Clamp01(t.T / 0.35f), off = Mathf.Clamp01((t.T - 0.35f) * 4f);
                    gasp = true;
                    p.Hip = P(0f, 0f, 0.72f); p.Chest = P(-0.08f, 0f, 1.16f); p.LFoot = P(0.46f * (1f - off) + 0.2f, 0.16f, 0.30f * (1f - off)); p.RFoot = P(0.1f, -0.16f, 0f); p.LHeel = -40f * (1f - off);
                    p.LHand = P(0.3f, 0.56f, 1.42f + 0.14f * Mathf.Sin(time * 26f)); p.RHand = P(0.12f, -0.6f, 1.42f - 0.14f * Mathf.Sin(time * 26f)); p.LElbow = P(0f, 1f, -0.4f); p.RElbow = P(0f, -1f, -0.4f);
                    lean = t.Buried ? -84f * k : -24f * k * (1f - 0.6f * off); up = t.Buried ? 0.12f * k : 0.05f;
                    haste = 30f;
                    break;
                case Act.Held:
                    // By the collar, and the legs run on in the air
                    gasp = true;
                    phase = Mathf.Repeat(phase + dt * 2.6f, 1f);
                    Walk(ref p, phase, 0.3f, 0.2f);
                    p.LHand = P(0.3f, 0.45f, 0.9f + 0.1f * Mathf.Sin(time * 20f)); p.RHand = P(0.3f, -0.45f, 0.9f - 0.1f * Mathf.Sin(time * 20f)); p.Look = P(30f * Mathf.Sin(time * 14f), 10f, 0f);
                    up = 0.42f * Mathf.Clamp01(t.T * 5f); lean = 12f; haste = 40f;
                    break;
                case Act.Flying:
                    gasp = true;
                    float f = Mathf.Clamp01(t.T / Rules.FlyFor);
                    up = 0.8f * (1f - f) + 9f * f * (1f - f); lean = -50f - 400f * f;
                    p.LHand = P(0.2f, 0.7f, 1.3f); p.RHand = P(0.2f, -0.7f, 1.3f); p.LFoot = P(0.35f, 0.3f, 0.15f); p.RFoot = P(-0.1f, -0.3f, 0.1f); p.LElbow = P(0f, 1f, 0f); p.RElbow = P(0f, -1f, 0f);
                    haste = 60f;
                    break;
                case Act.Dizzy:
                    // On the seat of the trousers, and the head goes round
                    p.Hip = P(-0.1f, 0f, 0.2f); p.Chest = P(-0.2f, 0f, 0.64f); p.LFoot = P(0.55f, 0.22f, 0.04f); p.RFoot = P(0.55f, -0.22f, 0.04f); p.LHeel = p.RHeel = -60f; p.LHand = P(-0.45f, 0.35f, 0.06f); p.RHand = P(-0.45f, -0.35f, 0.06f);
                    p.Look = P(20f * Mathf.Sin(time * 7f), 14f + 12f * Mathf.Cos(time * 7f), 16f * Mathf.Sin(time * 7f)); haste = 60f;
                    break;
            }
            if (t.Act == Act.Free && !g.Over)
            {
                if (big) { p.LHand = P(0.42f, 0.34f, 0.84f); p.RHand = P(0.42f, -0.34f, 0.84f); p.LElbow = P(0f, 1f, -0.4f); p.RElbow = P(0f, -1f, -0.4f); p.Look.y = -12f; }
                else if (t.Aiming) { p.RHand = P(-0.34f, -0.34f, 1.42f); p.RElbow = P(-0.4f, -1f, 0f); p.LHand = P(0.5f, 0.2f, 1.2f); p.Chest += P(-0.12f, 0f, 0.06f); p.Look = P(0f, -16f, 0f); }
                else if (t.Toss >= 0f && t.Toss < 0.3f) { p.RHand = P(0.62f, -0.1f, 1.1f); p.Chest += P(0.12f, 0f, 0f); haste = 40f; }
                else if (t.On >= 0)
                {
                    float fiddle = Mathf.Sin(time * 11f);
                    float high = t.On == Sim.Thief.Dial ? 0.98f : t.On == Sim.Thief.Pocket ? 1.0f : Mathf.Clamp(House.Pieces[t.On].High * 0.8f + 0.15f, 0.3f, 1.15f);
                    p.LHand = P(0.58f, 0.13f, high + 0.05f * fiddle); p.RHand = P(0.58f, -0.13f, high - 0.05f * fiddle); p.Look = P(t.On == Sim.Thief.Dial ? 60f : 0f, 8f, 0f);
                    if (speed < 0.25f && high < 0.7f) { p.Hip = P(-0.1f, 0f, 0.44f); p.Chest = P(0.18f, 0f, 0.78f); }
                }
            }
            head.Model = name + (gasp ? "gasp" : "head");
            Settle(p, at, yaw + turn, up, lean, haste, dt);
            // The richer, the rounder
            sack.Shown = !(t.Act == Act.Held || t.Act == Act.Flying || t.Act == Act.Dizzy);
            var trunkUp = (now.Chest - now.Hip).normalized;
            float round = big && load < 0.3f ? 0.5f : 0.55f + 0.75f * load;
            sway = Mathf.Lerp(sway, Mathf.Cos(phase * Mathf.PI * 2f) * Mathf.Min(1f, speed * 0.3f), dt * 10f);
            sack.Put(L(now.Chest - P(0.14f + 0.22f * round, 0.05f * sway, 0.02f + 0.06f * round)), Quaternion.Euler(-Mathf.Atan2(trunkUp.x, trunkUp.z) * Mathf.Rad2Deg * 0.5f, 0f, sway * 8f), round);
        }

        public void Guard(Sim.Guard g, Vector2 at, float yaw, float time, float dt)
        {
            var p = Stand;
            p.Hip = P(0f, 0f, 0.70f); p.Chest = P(0.03f, 0f, 1.18f);
            p.LHand = P(0.05f, 0.42f, 0.80f); p.RHand = P(0.44f, -0.24f, 0.98f);
            var aim = P(1f, 0f, -0.26f);
            float up = 0f, lean = 0f, haste = 14f, swing = Mathf.Cos(phase * Mathf.PI * 2f);
            Stepped = 0;
            bool walks = g.Speed > 0.25f, chase = g.Mode == Mode.Chase;
            if (walks)
            {
                float far = chase ? 0.42f : g.Mode == Mode.Go ? 0.34f : 0.26f;
                March(g.Speed, far, dt); if (Stepped > 0 && g.Speed > 2f) Stepped = 2;
                Walk(ref p, phase, far, chase ? 0.24f : 0.10f);
                p.Hip.z += 0.02f * Mathf.Sin(phase * Mathf.PI * 4f);
                p.LHand = chase ? P(0.42f, 0.34f, 1.4f + 0.1f * swing) : P(0.05f - 0.24f * swing, 0.40f, 0.80f);
                if (chase) { p.Chest.x = 0.16f; p.LElbow = P(0f, 1f, 0.2f); p.Look = P(0f, -14f, 0f); }
                haste = 40f;
            }
            else switch (g.Mode)
            {
                case Mode.Sleep:
                    p.Hip = P(-0.02f, 0f, 0.50f); p.Chest = P(-0.10f, 0f, 0.96f + 0.015f * Mathf.Sin(time * 1.6f)); p.LFoot = P(0.46f, 0.2f, 0f); p.RFoot = P(0.50f, -0.2f, 0f); p.LHand = P(0.16f, 0.06f, 0.74f); p.RHand = P(0.16f, -0.06f, 0.74f); p.Look = P(20f, 10f + 4f * Mathf.Sin(time * 1.6f), 14f);
                    break;
                case Mode.Wonder:
                    p.LHand = P(0.16f, 0.36f, 1.52f); p.LElbow = P(0f, 1f, 0.1f); p.Look = P(12f, -10f, 14f); up = 0.10f * Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(g.T / 0.25f) * Mathf.PI)); // he starts, and puts a hand to his ear
                    break;
                case Mode.Chase: p.LHand = P(0.5f, 0.2f, 1.45f); p.LElbow = P(0f, 1f, 0.2f); p.Look = P(0f, -16f, 0f); up = 0.22f * Mathf.Sin(Mathf.Clamp01(g.T / 0.3f) * Mathf.PI); haste = 30f; break;
                case Mode.Proud:
                    if (g.T < Rules.HeldFor) { p.RHand = P(0.62f, -0.08f, 1.52f); aim = P(0.3f, 0f, 1f); p.LHand = P(-0.02f, 0.4f, 0.84f); p.Look = P(0f, -8f, 0f); }
                    else { p.LHand = P(-0.05f, 0.34f, 0.82f); p.RHand = P(-0.05f, -0.34f, 0.82f); aim = P(0.2f, -0.2f, -1f); p.Look = P(0f, -14f + 8f * Mathf.Sin(time * 9f), 0f); }
                    haste = 25f;
                    break;
            }
            head.Model = name + (g.Mode == Mode.Sleep ? "doze" : "head");
            Settle(p, at, yaw, up, lean, haste, dt);
            torch.Shown = g.Mode != Mode.Sleep;
            torch.Put(L(now.RHand) + L(aim.normalized) * 0.10f, Quaternion.LookRotation(L(aim), Vector3.up));
        }

        // ---------------------------------------------------------------- putting it together

        void Settle(in Pose to, Vector2 at, float yaw, float up, float lean, float haste, float dt)
        {
            float k = fresh ? 1f : 1f - Mathf.Exp(-haste * dt);
            fresh = false;
            now = Pose.Mix(now, to, k);
            lift = Mathf.Lerp(lift, up, 1f - Mathf.Exp(-40f * dt));
            tilt = lean < -90f || tilt < -100f ? lean : Mathf.Lerp(tilt, lean, 1f - Mathf.Exp(-22f * dt));
            var turn = Quaternion.Euler(0f, 90f - yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f);
            // It leans and turns over about the middle when it flies
            Vector3 pivot = lean < -90f ? new Vector3(0f, 0.8f * size, 0f) : Vector3.zero;
            root.localPosition = new Vector3(at.x, lift, at.y) + pivot - turn * pivot;
            root.localRotation = turn;
            root.localScale = Vector3.one * size;

            Vector3 hip = L(now.Hip), top = L(now.Chest), spine = (top - hip).normalized, right = Vector3.right;
            var trunkTurn = Quaternion.LookRotation(Vector3.Cross(right, spine), spine);
            trunk.Put(hip, trunkTurn);
            float girth = guard ? 1.15f : 1f, chest = guard ? 1.25f : 1f, big = guard ? 1.05f : 1f;
            head.Put(top + spine * 0.16f + Vector3.up * (0.25f * big), Quaternion.Euler(now.Look.y - 10f, -now.Look.x, now.Look.z));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f; // left is -x here
                Vector3 h = hip + right * (side * 0.11f * girth), foot = L(s == 0 ? now.LFoot : now.RFoot);
                float heel = s == 0 ? now.LHeel : now.RHeel;
                Joint(h, foot + new Vector3(0f, 0.09f, 0f), 0.36f, new Vector3(side * 0.25f, 0.1f, 1f), out var knee, out var ankle);
                Limb(thigh[s], h, knee); Limb(shin[s], knee, ankle);
                shoe[s].Put(ankle, Quaternion.Euler(heel, side * 14f, 0f));
                Vector3 shoulder = top + right * (side * 0.22f * chest) - spine * 0.03f;
                Joint(shoulder, L(s == 0 ? now.LHand : now.RHand), 0.30f, L(s == 0 ? now.LElbow : now.RElbow), out var elbow, out var hand);
                Limb(arm[s], shoulder, elbow); Limb(fore[s], elbow, hand);
                if (s == 1) HandAt = root.localPosition + turn * (hand * size);
            }
        }

        static void Limb(Prop p, Vector3 a, Vector3 b) => p.Put(a, Quaternion.LookRotation(b - a, Vector3.up));

        /// <summary>The knee or elbow between a and c, bent towards hint. Both bones are as long.</summary>
        static void Joint(Vector3 a, Vector3 c, float bone, Vector3 hint, out Vector3 joint, out Vector3 end)
        {
            var d = c - a;
            float far = Mathf.Clamp(d.magnitude, 0.02f, bone * 1.998f);
            d = d.normalized;
            if (d == Vector3.zero) d = Vector3.down;
            end = a + d * far;
            joint = a + d * (far * 0.5f) + (hint - d * Vector3.Dot(hint, d)).normalized * Mathf.Sqrt(Mathf.Max(0f, bone * bone - far * far * 0.25f));
        }
    }
}
