using System.Globalization;
using Claim.Sim;
using UnityEngine;

namespace Claim
{
    /// <summary>
    /// One of the two on screen: a bent astronaut with a cutter in the right hand. There are no animations. Body, arms and legs are
    /// put where flying, aiming and hauling want them, and follow a little late.
    /// </summary>
    public sealed class ClaimMiner
    {
        const int Hips = 0, Spine = 1, Chest = 2, Neck = 3, Head = 4, ArmL = 5, ForeL = 6, HandL = 7, ArmR = 8, ForeR = 9, HandR = 10, ThighL = 11, CalfL = 12, FootL = 13, ThighR = 14, CalfR = 15, FootR = 16, Bones = 17;
        static readonly int[] parent = { -1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15 };

        readonly Vector3[] joint = new Vector3[Bones], tail = new Vector3[Bones]; // where they are in the file
        readonly Vector3[] at = new Vector3[Bones];
        readonly Quaternion[] turn = new Quaternion[Bones];
        readonly Matrix4x4[] bent = new Matrix4x4[Bones];
        readonly Matrix4x4 lies;
        readonly MeshRenderer skin;
        readonly Renderer cutter;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly int who;

        Vector3 drift, push, was, reach, grab;
        Quaternion body = Quaternion.identity, tumble = Quaternion.identity;
        float flash, spin, dazed, aim, pull, kick, seed;
        bool placed;

        public Vector3 At { get; private set; }
        /// <summary>How fast it goes, smoothed.</summary>
        public Vector3 Vel => drift;
        public Vector3 Muzzle { get; private set; }
        public Vector3 Hook => at[Hips] + turn[Hips] * new Vector3(0f, 0.07f, -0.30f);
        public Vector3 Glove => at[HandL] + turn[HandL] * (tail[HandL] - joint[HandL]) * 1.4f;
        public Vector3 HeadAt => at[Head] + turn[Head] * new Vector3(0f, 0.16f, 0.02f);
        public Vector3 HeadWay => turn[Head] * Vector3.forward;
        public Vector3 Jet(int side) => at[Chest] + turn[Chest] * new Vector3(side == 0 ? -0.235f : 0.235f, -0.42f, -0.3f);
        public Vector3 JetWay => turn[Chest] * Vector3.down;

        public ClaimMiner(Transform parent, int who)
        {
            this.who = who;
            seed = who * 3.7f;
            var go = new GameObject("Miner " + (who + 1));
            go.transform.SetParent(parent, false);
            ClaimLook.Part("Miner" + who, "Body", out var mesh, out lies);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            skin = go.AddComponent<MeshRenderer>();
            ClaimLook.Plain(skin, ClaimLook.Suit());
            cutter = ClaimLook.Put("Kit", "Cutter", parent, ClaimLook.Skin());
            Read(who);
            for (int k = 0; k < Bones; k++) turn[k] = Quaternion.identity;
        }

        /// <summary>Where the bones are: written by Art/ClaimJumpers/miner.py along with the model.</summary>
        void Read(int who)
        {
            var file = Resources.Load<TextAsset>("ClaimJumpers/Bones");
            if (file == null) { Debug.LogError("Missing: Resources/ClaimJumpers/Bones"); return; }
            int k = 0;
            foreach (var line in file.text.Split('\n'))
            {
                var w = line.Trim().Split(' ');
                if (w.Length < 8 || w[0] != who.ToString() || k >= Bones) continue;
                float N(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
                joint[k] = new Vector3(N(2), N(3), N(4)); tail[k++] = new Vector3(N(5), N(6), N(7));
            }
        }

        public void Jump() { placed = false; flash = dazed = kick = 0f; }
        public void Flash(float much) => flash = Mathf.Max(flash, much);
        /// <summary>Something has hit it from that side, or it has thrown something.</summary>
        public void Kick(float much) => kick = Mathf.Max(kick, much);

        public void Update(Dig d, Vector3 pos, float yaw, float pitch, float dt)
        {
            var m = d.M[who];
            Vector3 vel = m.Vel;
            if (!placed) { drift = vel; push = Vector3.zero; was = vel; }
            float soft = 1f - Mathf.Exp(-dt * 7f);
            if (dt > 0f)
            {
                push = Vector3.Lerp(push, Vector3.ClampMagnitude((vel - was) / dt, 60f), 1f - Mathf.Exp(-dt * 5f));
                drift = Vector3.Lerp(drift, vel, soft);
            }
            was = vel;
            At = pos;
            flash = Mathf.MoveTowards(flash, 0f, dt * 5f);
            kick = Mathf.MoveTowards(kick, 0f, dt * 3f);
            dazed = Mathf.MoveTowards(dazed, m.Awake ? 0f : 1f, dt * (m.Awake ? 2.5f : 6f));

            // The body leans into where it goes: flat out like a swimmer at speed
            var look = Miner.Look(yaw, pitch);
            Vector3 go = Quaternion.Inverse(look) * drift;
            float ahead = Mathf.Clamp(go.z / 26f, -1f, 1.2f), side = Mathf.Clamp(go.x / 22f, -1f, 1f);
            var want = Miner.Look(yaw, pitch * 0.55f) * Quaternion.Euler(ahead > 0f ? 10f + ahead * 52f : 10f + ahead * 34f, 0f, -side * 34f);
            if (dazed > 0f)
            {
                spin += dt * 150f * dazed;
                tumble = Quaternion.AngleAxis(spin, new Vector3(0.6f, 0.35f, 0.72f).normalized);
                want = Quaternion.Slerp(want, want * tumble, dazed);
            }
            else spin = 0f;
            body = placed ? Quaternion.Slerp(body, want, dazed > 0.5f ? 1f : 1f - Mathf.Exp(-dt * 10f)) : want;

            float t = Time.time + seed, idle = Mathf.Sin(t * 1.3f), other = Mathf.Sin(t * 0.9f + 1.7f);
            Vector3 fwd = look * Vector3.forward;

            // Hips, back and head. What it flies by is the middle of the body
            turn[Hips] = body;
            at[Hips] = pos - body * new Vector3(0f, 0.12f, 0f);
            Bend(Spine, body * Quaternion.Euler(idle * 1.5f - 3f, 0f, other));
            Bend(Chest, Quaternion.Slerp(body, look, 0.18f * (1f - dazed)) * Quaternion.Euler(-6f + idle * 2f, 0f, 0f));
            Bend(Neck, Quaternion.Slerp(turn[Chest], look, 0.35f * (1f - dazed)));
            Bend(Head, Quaternion.Slerp(turn[Chest], look, 0.9f * (1f - dazed)) * Quaternion.Euler(dazed * 20f, 0f, dazed * 18f));

            // Legs trail behind the push, like in water
            Vector3 lag = Quaternion.Inverse(body) * push / 40f;
            for (int s = 0; s < 2; s++)
            {
                int thigh = s == 0 ? ThighL : ThighR;
                float own = Mathf.Sin(t * 1.1f + s * 2.4f), near = s == 0 ? 1f : -1f;
                float swing = Mathf.Lerp(26f + near * 9f, -3f + near * 4f, Mathf.Clamp01(Mathf.Abs(ahead) * 1.4f)) - lag.z * 30f + own * 4f, knee = Mathf.Lerp(48f - near * 8f, 14f, Mathf.Clamp01(Mathf.Abs(ahead) * 1.4f)) + Mathf.Max(0f, lag.z) * 34f + own * 5f + dazed * 24f;
                float spread = near * (5f + dazed * 10f) + lag.x * 16f;
                Bend(thigh, body * Quaternion.Euler(-swing, 0f, -spread));
                Bend(thigh + 1, body * Quaternion.Euler(-swing + Mathf.Max(4f, knee), 0f, -spread * 0.7f));
                Bend(thigh + 2, body * Quaternion.Euler(-swing + knee + 28f, 0f, -spread * 0.5f));
            }

            // The right arm holds the cutter, on what is being cut; the left one reaches for the ore that is drawn in
            aim = Mathf.MoveTowards(aim, m.Cutting ? 1f : 0f, dt * 8f);
            pull = Mathf.MoveTowards(pull, m.Drawing >= 0 && m.Awake ? 1f : 0f, dt * 6f);
            var chest = turn[Chest];
            Vector3 shoulder = Joint(ArmR), spot = m.Target == Aim.Nothing ? d.Eye(pos, look, d.Time) + fwd * 40f : m.Spot, point = Dig.Unit(spot - shoulder, fwd);
            if (Vector3.Dot(point, fwd) < 0.4f) point = fwd;
            Vector3 ready = shoulder + look * new Vector3(0.10f, -0.40f, 0.42f - kick * 0.12f), firing = shoulder + point * (0.60f - kick * 0.1f) + look * new Vector3(0.03f, -0.10f, 0f);
            Vector3 loose = shoulder + chest * new Vector3(0.42f, -0.15f + 0.1f * idle, 0.25f);
            reach = Vector3.Lerp(ready, firing, Mathf.SmoothStep(0f, 1f, aim));
            Arm(ArmR, Vector3.Lerp(reach, loose, dazed), chest * new Vector3(0.75f, -0.65f, -0.35f));
            var hold = Quaternion.LookRotation(Vector3.Slerp(Dig.Unit(fwd * 0.9f + look * Vector3.up * -0.12f, fwd), point, aim), look * Vector3.up);
            if (dazed > 0f) hold = Quaternion.Slerp(hold, turn[ForeR] * Quaternion.Euler(70f, 0f, 0f), dazed);
            var grip = at[HandR] + turn[HandR] * (tail[HandR] - joint[HandR]) * 0.7f;
            var tool = cutter.transform.parent;
            tool.SetPositionAndRotation(grip, hold);
            Muzzle = grip + hold * new Vector3(0f, 0.19f, 0.72f);

            Vector3 left = Joint(ArmL), rest = left + body * new Vector3(-0.38f - 0.06f * other, -0.44f + 0.05f * idle - 0.1f * ahead, 0.16f - 0.34f * Mathf.Max(0f, ahead));
            if (m.Drawing >= 0 && d.Pieces[m.Drawing].There) grab = Dig.Unit(d.Pieces[m.Drawing].Pos - left, fwd);
            Vector3 toward = left + (grab == Vector3.zero ? fwd : grab) * 0.62f;
            // Behind, on the line, while there is something on it
            if (m.Count > 0) rest = Vector3.Lerp(rest, left + body * new Vector3(-0.16f, -0.58f, -0.10f), 0.7f);
            Arm(ArmL, Vector3.Lerp(Vector3.Lerp(rest, toward, Mathf.SmoothStep(0f, 1f, pull)), left + chest * new Vector3(-0.42f, -0.1f - 0.1f * idle, 0.25f), dazed), chest * new Vector3(-0.75f, -0.55f, -0.45f));

            for (int k = 0; k < Bones; k++) bent[k] = Matrix4x4.TRS(at[k], turn[k], Vector3.one) * Matrix4x4.Translate(-joint[k]) * lies;
            placed = true;

            bool safe = m.Safe > 0f;
            float blink = safe ? 0.25f + 0.25f * Mathf.Sin(Time.time * 18f) : 0f;
            ClaimLook.Dress(block, ClaimLook.Of(who), Mathf.Max(flash, blink), m.Heat, m.Awake ? 1f : 0.15f);
            cutter.SetPropertyBlock(block);
            ClaimLook.Bend(block, bent);
            skin.SetPropertyBlock(block);
            block.Clear();
            skin.localBounds = new Bounds(pos, Vector3.one * 5f);
        }

        /// <summary>Where a bone hangs from the one before it.</summary>
        Vector3 Joint(int k) => at[parent[k]] + turn[parent[k]] * (joint[k] - joint[parent[k]]);

        void Bend(int k, Quaternion q) { at[k] = Joint(k); turn[k] = q; }

        /// <summary>Upper arm, forearm and hand, so that the hand gets to `to`, or as near as it can. pole: where the elbow points.</summary>
        void Arm(int upper, Vector3 to, Vector3 pole)
        {
            Vector3 from = Joint(upper), way = to - from;
            float a = (joint[upper + 1] - joint[upper]).magnitude, b = (joint[upper + 2] - joint[upper + 1]).magnitude, far = Mathf.Clamp(way.magnitude, Mathf.Abs(a - b) + 0.05f, a + b - 0.004f);
            way = Dig.Unit(way, Vector3.forward);
            // How far along the way the elbow is, and how far off it
            float along = (a * a - b * b + far * far) / (2f * far), off = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 side = Dig.Unit(pole - way * Vector3.Dot(pole, way), Vector3.up), elbow = from + way * along + side * off, hand = from + way * far;
            var chest = turn[Chest];
            Swing(upper, chest, elbow - from);
            Swing(upper + 1, turn[upper], hand - elbow);
            Bend(upper + 2, turn[upper + 1]);
        }

        /// <summary>Turns a bone so that it runs that way, with no more twist than it has to have.</summary>
        void Swing(int k, Quaternion before, Vector3 way)
        {
            Vector3 rest = before * (joint[k + 1] - joint[k]);
            Bend(k, Quaternion.FromToRotation(rest, way) * before);
        }
    }
}
