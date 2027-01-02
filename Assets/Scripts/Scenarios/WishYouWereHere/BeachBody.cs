using Beach.Sim;
using UnityEngine;

namespace Beach
{
    /// <summary>
    /// One of the two, put together from rigid pieces (Art/WishYouWereHere/pack.py, folk) and posed anew every picture from where the hands, feet, hips and
    /// chest are: knees and elbows follow. Ahead, left and up, in metres, before they are made as large as they are. It also knows where
    /// what they carry is.
    /// </summary>
    public sealed class BeachBody
    {
        struct Pose
        {
            public Vector3 Hip, Chest, LFoot, RFoot, LHand, RHand, LElbow, RElbow, Look, Aim, Load;
            public float LHeel, RHeel, Twist, Tip;
            public static Pose Mix(in Pose a, in Pose b, float t) => new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), LFoot = Vector3.Lerp(a.LFoot, b.LFoot, t), RFoot = Vector3.Lerp(a.RFoot, b.RFoot, t), LHand = Vector3.Lerp(a.LHand, b.LHand, t),
                RHand = Vector3.Lerp(a.RHand, b.RHand, t), LElbow = Vector3.Lerp(a.LElbow, b.LElbow, t), RElbow = Vector3.Lerp(a.RElbow, b.RElbow, t), Look = Vector3.Lerp(a.Look, b.Look, t), Aim = Vector3.Lerp(a.Aim, b.Aim, t),
                Load = Vector3.Lerp(a.Load, b.Load, t), LHeel = Mathf.Lerp(a.LHeel, b.LHeel, t), RHeel = Mathf.Lerp(a.RHeel, b.RHeel, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t), Tip = Mathf.Lerp(a.Tip, b.Tip, t),
            };
        }

        /// <summary>How something is carried.</summary>
        public enum Hold { None, Hangs, Arms, Pushed }
        /// <summary>Hold; how high its handle is, or for what is in both arms how far its middle is from its foot; how far it reaches to the side, and ahead.</summary>
        public struct Grip { public Hold How; public float High, Wide, Deep; public Grip(Hold how, float high, float wide, float deep) { How = how; High = high; Wide = wide; Deep = deep; } }
        public static readonly Grip[] Grips =
        {
            new Grip(Hold.Hangs, 0.27f, 0.12f, 0.2f), new Grip(Hold.Hangs, 0.46f, 0.2f, 0.2f), new Grip(Hold.Arms, 0.18f, 0.20f, 0.22f), new Grip(Hold.Hangs, 0.55f, 0.2f, 0.2f), new Grip(Hold.Hangs, 0.40f, 0.12f, 0.25f),
            new Grip(Hold.Arms, 0.17f, 0.20f, 0.18f), new Grip(Hold.Arms, 0.28f, 0.24f, 0.18f), new Grip(Hold.Arms, 0.24f, 0.33f, 0.24f), new Grip(Hold.Arms, 0.22f, 0.41f, 0.22f), new Grip(Hold.Pushed, 0.56f, 0.25f, 0.95f), new Grip(Hold.Pushed, 0.55f, 0.45f, 0.50f),
        };

        public const float Size = 1.15f;
        const float Thigh = 0.415f, Fore = 0.2475f;

        readonly Transform root;
        readonly Prop trunk, face, hair, shades, paddle;
        readonly Prop[] thigh = new Prop[2], shin = new Prop[2], foot = new Prop[2], arm = new Prop[2], fore = new Prop[2];
        Pose now;
        bool fresh = true;
        float phase, lift, tilt;
        Quaternion turn = Quaternion.identity;

        /// <summary>Where the top of the head is.</summary>
        public Vector3 Top => root.localPosition + Vector3.up * (2.05f * Size);
        /// <summary>A foot has just come down.</summary>
        public bool Stepped { get; private set; }
        /// <summary>What they carry: where its foot is, and how it is turned.</summary>
        public Vector3 LoadAt { get; private set; }
        public Quaternion LoadTurn { get; private set; } = Quaternion.identity;

        public BeachBody(Transform parent, int who)
        {
            string name = who == 0 ? "Red " : "Blue ";
            root = new GameObject(name).transform;
            root.SetParent(parent, false);
            trunk = new Prop(root, name + "trunk"); face = new Prop(root, "Face laugh"); hair = new Prop(root, "Hair"); shades = new Prop(root, name + "shades"); paddle = new Prop(root, name + "paddle");
            for (int s = 0; s < 2; s++) { thigh[s] = new Prop(root, "Thigh"); shin[s] = new Prop(root, "Shin"); foot[s] = new Prop(root, "Foot"); arm[s] = new Prop(root, "Arm"); fore[s] = new Prop(root, s == 0 ? "Fore left" : "Fore right"); }
        }

        public void Jump() => fresh = true;

        static Vector3 P(float ahead, float left, float up) => new Vector3(ahead, left, up);
        /// <summary>From that to Unity's own: right, up, ahead.</summary>
        static Vector3 L(Vector3 p) => new Vector3(-p.y, p.z, p.x);

        static Pose Stand => new Pose
        {
            Hip = P(0f, 0f, 0.90f), Chest = P(0.02f, 0f, 1.30f), LFoot = P(0.04f, 0.13f, 0f), RFoot = P(-0.04f, -0.13f, 0f), LHand = P(0.08f, 0.27f, 0.90f), RHand = P(0.22f, -0.27f, 1.12f), LElbow = P(-0.6f, 1f, 0f), RElbow = P(-0.6f, -1f, 0f),
            Aim = P(0.35f, -0.1f, 1f), Load = P(0.45f, 0f, 0.5f),
        };

        /// <summary>One step after the other. far: half a step, high: how far the foot comes up, k: 0 to 1 a left and a right one.</summary>
        static void Walk(ref Pose p, float k, float far, float high, float mid = 0f)
        {
            for (int s = 0; s < 2; s++)
            {
                float t = Mathf.Repeat(k + s * 0.5f, 1f), x, z = 0f, heel = 0f;
                if (t < 0.55f) { x = Mathf.Lerp(far, -far, t / 0.55f); heel = Mathf.InverseLerp(0.36f, 0.55f, t) * 45f; }
                else { float u = (t - 0.55f) / 0.45f; x = Mathf.Lerp(-far, far, u * u * (3f - 2f * u)); z = high * Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI); heel = Mathf.Lerp(60f, -18f, u); }
                var at = P(x + mid, s == 0 ? 0.10f : -0.10f, z);
                if (s == 0) { p.LFoot = at; p.LHeel = heel; } else { p.RFoot = at; p.RHeel = heel; }
            }
        }

        void March(float speed, float far, float dt)
        {
            float last = phase;
            phase = Mathf.Repeat(phase + speed / Size / (2f * far / 0.55f) * dt, 1f);
            Stepped = speed > 0.3f && (phase < last || last < 0.5f && phase >= 0.5f);
        }

        // ---------------------------------------------------------------- what they are up to

        /// <summary>ground: how high the sand is there. won: it is over, and they have (1), nobody has (0), or the other one has (-1).</summary>
        public void Show(Game g, int who, Vector2 at, float yaw, float ground, float time, int won, float dt)
        {
            var me = g.P[who];
            float speed = me.Vel.magnitude, full = g.Fullness(who), run = Mathf.InverseLerp(2.6f, 3.9f, speed), sprint = Mathf.InverseLerp(4.2f, Rules.Run, speed), wave = Mathf.Sin(time * 2.2f + who * 2f);
            var grip = me.Holds >= 0 ? Grips[me.Holds] : default;
            var p = Stand;
            Stepped = false;
            float up = 0f, lean = 0f, haste = 18f;
            bool gasp = false, moves = speed > 0.25f && me.Act == Act.Free;
            float swing = Mathf.Cos(phase * Mathf.PI * 2f), beat = Mathf.Sin(phase * Mathf.PI * 4f);

            if (moves)
            {
                float far = Mathf.Lerp(0.24f, 0.44f, run) + 0.10f * sprint;
                March(speed, far, dt);
                p.Hip = Vector3.Lerp(P(0f, 0f, 0.89f), P(0.02f, 0f, 0.86f), run) + P(0f, 0f, 0.025f * beat);
                p.Chest = p.Hip + Vector3.Lerp(P(0.04f, 0f, 0.4f), P(0.12f + 0.08f * sprint, 0f, 0.38f - 0.02f * sprint), run);
                Walk(ref p, phase, far, Mathf.Lerp(0.10f, 0.34f, run));
                p.Twist = -10f * swing * (0.4f + run);
                p.LHand = P(0.06f - Mathf.Lerp(0.16f, 0.30f, run) * swing, 0.26f, Mathf.Lerp(0.90f, 1.08f, run)); p.RHand = P(0.10f + Mathf.Lerp(0.14f, 0.28f, run) * swing, -0.27f, Mathf.Lerp(0.98f, 1.10f, run));
                p.Aim = P(0.7f, -0.1f, 0.8f); p.Look = P(0f, run * -6f, 0f);
                haste = 40f;
            }
            else { p.Hip += P(0f, 0.02f * wave, 0.004f * wave); p.Chest += P(0f, 0f, 0.008f * wave); p.Look = P(14f * Mathf.Sin(time * 0.7f + who * 3f), 0f, 0f); }

            // What they have in their hands. The heavier, the further back they lean
            switch (grip.How)
            {
                case Hold.Hangs:
                    p.RHand = P(0.05f + 0.10f * swing * (moves ? 1f : 0f), -0.30f, 0.80f); p.RElbow = P(-1f, -0.4f, 0f); p.Chest += P(0f, 0.06f + 0.05f * full, 0f);
                    p.LHand = moves ? p.LHand : P(0.02f, 0.36f, 0.95f);
                    break;
                case Hold.Arms:
                    p.Load = P(0.20f + grip.Deep, 0f, 1.02f - 0.10f * full - grip.High); p.Chest += P(-0.05f - 0.07f * full, 0f, 0f);
                    if (moves) p.Load.z += 0.03f * beat;
                    break;
                case Hold.Pushed:
                    p.Hip += P(-0.05f, 0f, -0.06f); p.Chest = p.Hip + P(0.20f, 0f, 0.35f); p.Load = P(0.45f + grip.Deep, 0f, 0f);
                    break;
            }

            if (me.Act == Act.Free && me.Fills)
            {
                // Down to the water with it
                p.Hip = P(-0.10f, 0f, 0.60f); p.Chest = P(0.03f, 0f, 0.97f); p.LFoot = P(0.18f, 0.19f, 0f); p.RFoot = P(-0.12f, -0.19f, 0f); p.RHeel = 25f; p.Look = P(16f * Mathf.Sin(time * 3f), 12f, 0f);
                float dip = 0.02f * Mathf.Sin(time * 9f);
                p.Load = P(0.34f + (grip.How == Hold.Pushed ? grip.Deep : 0.12f), 0f, -ground / Size - 0.10f + 0.10f * full + dip); p.Tip = 26f * (1f - full);
                if (grip.How == Hold.Hangs) { p.RHand = p.Load + P(0f, -0.04f, grip.High); p.LHand = p.Load + P(-0.1f, 0.2f, grip.High * 0.6f); }
                haste = 16f;
            }
            else if (me.Act == Act.Free && me.Pours)
            {
                // Up over the rim with it
                float pour = 1f - full;
                p.Hip = P(0.02f, 0f, 0.90f); p.Chest = P(0.05f, 0f, 1.30f); p.LFoot = P(0.14f, 0.14f, 0f); p.RFoot = P(-0.14f, -0.14f, 0f); p.LHeel = p.RHeel = 24f; up = 0.07f; p.Look = P(0f, -14f, 0f);
                p.Load = P(0.44f, 0f, 1.50f); p.Tip = Mathf.Lerp(48f, 105f, pour);
                haste = 14f;
            }

            switch (me.Act)
            {
                case Act.Swing:
                {
                    // Round it goes, from behind the shoulder
                    float k = Mathf.Clamp01(me.T / Rules.SwingFor), hit = Mathf.Clamp01(k * 3.2f), after = Mathf.Clamp01((k - 0.45f) * 2f);
                    p.Hip = P(0.06f, 0f, 0.86f); p.Chest = P(0.16f, 0f, 1.24f); p.LFoot = P(0.30f, 0.12f, 0f); p.RFoot = P(-0.32f, -0.13f, 0f); p.RHeel = 34f;
                    p.Twist = Mathf.Lerp(-46f, 44f, hit); p.RHand = Vector3.Lerp(P(-0.05f, -0.50f, 1.42f), P(0.42f, 0.22f, 1.15f), hit); p.Aim = Vector3.Lerp(P(-0.6f, -0.7f, 0.5f), P(0.6f, 0.8f, 0.1f), hit);
                    p.Aim = Vector3.Lerp(p.Aim, P(0.4f, 0.4f, 0.9f), after); p.LHand = P(0.0f, 0.42f, 1.1f); p.RElbow = P(-0.4f, -1f, 0.2f); p.Look = P(0f, -4f, 0f);
                    haste = 60f;
                    break;
                }
                case Act.Poke:
                {
                    // A jab with the blade: down at what stands on the sand, up at the bird
                    bool bird = g.Woke > 0f && g.Waker == who;
                    float k = Mathf.Clamp01(me.T / Rules.PokeFor), jab = Mathf.Sin(Mathf.Clamp01(k * 1.25f) * Mathf.PI);
                    p.Hip = P(0.02f + 0.08f * jab, 0f, bird ? 0.90f : 0.82f); p.Chest = P(0.08f + 0.14f * jab, 0f, bird ? 1.28f : 1.18f); p.LFoot = P(0.28f, 0.12f, 0f); p.RFoot = P(-0.26f, -0.13f, 0f); p.RHeel = 30f;
                    p.RHand = bird ? P(0.22f + 0.10f * jab, -0.14f, 1.38f + 0.26f * jab) : P(0.14f + 0.32f * jab, -0.16f, 1.02f - 0.12f * jab); p.Aim = bird ? P(0.5f, 0.05f, 1f) : P(1f, 0.1f, -0.45f);
                    p.LHand = P(-0.05f, 0.40f, 1.1f); p.RElbow = P(-0.6f, -1f, 0.2f); p.Look = P(0f, bird ? -22f : 14f, 0f);
                    haste = 60f;
                    break;
                }
                case Act.Stumble:
                {
                    float k = Mathf.Clamp01(me.T / 0.45f), off = Mathf.Clamp01((me.T - 0.45f) * 3f);
                    gasp = true;
                    p.LFoot = P(0.42f * (1f - off) + 0.05f, 0.16f, 0.30f * (1f - k)); p.RFoot = P(-0.05f, -0.16f, 0f); p.LHeel = -35f * (1f - off);
                    p.Chest = P(-0.10f * (1f - off), 0f, 1.28f); p.LHand = P(0.25f, 0.52f, 1.45f + 0.10f * Mathf.Sin(time * 26f)); p.RHand = P(0.10f, -0.55f, 1.45f - 0.10f * Mathf.Sin(time * 26f)); p.LElbow = P(0f, 1f, -0.4f); p.RElbow = P(0f, -1f, -0.4f);
                    if (grip.How == Hold.Arms) p.Load += P(0.10f, 0f, 0.12f * Mathf.Sin(k * Mathf.PI));
                    lean = -20f * Mathf.Sin(Mathf.Clamp01(me.T / Rules.Stumble) * Mathf.PI); haste = 34f;
                    break;
                }
                case Act.Told:
                    // Who, me?
                    gasp = true;
                    p.Hip = P(0f, 0f, 0.89f); p.LHand = P(0.18f, 0.46f, 1.34f + 0.02f * wave); p.RHand = P(0.18f, -0.46f, 1.34f - 0.02f * wave); p.LElbow = P(0f, 0.6f, -1f); p.RElbow = P(0f, -0.6f, -1f); p.Look = P(12f * Mathf.Sin(time * 5f), 6f, 10f * Mathf.Sin(time * 3f)); p.Aim = P(0.1f, -0.3f, 1f);
                    if (grip.How == Hold.Arms) { p.Load = P(0.24f + grip.Deep, 0f, 0.62f); p.Tip = 150f; }
                    up = 0.05f * Mathf.Max(0f, 1f - me.T * 4f); haste = 24f;
                    break;
                case Act.Free when g.Over && me.Holds < 0 || g.Over && won != 0:
                    if (won > 0) { up = 0.16f * Mathf.Abs(Mathf.Sin(time * 6.5f)); p.LHand = P(0.05f, 0.34f, 1.78f); p.RHand = P(0.05f, -0.34f, 1.78f); p.Aim = P(0f, -0.2f, 1f); p.Look = P(0f, -14f, 6f * wave); if (grip.How != Hold.Pushed) { p.Load = P(0.04f, 0f, 1.84f); p.Tip = 6f * wave; } }
                    else if (won < 0) { p.Hip = P(-0.02f, 0f, 0.86f); p.Chest = P(0.10f, 0f, 1.24f); p.LHand = P(0.08f, 0.22f, 0.76f); p.RHand = P(0.08f, -0.22f, 0.76f); p.Aim = P(0.5f, 0f, -1f); p.Look = P(12f * Mathf.Sin(time), 26f, 0f); gasp = true; }
                    haste = 14f;
                    break;
            }

            // Both hands go to what they hold
            bool both = grip.How == Hold.Arms || grip.How == Hold.Pushed || grip.How == Hold.Hangs && (me.Pours || g.Over && won > 0);
            if (both && me.Act != Act.Swing && me.Act != Act.Poke)
            {
                float a = p.Tip * Mathf.Deg2Rad, wide = Mathf.Min(grip.How == Hold.Hangs ? 0.16f : grip.Wide, 0.36f) - 0.02f;
                float back = grip.How == Hold.Pushed && !me.Pours ? -grip.Deep * 0.96f : 0f, high = grip.How == Hold.Pushed && me.Pours ? 0.25f : grip.High * (grip.How == Hold.Hangs ? 0.5f : 1f);
                var mid = p.Load + P(Mathf.Sin(a) * high + Mathf.Cos(a) * back, 0f, Mathf.Cos(a) * high - Mathf.Sin(a) * back);
                p.LHand = mid + P(0f, wide, 0f); p.RHand = mid + P(0f, -wide, 0f); p.LElbow = P(-0.5f, 1f, -0.5f); p.RElbow = P(-0.5f, -1f, -0.5f);
            }
            face.Model = gasp ? "Face gasp" : "Face laugh";
            bool swings = me.Act == Act.Swing || me.Act == Act.Poke;
            Settle(p, at, yaw, ground + up, lean, haste, me.Holds >= 0 && !swings, dt);

            if (grip.How == Hold.Hangs && !both)
            {
                // It hangs from the hand, and swings a little. While the paddle is out, from the other one
                var hand = handAt[swings ? 0 : 1];
                float sway = moves ? 13f * Mathf.Sin(phase * Mathf.PI * 2f + 0.6f) * (0.5f + run) : 2f * wave;
                var way = turn * Quaternion.Euler(sway + now.Tip * (me.Fills ? 1f : 0f), 0f, 0f);
                LoadTurn = way; LoadAt = hand + way * new Vector3(0f, -grip.High * Size, 0f);
            }
            else
            {
                LoadTurn = turn * Quaternion.Euler(now.Tip, 0f, grip.How == Hold.Arms && moves ? 4f * swing * (0.3f + run) : 0f);
                LoadAt = root.localPosition + turn * (L(now.Load) * Size);
                if (grip.How == Hold.Pushed && !me.Fills && !me.Pours) LoadAt = new Vector3(LoadAt.x, BeachLook.Height(new Vector2(LoadAt.x, LoadAt.z)) + (me.Act == Act.Free && moves ? 0.02f * Mathf.Abs(beat) : 0f), LoadAt.z);
            }
        }

        readonly Vector3[] handAt = new Vector3[2];

        // ---------------------------------------------------------------- putting it together

        void Settle(in Pose to, Vector2 at, float yaw, float up, float lean, float haste, bool away, float dt)
        {
            float k = fresh ? 1f : 1f - Mathf.Exp(-haste * dt);
            now = Pose.Mix(now, to, k);
            lift = fresh ? up : Mathf.Lerp(lift, up, 1f - Mathf.Exp(-30f * dt));
            tilt = Mathf.Lerp(tilt, lean, 1f - Mathf.Exp(-22f * dt));
            fresh = false;
            turn = Quaternion.Euler(0f, 90f - yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f);
            root.localPosition = new Vector3(at.x, lift, at.y);
            root.localRotation = turn;
            root.localScale = Vector3.one * Size;

            Vector3 hip = L(now.Hip), spine = (L(now.Chest) - hip).normalized;
            var straight = Quaternion.LookRotation(Vector3.Cross(Vector3.right, spine), spine);
            var twisted = straight * Quaternion.Euler(0f, now.Twist, 0f);
            trunk.Put(hip, twisted);
            var headTurn = Quaternion.Euler(now.Look.y, -now.Look.x, now.Look.z);
            var head = hip + spine * 0.60f + headTurn * new Vector3(0f, 0.085f, 0.012f);
            face.Put(head, headTurn); hair.Put(head, headTurn); shades.Put(head, headTurn);
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f; // left is -x here
                Vector3 h = hip + straight * new Vector3(side * 0.088f, -0.03f, 0f), sole = L(s == 0 ? now.LFoot : now.RFoot);
                float heel = s == 0 ? now.LHeel : now.RHeel;
                Joint(h, sole + new Vector3(0f, 0.078f + 0.05f * Mathf.Clamp01(heel / 45f), 0f), Thigh, new Vector3(side * 0.12f, 0.1f, 1f), out var knee, out var ankle);
                Limb(thigh[s], h, knee, Vector3.forward); Limb(shin[s], knee, ankle, Vector3.forward);
                foot[s].Put(ankle, Quaternion.Euler(heel, side * 9f, 0f));
                Vector3 shoulder = hip + twisted * new Vector3(side * 0.165f, 0.462f, 0f);
                Joint(shoulder, L(s == 0 ? now.LHand : now.RHand), Fore, L(s == 0 ? now.LElbow : now.RElbow), out var elbow, out var hand);
                Limb(arm[s], shoulder, elbow, Vector3.forward); Limb(fore[s], elbow, hand, new Vector3(-side * 0.7f, 0.5f, 0.7f));
                var palm = hand + (hand - elbow).normalized * 0.055f;
                handAt[s] = root.localPosition + turn * (palm * Size);
                if (s == 0) continue;
                if (!away) paddle.Put(palm, Quaternion.LookRotation(L(now.Aim), new Vector3(0f, 0.3f, 1f)));
            }
            // Not in the way: on their back, under the straps
            if (away) paddle.Put(hip + twisted * new Vector3(0.05f, 0.14f, -0.135f), twisted * Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, -16f, 0f));
        }

        static void Limb(Prop p, Vector3 a, Vector3 b, Vector3 front) => p.Put(a, Quaternion.LookRotation(b - a, front));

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
