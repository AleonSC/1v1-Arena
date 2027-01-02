using Lunar.Sim;
using UnityEngine;

namespace Lunar
{
    /// <summary>
    /// A child in pyjamas with a box on their head, put together from rigid pieces (Art/MoonRace/pack.py) and posed anew every picture from
    /// where the hands, feet, hips and chest are: knees and elbows follow. Ahead, left and up, in metres.
    /// </summary>
    public sealed class LunarBody
    {
        struct Pose
        {
            public Vector3 Hip, Chest, LFoot, RFoot, LHand, RHand, LElbow, RElbow, Look, Aim;
            public float LHeel, RHeel, Twist;
            public static Pose Mix(in Pose a, in Pose b, float t) => new Pose
            {
                Hip = Vector3.Lerp(a.Hip, b.Hip, t), Chest = Vector3.Lerp(a.Chest, b.Chest, t), LFoot = Vector3.Lerp(a.LFoot, b.LFoot, t), RFoot = Vector3.Lerp(a.RFoot, b.RFoot, t), LHand = Vector3.Lerp(a.LHand, b.LHand, t),
                RHand = Vector3.Lerp(a.RHand, b.RHand, t), LElbow = Vector3.Lerp(a.LElbow, b.LElbow, t), RElbow = Vector3.Lerp(a.RElbow, b.RElbow, t), Look = Vector3.Lerp(a.Look, b.Look, t), Aim = Vector3.Lerp(a.Aim, b.Aim, t),
                LHeel = Mathf.Lerp(a.LHeel, b.LHeel, t), RHeel = Mathf.Lerp(a.RHeel, b.RHeel, t), Twist = Mathf.Lerp(a.Twist, b.Twist, t),
            };
        }

        const float Leg = 0.43f, Arm = 0.305f;

        readonly Transform root;
        readonly Prop trunk, head, scoop, bucket;
        readonly Prop[] thigh = new Prop[2], shin = new Prop[2], boot = new Prop[2], arm = new Prop[2], fore = new Prop[2];
        Pose now;
        bool fresh = true;
        float phase, tilt;
        Quaternion turn = Quaternion.identity;

        /// <summary>Over the box.</summary>
        public Vector3 Top => root.localPosition + Vector3.up * 2.35f;
        /// <summary>A foot has just come down.</summary>
        public bool Stepped { get; private set; }
        /// <summary>The rim of their bucket, and how it hangs.</summary>
        public Vector3 BucketAt { get; private set; }
        public Quaternion BucketTurn { get; private set; } = Quaternion.identity;
        /// <summary>Between the right hand's fingers.</summary>
        public Vector3 HandAt { get; private set; }

        public LunarBody(Transform parent, int who)
        {
            string name = who == 0 ? "Red " : "Blue ";
            root = new GameObject(name + "child").transform;
            root.SetParent(parent, false);
            trunk = new Prop(root, name + "trunk"); head = new Prop(root, name + "head"); scoop = new Prop(root, "Scoop"); bucket = new Prop(root, name + "bucket");
            for (int s = 0; s < 2; s++) { thigh[s] = new Prop(root, "Thigh"); shin[s] = new Prop(root, "Shin"); boot[s] = new Prop(root, name + "boot"); arm[s] = new Prop(root, name + "arm"); fore[s] = new Prop(root, s == 0 ? "Fore left" : "Fore right"); }
        }

        bool shown = true;
        public bool Shown { get => shown; set { if (shown != value) root.gameObject.SetActive(shown = value); if (!value) fresh = true; } }
        public void Jump() => fresh = true;

        static Vector3 P(float ahead, float left, float up) => new Vector3(ahead, left, up);
        /// <summary>From that to Unity's own: right, up, ahead.</summary>
        static Vector3 L(Vector3 p) => new Vector3(-p.y, p.z, p.x);

        static Pose Stand => new Pose
        {
            Hip = P(0f, 0f, 0.93f), Chest = P(0.03f, 0f, 1.45f), LFoot = P(0.05f, 0.16f, 0f), RFoot = P(-0.05f, -0.16f, 0f), LHand = P(0.04f, 0.42f, 0.98f), RHand = P(0.14f, -0.40f, 0.98f),
            LElbow = P(-0.6f, 1f, 0f), RElbow = P(-0.6f, -1f, 0f), Aim = P(0.8f, 0f, -0.5f),
        };

        /// <summary>One step after the other. far: half a step, high: how far the foot comes up, k: 0 to 1 a left and a right one.</summary>
        static void Walk(ref Pose p, float k, float far, float high)
        {
            for (int s = 0; s < 2; s++)
            {
                float t = Mathf.Repeat(k + s * 0.5f, 1f), x, z = 0f, heel = 0f;
                if (t < 0.5f) { x = Mathf.Lerp(far, -far, t / 0.5f); heel = Mathf.InverseLerp(0.3f, 0.5f, t) * 45f; }
                else { float u = (t - 0.5f) / 0.5f; x = Mathf.Lerp(-far, far, u * u * (3f - 2f * u)); z = high * Mathf.Sin(Mathf.Sqrt(u) * Mathf.PI); heel = Mathf.Lerp(65f, -18f, u); }
                var at = P(x, s == 0 ? 0.13f : -0.13f, z);
                if (s == 0) { p.LFoot = at; p.LHeel = heel; } else { p.RFoot = at; p.RHeel = heel; }
            }
        }

        // ---------------------------------------------------------------- what they are up to

        /// <summary>won: it is over, and they have (1), nobody has (0), or the other one has (-1). bag: how full it is.</summary>
        public void Show(Game g, int who, Vector3 at, float yaw, float time, int won, float bag, float dt)
        {
            var me = g.P[who];
            float speed = new Vector2(me.Vel.x, me.Vel.z).magnitude, wave = Mathf.Sin(time * 2.1f + who * 2f), T = me.T;
            var p = Stand;
            Stepped = false;
            float lean = 0f, lift = 0f, haste = 16f;
            bool digs = false, carries = true, moves = speed > 0.3f && me.Stage == Stage.Foot;
            float swing = Mathf.Cos(phase * Mathf.PI * 2f);

            if (me.Stage == Stage.Foot && me.Air)
            {
                // Up they go, slowly, as one does on the moon
                float up = Mathf.Clamp(me.Vel.y / 2.7f, -1f, 1f);
                p.Hip = P(0.02f, 0f, 0.95f); p.Chest = P(0.16f + 0.05f * up, 0f, 1.45f);
                p.LFoot = P(0.30f, 0.15f, 0.26f + 0.10f * up); p.RFoot = P(-0.38f, -0.15f, 0.16f); p.RHeel = 55f; p.LHeel = -10f;
                p.LHand = P(0.08f, 0.66f, 1.30f + 0.10f * up); p.RHand = P(0.18f, -0.66f, 1.52f - 0.12f * up); p.LElbow = P(-0.2f, 0.4f, -1f); p.RElbow = P(-0.2f, -0.4f, -1f);
                p.Look = P(0f, -6f * up, 0f); haste = 13f;
            }
            else if (moves)
            {
                float run = Mathf.InverseLerp(1f, 3.4f, speed), far = Mathf.Lerp(0.22f, 0.50f, run), last = phase;
                phase = Mathf.Repeat(phase + speed / (4f * far) * 0.86f * dt, 1f);
                Stepped = phase < last || last < 0.5f && phase >= 0.5f;
                float bob = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f));
                p.Hip = P(0f, 0f, 0.88f + 0.09f * bob * run); p.Chest = p.Hip + P(0.10f + 0.10f * run, 0f, 0.50f); lift = 0.10f * bob * run;
                Walk(ref p, phase, far, Mathf.Lerp(0.14f, 0.34f, run));
                p.Twist = -14f * swing * run;
                p.LHand = P(0.02f - 0.10f * swing, 0.48f, 0.98f); p.RHand = P(0.10f + 0.36f * swing * run, -0.38f, 1.02f + 0.10f * Mathf.Abs(swing) * run); p.Look = P(0f, -4f * run, 5f * swing * run);
                haste = 34f;
            }
            else { p.Hip += P(0f, 0.02f * wave, 0.005f * wave); p.Look = P(22f * Mathf.Sin(time * 0.6f + who * 3f), -4f, 5f * Mathf.Sin(time * 0.9f)); }

            switch (me.Stage)
            {
                case Stage.Tape:
                    // Round and round with the tape
                    p.LHand = P(0.42f, 0.16f, 1.35f + 0.16f * Mathf.Sin(time * 7f)); p.RHand = P(0.42f, -0.16f, 1.35f - 0.16f * Mathf.Sin(time * 7f)); p.Chest = P(0.10f, 0f, 1.44f); carries = false;
                    phase = Mathf.Repeat(phase + 1.5f * dt, 1f); Walk(ref p, phase, 0.16f, 0.16f); haste = 24f;
                    break;
                case Stage.Out: case Stage.In:
                {
                    float k = Mathf.Repeat(time * 2.1f, 1f), a = Mathf.Sin(k * Mathf.PI * 2f);
                    p.Hip = P(-0.12f, 0f, 0.90f); p.Chest = P(-0.02f, 0f, 1.40f); p.LHand = P(0.30f, 0.24f, 1.62f + 0.16f * a); p.RHand = P(0.30f, -0.24f, 1.62f - 0.16f * a); p.LFoot = P(0.10f, 0.15f, 0.14f - 0.14f * a); p.RFoot = P(0.10f, -0.15f, 0.14f + 0.14f * a); p.Look = P(0f, -12f, 0f);
                    haste = 26f; carries = false;
                    break;
                }
                case Stage.Stow:
                {
                    // Up with the bucket, and tip it out
                    float k = Mathf.Clamp01(T / Rules.Stow), high = Mathf.Sin(Mathf.Clamp01(k * 1.5f) * Mathf.PI * 0.5f);
                    p.Hip = P(0.04f, 0f, 0.93f + 0.03f * high); p.Chest = P(0.10f, 0f, 1.46f); p.LHand = P(0.44f, 0.10f, 1.15f + 0.75f * high); p.RHand = P(0.46f, -0.10f, 0.95f + 0.62f * high); p.LFoot = P(0.14f, 0.15f, 0f); p.RFoot = P(-0.16f, -0.15f, 0f); p.RHeel = 30f * high; p.Look = P(0f, -16f * high, 0f);
                    haste = 22f;
                    break;
                }
                case Stage.Dig:
                {
                    // Down on one knee, and in with the scoop
                    float k = Mathf.Repeat(T * 1.9f, 1f), into = Mathf.Sin(k * Mathf.PI * 2f);
                    p.Hip = P(-0.14f, 0f, 0.58f); p.Chest = P(0.20f, 0f, 1.00f); p.LFoot = P(0.26f, 0.20f, 0f); p.RFoot = P(-0.36f, -0.16f, 0f); p.RHeel = 60f; p.Look = P(0f, 26f, 0f);
                    p.RHand = P(0.52f + 0.10f * into, -0.12f, 0.62f + 0.16f * Mathf.Max(0f, -into)); p.LHand = P(0.30f, 0.30f, 0.60f); p.Aim = P(0.6f, 0.05f, -0.75f + 0.5f * Mathf.Max(0f, -into)); p.Twist = 10f * into;
                    digs = true; haste = 22f;
                    break;
                }
                case Stage.Plant:
                {
                    // Up with it, and down with it
                    float k = Mathf.Clamp01(T / Rules.PlantFor), high = k < 0.55f ? Mathf.Sin(k / 0.55f * Mathf.PI * 0.5f) : Mathf.Max(0f, 1f - (k - 0.55f) * 6f);
                    p.Hip = P(-0.06f, 0f, 0.86f - 0.10f * (1f - high)); p.Chest = P(0.06f, 0f, 1.36f - 0.12f * (1f - high)); p.LHand = P(0.42f, 0.05f, 1.15f + 0.42f * high); p.RHand = P(0.42f, -0.05f, 0.92f + 0.42f * high); p.LFoot = P(0.16f, 0.2f, 0f); p.RFoot = P(-0.2f, -0.2f, 0f); p.Look = P(0f, -10f * high, 0f);
                    haste = 26f; carries = false;
                    break;
                }
                case Stage.Down:
                {
                    // Flat on the back, then up again
                    float up = Mathf.Clamp01((T - Rules.DownFor + 0.45f) / 0.45f), flat = 1f - up * up * (3f - 2f * up);
                    lean = -84f * flat; lift = 0.26f * flat;
                    p.LFoot = P(0.34f, 0.24f, 0.20f + 0.12f * Mathf.Sin(time * 15f)); p.RFoot = P(0.30f, -0.24f, 0.20f - 0.12f * Mathf.Sin(time * 15f)); p.LHand = P(-0.05f, 0.74f, 1.60f + 0.10f * Mathf.Sin(time * 13f)); p.RHand = P(-0.05f, -0.74f, 1.60f - 0.10f * Mathf.Sin(time * 13f));
                    haste = 26f;
                    break;
                }
                case Stage.Foot when won > 0 && !me.Air:
                    p.LHand = P(0.05f, 0.40f, 1.98f + 0.05f * wave); p.RHand = P(0.05f, -0.40f, 1.98f - 0.05f * wave); lift = 0.20f * Mathf.Abs(Mathf.Sin(time * 6f)); p.Look = P(0f, -14f, 6f * wave); break;
                case Stage.Foot when won < 0 && !me.Air:
                    p.Hip = P(-0.02f, 0f, 0.88f); p.Chest = P(0.16f, 0f, 1.34f); p.LHand = P(0.18f, 0.22f, 0.86f); p.RHand = P(0.18f, -0.22f, 0.86f); p.Look = P(12f * Mathf.Sin(time), 30f, 0f); break;
            }

            Settle(p, at + Vector3.up * lift, yaw, lean, haste, dt);
            scoop.Shown = digs;
            bucket.Shown = carries;
            if (!carries) return;
            // The bucket hangs straight down, more or less. While they dig, it stands beside them
            float sway = moves ? 10f * Mathf.Sin(phase * Mathf.PI * 2f + 0.8f) : 2f * wave;
            var hang = digs ? L(P(0.12f, 0.58f, 0.50f)) : hand[0];
            var way = Quaternion.Inverse(turn) * Quaternion.Euler(0f, 90f - yaw, 0f) * Quaternion.Euler(sway, 0f, digs ? 0f : -4f - 5f * bag);
            bucket.Put(hang, way);
            BucketTurn = turn * way; BucketAt = root.localPosition + turn * hang + BucketTurn * new Vector3(0f, -0.20f, 0f);
        }

        readonly Vector3[] hand = new Vector3[2];

        // ---------------------------------------------------------------- putting it together

        void Settle(in Pose to, Vector3 at, float yaw, float lean, float haste, float dt)
        {
            float k = fresh ? 1f : 1f - Mathf.Exp(-haste * dt);
            now = Pose.Mix(now, to, k);
            tilt = fresh ? lean : Mathf.Lerp(tilt, lean, 1f - Mathf.Exp(-13f * dt));
            fresh = false;
            turn = Quaternion.Euler(0f, 90f - yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f);
            root.localPosition = at;
            root.localRotation = turn;

            Vector3 hip = L(now.Hip), spine = (L(now.Chest) - hip).normalized;
            var straight = Quaternion.LookRotation(Vector3.Cross(Vector3.right, spine), spine);
            var twisted = straight * Quaternion.Euler(0f, now.Twist, 0f);
            trunk.Put(hip, twisted);
            head.Put(hip + spine * 0.65f, Quaternion.Slerp(Quaternion.identity, twisted, 0.5f) * Quaternion.Euler(now.Look.y, -now.Look.x, now.Look.z));
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -1f : 1f; // left is -x here
                Vector3 h = hip + straight * new Vector3(side * 0.12f, -0.02f, 0f), sole = L(s == 0 ? now.LFoot : now.RFoot);
                float heel = s == 0 ? now.LHeel : now.RHeel;
                Joint(h, sole + new Vector3(0f, 0.12f + 0.05f * Mathf.Clamp01(heel / 45f), 0f), Leg, new Vector3(side * 0.18f, 0.1f, 1f), out var knee, out var ankle);
                Limb(thigh[s], h, knee, Vector3.forward); Limb(shin[s], knee, ankle, Vector3.forward);
                boot[s].Put(ankle, Quaternion.Euler(heel, side * 9f, 0f));
                Vector3 shoulder = hip + twisted * new Vector3(side * 0.24f, 0.51f, 0f);
                Joint(shoulder, L(s == 0 ? now.LHand : now.RHand), Arm, L(s == 0 ? now.LElbow : now.RElbow), out var elbow, out var wrist);
                Limb(arm[s], shoulder, elbow, Vector3.forward); Limb(fore[s], elbow, wrist, new Vector3(-side * 0.7f, 0.5f, 0.7f));
                hand[s] = wrist + (wrist - elbow).normalized * 0.06f;
            }
            HandAt = root.localPosition + turn * hand[1];
            if (L(now.Aim) != Vector3.zero) scoop.Put(hand[1], Quaternion.LookRotation(L(now.Aim), new Vector3(0f, 1f, 0.3f)));
        }

        static void Limb(Prop p, Vector3 a, Vector3 b, Vector3 front) => p.Put(a, Quaternion.LookRotation(b - a, front));

        /// <summary>The knee or elbow between a and c, bent towards hint. Both bones are as long.</summary>
        static void Joint(Vector3 a, Vector3 c, float bone, Vector3 hint, out Vector3 joint, out Vector3 end)
        {
            var d = c - a;
            float far = Mathf.Clamp(d.magnitude, 0.02f, bone * 1.996f);
            d = d.normalized;
            if (d == Vector3.zero) d = Vector3.down;
            end = a + d * far;
            joint = a + d * (far * 0.5f) + (hint - d * Vector3.Dot(hint, d)).normalized * Mathf.Sqrt(Mathf.Max(0f, bone * bone - far * far * 0.25f));
        }
    }
}
