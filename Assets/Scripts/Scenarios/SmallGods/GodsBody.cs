using System.Collections.Generic;
using Gods.Sim;
using UnityEngine;

namespace Gods
{
    /// <summary>
    /// A god at the table, put together from stiff pieces: what they do with their two hands, and what face they make. Everything in
    /// here is as they see it: x to their right, y up, z across the table, and the floor under their eyes is zero.
    /// </summary>
    public sealed class GodsBody
    {
        const float Upper = 0.30f, Fore = 0.275f, High = Table.High, Own = Table.EyeOut - Table.Out, Far = Table.EyeOut + Table.Out;
        static readonly Vector3 Eyes = new Vector3(0f, Table.EyeHigh, 0f), Neck = new Vector3(0f, 1.30f, 0f), Planet = new Vector3(0f, High, Own), Sugar = new Vector3(0.33f, 0.782f, Table.EyeOut - 0.42f);
        static readonly string[] Poses = { "Flat", "Hold", "Grip", "Cup", "Point" };
        enum Pose { Flat, Hold, Grip, Cup, Point }
        public enum Face { Calm, Shut, Oh, Upset }

        /// <summary>0: the left one, 1: the right one.</summary>
        sealed class Arm
        {
            public readonly Transform Upper, Fore, Hand;
            readonly Renderer[] shapes = new Renderer[Poses.Length];
            readonly float side;
            public Vector3 At; public Quaternion Turn;
            public Pose Pose;
            /// <summary>How far the elbow is out to the side.</summary>
            public float Wing = 0.55f;

            public Arm(Transform root, int who, int hand)
            {
                side = hand == 0 ? -1f : 1f;
                Transform New(string name) { var t = new GameObject(name).transform; t.SetParent(root, false); return t; }
                Upper = New("Upper arm"); Fore = New("Forearm"); Hand = New("Hand");
                GodsLook.Part("Upper" + who + "_Skin", Upper);
                GodsLook.Part("Fore" + who + "_Skin", Fore);
                Hand.localScale = new Vector3(side, 1f, 1f); // the left one is the right one turned over
                for (int i = 0; i < Poses.Length; i++) { shapes[i] = GodsLook.Part(Poses[i] + who + "_Skin", Hand); GodsLook.Show(shapes[i], false); }
            }

            /// <summary>Shoulder, elbow, wrist.</summary>
            public void Reach(Vector3 body)
            {
                Vector3 from = new Vector3(side * 0.165f, 1.145f, -0.03f) + body, to = At - from;
                float far = Mathf.Clamp(to.magnitude, 0.08f, GodsBody.Upper + GodsBody.Fore - 0.004f);
                Vector3 way = to.normalized;
                At = from + way * far;
                // The elbow hangs down and out
                float along = (far * far + GodsBody.Upper * GodsBody.Upper - GodsBody.Fore * GodsBody.Fore) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, GodsBody.Upper * GodsBody.Upper - along * along));
                Vector3 hang = new Vector3(side * Wing, -1f, -0.15f);
                hang = (hang - way * Vector3.Dot(hang, way)).normalized;
                Vector3 elbow = from + way * along + hang * off;
                Upper.localPosition = from; Upper.localRotation = Quaternion.LookRotation(elbow - from, hang);
                Fore.localPosition = elbow; Fore.localRotation = Quaternion.LookRotation(At - elbow, -hang);
                Hand.localPosition = At; Hand.localRotation = Turn;
                for (int i = 0; i < shapes.Length; i++) GodsLook.Show(shapes[i], i == (int)Pose);
            }
        }

        readonly int who;
        readonly Transform root, torso, head;
        readonly Arm[] arms = new Arm[2];
        readonly Renderer face, hair, lit, lump;
        readonly Transform spoon, bulb, cloud;
        readonly float side;
        float thrown = 9f, caught = 9f, struck = 9f, startled = 9f, blink = 2f, swipe, wet, sun, pull;
        Vector3 at, caughtAt;
        bool placed;

        /// <summary>The mouth, and the bulb or cloud, in the room.</summary>
        public Vector3 Mouth => root.TransformPoint(Eyes + new Vector3(0f, -0.06f, 0.11f));
        public Vector3 Held { get; private set; }

        public GodsBody(Transform parent, int who)
        {
            this.who = who;
            side = Table.Side(who);
            Transform New(string name, Transform under) { var t = new GameObject(name).transform; t.SetParent(under, false); return t; }
            root = New("God " + (who + 1), parent);
            torso = New("Torso", root); head = New("Head", root);
            GodsLook.Part("Torso" + who + "_Skin", torso);
            face = GodsLook.Part("Face" + who + "_Skin", head);
            hair = GodsLook.Part("Hair" + who + "_Skin", head);
            // Nobody sees their own head
            foreach (var r in new[] { face, hair }) if (r != null) r.gameObject.layer = Make.PrivateLayer(1 - who);
            for (int i = 0; i < 2; i++) arms[i] = new Arm(root, who, i);
            spoon = New("Teaspoon", root);
            GodsLook.Paint(GodsLook.Part("Spoon_Things", spoon), 0.05f); lump = GodsLook.Part("Lump_Things", spoon);
            bulb = New("Bulb", root);
            GodsLook.Part("Bulb_Things", bulb); lit = GodsLook.Part("Lit_Things", bulb);
            cloud = New("Cloud", root);
            GodsLook.Paint(GodsLook.Part("Cloud_Things", cloud), 0.12f);
        }

        public void Jump() { placed = false; thrown = caught = struck = startled = 9f; sun = wet = 0f; }
        public void Threw() => thrown = 0f;
        public void Caught(Vector3 there) { caught = 0f; caughtAt = Local(there); }
        public void Struck() => struck = 0f;
        public void Startled() => startled = 0f;

        /// <summary>From the room to how they see it, and which way something points.</summary>
        Vector3 Local(Vector3 p) => new Vector3(-side * p.x, p.y, -side * p.z + Table.EyeOut);
        Vector3 Way(Vector3 d) => new Vector3(-side * d.x, d.y, -side * d.z);

        /// <summary>stare: somewhere they look instead of where they aim, once it is over. mood: 1 they've won, -1 they've lost.</summary>
        public void Draw(Creation c, float yaw, float pitch, Vector3? stare, float mood, float clock, float dt)
        {
            var g = c.G[who];
            thrown += dt; caught += dt; struck += dt; startled += dt;
            blink -= dt;
            if (blink < -0.12f) blink = Random.Range(1.6f, 5f);
            if (stare.HasValue) Table.Look(who, stare.Value, out yaw, out pitch);

            float breath = Mathf.Sin(clock * 1.25f + who * 2f), leaning = g.Act == Act.Good || g.Act == Act.Bad ? 0.05f : g.Act == Act.Ice ? 0.03f : 0f;
            pull = Mathf.Lerp(pull, leaning, 1f - Mathf.Exp(-dt * 6f));
            root.localPosition = new Vector3(0f, 0f, side * Table.EyeOut);
            root.localRotation = Quaternion.Euler(0f, who == 0 ? 0f : 180f, 0f);
            Vector3 body = new Vector3(0f, 0.003f * breath - (mood < 0f ? 0.03f : 0f), pull * 0.7f);
            torso.localPosition = new Vector3(0f, 0.60f, 0f) + body * 0.5f;
            torso.localRotation = Quaternion.Euler(pull * 60f + 0.6f * breath + (mood < 0f ? 7f : 0f), Mathf.Clamp(yaw, -60f, 60f) * 0.12f, 0f);
            head.localPosition = Neck + body;
            head.localRotation = Quaternion.Euler(-Mathf.Clamp(pitch, -50f, 30f) * 0.72f, Mathf.Clamp(yaw, -75f, 75f) * 0.85f, mood < 0f ? 6f : 1.5f * Mathf.Sin(clock * 0.31f + who));

            Vector3 look = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
            Quaternion gaze = Quaternion.Euler(-pitch, yaw, 0f);
            Pieces(c, g, look, gaze, clock, dt);
            Left(g, look, gaze, mood, clock, dt);
            Right(g, look, gaze, mood, clock, dt);
            placed = true;
            foreach (var arm in arms) arm.Reach(body);

            // The teaspoon is between thumb and finger, or stands in the sugar for as long as the hand is needed
            var right = arms[1];
            bool holds = right.Pose == Pose.Hold;
            if (holds)
            {
                spoon.localRotation = right.Turn * Quaternion.Euler(-16f, -6f, 0f);
                spoon.localPosition = right.At + right.Turn * new Vector3(-0.030f, 0.004f, 0.112f);
            }
            else
            {
                spoon.localRotation = Quaternion.Euler(56f, 28f, 0f);
                spoon.localPosition = Sugar - spoon.localRotation * new Vector3(0f, 0f, 0.075f);
            }
            GodsLook.Show(lump, holds && (thrown < 0.10f || thrown > 0.60f));
            // One that was caught still burns
            bool burns = g.Ember > 0;
            GodsLook.Paint(lump, burns ? 0.95f + 0.05f * Mathf.Sin(clock * 21f) : 0.12f, 1f, false, 0f, burns ? new Color(1f, 0.52f, 0.16f) : Color.white);

            int cell = (int)Face.Calm;
            if (mood > 0f) cell = (int)Face.Calm;
            if (g.Act == Act.Ice || g.Act == Act.Good || g.Act == Act.Bad || startled < 1.3f || stare.HasValue && mood >= 0f) cell = (int)Face.Oh;
            if (struck < 2.2f || mood < 0f) cell = (int)Face.Upset;
            if (blink < 0f && cell != (int)Face.Oh) cell = (int)Face.Shut;
            GodsLook.Paint(face, 0.10f, 1f, false, cell * 0.25f);
            GodsLook.Paint(hair, 0.06f);
        }

        /// <summary>The sun and the cloud come when they're needed.</summary>
        void Pieces(Creation c, God g, Vector3 look, Quaternion gaze, float clock, float dt)
        {
            bool shines = g.Act == Act.Sun, rains = g.Act == Act.Rain;
            sun = Mathf.MoveTowards(sun, shines ? 1f : 0f, dt * 7f);
            wet = Mathf.MoveTowards(wet, rains ? 1f : 0f, dt * 7f);
            if (shines || rains || !placed)
            {
                Vector3 on = g.On.Planet == who ? Local(g.On.At) : Planet - look * Table.Radius;
                at = Vector3.Lerp(at, on, placed && sun + wet > 0.3f ? 1f - Mathf.Exp(-dt * 16f) : 1f);
            }
            Vector3 lamp = at + gaze * new Vector3(-0.075f, 0.066f, -0.085f), puff = at + gaze * new Vector3(-0.030f, 0.122f, -0.055f);
            bulb.localPosition = lamp; bulb.localRotation = Quaternion.Euler(4f * Mathf.Sin(clock * 3.1f), 0f, 5f * Mathf.Sin(clock * 2.3f));
            cloud.localPosition = puff; cloud.localRotation = Quaternion.Euler(0f, 20f * Mathf.Sin(clock * 0.7f), 0f);
            float squeeze = 0.10f * Mathf.Sin(clock * 9f);
            cloud.localScale = new Vector3(1.05f - squeeze, 0.95f + squeeze, 1.05f - squeeze) * Mathf.Max(0.01f, 0.85f * wet);
            bulb.localScale = Vector3.one * Mathf.Max(0.01f, sun);
            if (bulb.gameObject.activeSelf != sun > 0.02f) bulb.gameObject.SetActive(sun > 0.02f);
            if (cloud.gameObject.activeSelf != wet > 0.02f) cloud.gameObject.SetActive(wet > 0.02f);
            GodsLook.Paint(lit, 0f, 1f, false, 0f, Color.Lerp(new Color(0.5f, 0.35f, 0.2f), Color.white, sun));
            Held = root.TransformPoint(shines ? lamp : puff);
            GodsLook.Sun(who, root.TransformPoint(lamp), sun * (1.0f + 0.06f * Mathf.Sin(clock * 47f)));
        }

        /// <summary>How the hand must be turned to hold something upright in its fist, with the arm coming from there.</summary>
        static Quaternion Fist(Vector3 way, Vector3 up) => Quaternion.LookRotation(way, Vector3.Cross(way, up));

        void Go(Arm arm, Pose pose, Vector3 to, Quaternion turn, float fast, float dt)
        {
            float k = placed ? 1f - Mathf.Exp(-dt * fast) : 1f;
            arm.At = Vector3.Lerp(arm.At, to, k);
            arm.Turn = placed ? Quaternion.Slerp(arm.Turn, turn, k) : turn;
            arm.Pose = pose;
        }

        void Left(God g, Vector3 look, Quaternion gaze, float mood, float clock, float dt)
        {
            var arm = arms[0];
            arm.Wing = Mathf.Lerp(arm.Wing, wet > 0.02f ? 2.4f : sun > 0.02f ? 1.3f : 0.55f, placed ? 1f - Mathf.Exp(-dt * 14f) : 1f);
            if (sun > 0.02f && g.Act != Act.Rain)
            {
                Vector3 hold = bulb.localPosition + bulb.localRotation * new Vector3(0f, 0.062f, 0f), way = (hold - new Vector3(-0.19f, 1.02f, 0.06f)).normalized;
                var turn = Fist(way, Vector3.up);
                Go(arm, Pose.Grip, hold - turn * new Vector3(0f, -0.022f, 0.086f), turn, 26f, dt);
            }
            else if (wet > 0.02f)
            {
                Vector3 way = new Vector3(1f, -0.12f, 0.45f).normalized; // from the side: their own arm must not be in the way
                var turn = Quaternion.LookRotation(way, new Vector3(0.1f, 1f, 0f));
                Go(arm, Pose.Cup, cloud.localPosition + new Vector3(0f, 0.045f, 0f) - turn * new Vector3(0f, 0f, 0.085f), turn, 26f, dt);
            }
            else if (mood > 0f) Go(arm, Pose.Flat, new Vector3(-0.30f, 1.50f + 0.03f * Mathf.Sin(clock * 6f), 0.12f), Quaternion.LookRotation(new Vector3(-0.1f, 1f, 0.1f), new Vector3(0f, 0.1f, -1f)), 8f, dt);
            else if (mood < 0f) Go(arm, Pose.Flat, new Vector3(-0.13f, 1.33f, 0.13f), Quaternion.LookRotation(new Vector3(0.35f, 0.9f, 0.05f), new Vector3(-0.2f, 0f, 1f)), 6f, dt);
            else Go(arm, Pose.Flat, new Vector3(-0.235f, 0.764f, 0.335f + 0.003f * Mathf.Sin(clock * 1.1f)), Quaternion.LookRotation(new Vector3(0.32f, -0.03f, 1f), Vector3.up), 11f, dt);
        }

        void Right(God g, Vector3 look, Quaternion gaze, float mood, float clock, float dt)
        {
            var arm = arms[1];
            float spin = g.Spin.magnitude;
            arm.Wing = Mathf.Lerp(arm.Wing, spin > 14f ? 2f : 0.55f, placed ? 1f - Mathf.Exp(-dt * 14f) : 1f);
            if (mood > 0f) { Go(arm, Pose.Hold, new Vector3(0.30f, 1.47f + 0.03f * Mathf.Sin(clock * 6f + 1f), 0.14f), Quaternion.LookRotation(new Vector3(0.1f, 1f, 0.2f), new Vector3(0f, 0.2f, -1f)), 8f, dt); return; }
            if (caught < 0.34f) { Go(arm, Pose.Grip, Vector3.Lerp(caughtAt, Eyes + look * 0.40f, Mathf.Clamp01(caught / 0.34f)) - look * 0.10f, Quaternion.LookRotation(look, gaze * new Vector3(-0.4f, 1f, 0f)), 40f, dt); return; }
            if (g.Act == Act.Good || g.Act == Act.Bad)
            {
                // Behind the back of the hand, so that nobody else hears it
                Go(arm, Pose.Cup, Eyes + gaze * new Vector3(0.115f, -0.135f, 0.095f), gaze * Quaternion.LookRotation(new Vector3(-0.30f, 0.92f, 0.30f), new Vector3(0.95f, 0.25f, 0.1f)), 16f, dt);
                return;
            }
            bool far = g.On.Planet == 1 - who || Mathf.Abs(Pitch(look)) < 26f;
            if (g.Act == Act.Ice) { Go(arm, Pose.Flat, Eyes + gaze * new Vector3(0.10f, -0.165f, 0.10f), gaze * Quaternion.LookRotation(new Vector3(-0.35f, 0.20f, 0.95f), new Vector3(0f, -1f, 0.15f)), 16f, dt); return; }
            if (thrown < 0.42f)
            {
                // A flick: back, and forward
                float k = thrown / 0.42f, snap = k < 0.25f ? -k / 0.25f : Mathf.Lerp(1.3f, 0f, (k - 0.25f) / 0.75f);
                Go(arm, Pose.Hold, Eyes + gaze * new Vector3(0.115f, -0.120f + 0.02f * snap, 0.300f + 0.07f * snap), gaze * Quaternion.Euler(-32f + 34f * snap, -16f, 14f), 38f, dt);
                return;
            }
            if (spin > 14f)
            {
                // Along with the ground, and back again
                swipe = Mathf.Repeat(swipe + spin * dt / 46f, 1f);
                Vector3 way = new Vector3(g.Spin.x, g.Spin.y, 0f) / spin;
                float k = (swipe < 0.72f ? swipe / 0.72f : 1f - (swipe - 0.72f) / 0.28f) - 0.5f, up = swipe < 0.72f ? 0f : 0.03f * Mathf.Sin((swipe - 0.72f) / 0.28f * Mathf.PI);
                Vector3 n = (new Vector3(0.80f, 0.42f, -0.42f) + new Vector3(way.x * 0.35f, way.y * 0.6f, -way.x * 0.25f) * k).normalized, spot = Planet + n * (Table.Radius + 0.016f + up);
                var turn = Quaternion.LookRotation(Vector3.Cross(n, new Vector3(0.75f, 0.1f, 0.6f)).normalized, n);
                Go(arm, Pose.Hold, spot - turn * new Vector3(0f, 0f, 0.105f), turn, 22f, dt);
                return;
            }
            // Close to what they look at, but not in the way. It trembles a little
            Vector3 rest = far ? Eyes + gaze * new Vector3(0.128f, -0.150f, 0.315f) : new Vector3(0.225f, 1.005f, 0.285f);
            rest += new Vector3(0.002f * Mathf.Sin(clock * 2.7f), 0.003f * Mathf.Sin(clock * 1.9f), 0f);
            Go(arm, Pose.Hold, rest, far ? gaze * Quaternion.Euler(-34f, -16f, 16f) : Quaternion.LookRotation(new Vector3(-0.22f, 0.62f, 0.75f), new Vector3(-0.42f, 0.72f, -0.55f)), 9f, dt);
        }

        static float Pitch(Vector3 look) => Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg;
    }
}
