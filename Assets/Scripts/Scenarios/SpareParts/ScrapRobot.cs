using System.Collections.Generic;
using Scrap.Sim;
using UnityEngine;

namespace Scrap
{
    /// <summary>
    /// One robot, made from how it is built, plate by plate. It shows exactly what the fight has done to it: a square of armour that
    /// has worn through is a hole you can look into, a dent is as deep as it is, and what is broken off is gone.
    /// </summary>
    public sealed class ScrapRobot
    {
        const int Fine = 4; // how often a square of a plate is divided, to bend
        const float Deep = 0.085f, Wide = 0.21f; // how far a full dent goes in, and how far round it bends the metal

        static readonly int paint = Shader.PropertyToID("_Paint"), second = Shader.PropertyToID("_Second"), bare = Shader.PropertyToID("_Bare"), look = Shader.PropertyToID("_Look"), roll = Shader.PropertyToID("_Roll");
        static readonly Vector4[] metals = { new Vector4(0.86f, 0.86f, 0.82f, 0.55f), new Vector4(0.78f, 0.79f, 0.81f, 0.30f), new Vector4(0.62f, 0.60f, 0.58f, 0.34f), new Vector4(0.50f, 0.51f, 0.54f, 0.24f), new Vector4(0.1f, 0.1f, 0.1f, 0.30f) };

        public readonly Transform Root;
        public readonly Material Metal;
        readonly int player;
        readonly Shop shop = new Shop();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly float[] wear = new float[Rules.Cells], dent = new float[Rules.Cells];
        readonly Vector3[] pushed = new Vector3[Rules.Cells];
        readonly Vector3[] middles = new Vector3[Rules.Cells];
        readonly Transform[] feet = new Transform[6];
        readonly MeshRenderer[] feetSeen = new MeshRenderer[6];
        Build build;
        bool made;
        Spec spec;
        Mesh hull;
        Transform gear, weapon, blade, righter, prop;
        GameObject lights, frame;
        MeshRenderer blur;
        float turned, sawTurned, kick = 9f, flat;
        int since;

        /// <summary>For what flies off: what it looks like, and how big it is.</summary>
        public Mesh WheelMesh { get; private set; }
        public Mesh WeaponMesh { get; private set; }
        public Spec Spec => spec;

        public ScrapRobot(Transform parent, int player)
        {
            this.player = player;
            Root = new GameObject("Robot " + (player + 1)).transform;
            Root.SetParent(parent, false);
            Metal = Shop.Metal();
        }

        public void Destroy() { foreach (var m in meshes) Object.Destroy(m); if (hull != null) Object.Destroy(hull); Object.Destroy(Metal); if (Root != null) Object.Destroy(Root.gameObject); }

        // ---------------------------------------------------------------- every frame

        /// <summary>Puts it where it is. The robot's parts are where the fight says, or a bit of the way there.</summary>
        public void Show(Robot r, Vector3 at, Quaternion turn, float angle, float dt)
        {
            if (!made || !build.Same(r.Build)) Make(r);
            Root.localPosition = at;
            Root.localRotation = turn;
            Damage(r);

            // Wheels.
            int n = spec.Drive.Feet;
            bool legs = build.Drive == Drive.Legs, tracks = build.Drive == Drive.Tracks;
            for (int i = 0; i < n; i++)
            {
                if (feet[i] == null) continue;
                bool there = tracks ? r.Feet[i % 2] + r.Feet[i % 2 + 2] + r.Feet[i % 2 + 4] > 0f : r.Feet[i] > 0f;
                if (feetSeen[i].enabled != there) feetSeen[i].enabled = there;
                float gone = i % 2 == 0 ? r.RollLeft : r.RollRight;
                if (legs)
                {
                    // Three at a time, while the others hold it up.
                    float step = Mathf.Repeat(gone / 0.34f + r.RollSide / 0.34f + ((i / 2 + i) % 2 == 0 ? 0f : 0.5f), 1f);
                    float swing = step < 0.5f ? 1f - 4f * step : -3f + 4f * step, up = step < 0.5f ? 0f : Mathf.Sin((step - 0.5f) * 2f * Mathf.PI);
                    feet[i].localRotation = Quaternion.Euler(0f, swing * 13f * (i % 2 == 0 ? 1f : -1f), up * 17f * (i % 2 == 0 ? -1f : 1f));
                }
                else if (!tracks && build.Drive != Drive.Hover)
                {
                    float hurt = 1f - r.Feet[i];
                    feet[i].localRotation = Quaternion.Euler(0f, 0f, hurt * 9f * (i % 2 == 0 ? 1f : -1f)) * Quaternion.Euler(gone / spec.Drive.Radius * Mathf.Rad2Deg % 360f, 0f, 0f);
                }
            }
            if (prop != null) prop.localRotation = Quaternion.Euler(0f, (flat += dt * (r.Powered ? 1700f : 0f)) % 360f, 0f);

            // The weapon.
            bool armed = r.Armed;
            if (weapon != null && weapon.gameObject.activeSelf != armed) weapon.gameObject.SetActive(armed);
            float fast = 0f;
            if (spec.Weapon.Spins)
            {
                if (dt > 0f) turned = angle;
                weapon.localRotation = Quaternion.AngleAxis(turned * Mathf.Rad2Deg, spec.Axis);
                fast = Mathf.Clamp01(Mathf.Abs(r.Rate) / spec.Weapon.Rate * 1.6f - 0.25f);
            }
            else if (build.Weapon != Weapon.Flame && build.Weapon != Weapon.Ram)
            {
                Vector3 arm = Box.Arm(r, angle);
                weapon.localRotation = Quaternion.AngleAxis(-Mathf.Atan2(arm.y, arm.z) * Mathf.Rad2Deg, Vector3.right);
                if (blade != null) { sawTurned = (sawTurned + r.Rate * dt * Mathf.Rad2Deg) % 360f; blade.localRotation = Quaternion.Euler(sawTurned, 0f, 0f); fast = Mathf.Clamp01(r.Rate / spec.Weapon.Rate); }
            }
            if (blur != null) blur.enabled = armed && fast > 0.3f;

            if (righter != null)
            {
                kick += dt;
                float out_ = kick < 0.12f ? kick / 0.12f : Mathf.Clamp01(1.3f - kick);
                righter.localRotation = Quaternion.Euler(-100f * out_, 0f, 0f);
            }
            if (lights != null && lights.activeSelf != r.Powered) lights.SetActive(r.Powered);

            Metal.SetVector(look, new Vector4((int)build.Shape + ((int)build.Weapon & 1) * 2 % 5, build.Metal == Sim.Metal.Plastic ? 0f : build.Metal == Sim.Metal.Carbon ? 2f : 1f, Mathf.Clamp01(r.Heat), Mathf.Clamp01(soot = Mathf.Max(soot, Mathf.Max(r.Heat * 0.5f - 0.1f, r.Fire > 0f ? 0.5f : 0f)))));
            Metal.SetVector(roll, new Vector4(r.RollLeft, r.RollRight, 0f, 0f));
        }
        float soot;

        public void Kick() => kick = 0f;

        // ---------------------------------------------------------------- putting it together

        Transform Part(string name, Transform under, Vector3 at, Mesh mesh)
        {
            var t = new GameObject(name).transform;
            t.SetParent(under, false);
            t.localPosition = at;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = Metal;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            t.gameObject.layer = Root.gameObject.layer;
            return t;
        }
        Mesh Keep(string name) { var m = shop.Bake(name); meshes.Add(m); return m; }

        void Make(Robot r)
        {
            made = true;
            build = r.Build;
            spec = r.Spec;
            soot = 0f;
            foreach (var m in meshes) Object.Destroy(m);
            meshes.Clear();
            if (gear != null) Object.Destroy(gear.gameObject);
            gear = new GameObject("Gear").transform;
            gear.SetParent(Root, false);
            blade = righter = prop = null;
            blur = null;
            lights = null;
            for (int i = 0; i < 6; i++) { feet[i] = null; feetSeen[i] = null; }
            Color c = global::Make.PlayerColors[player];
            Metal.SetVector(paint, c);
            Metal.SetVector(second, player == 0 ? new Vector4(0.96f, 0.93f, 0.86f, 1f) : new Vector4(0.95f, 0.96f, 0.98f, 1f));
            Metal.SetVector(bare, metals[(int)build.Metal]);
            for (int i = 0; i < Rules.Cells; i++) middles[i] = spec.CellAt(i);

            if (hull == null) hull = new Mesh { name = "Hull", hideFlags = HideFlags.DontUnloadUnusedAsset };
            Part("Hull", gear, Vector3.zero, hull);
            for (int i = 0; i < Rules.Cells; i++) wear[i] = -1f;
            Fixed();
            Drives();
            Weapons();
        }

        /// <summary>What is bolted on and stays as it is.</summary>
        void Fixed()
        {
            float x = spec.Half(0), y = spec.Half(1), z = spec.Half(2), t = spec.Shape.SlopeTop;
            Vector3 m = spec.Middle;
            shop.In(m);
            // The frame the plates are bolted to.
            Vector3 P(int i) => new Vector3((i & 1) == 0 ? -x : x, (i & 2) == 0 ? -y : y, (i & 4) == 0 ? -z : (i & 2) == 0 ? z : z - t) * 0.985f;
            for (int i = 0; i < 8; i++) for (int b = 1; b < 8; b <<= 1) if ((i & b) == 0) shop.Rod(P(i), P(i | b), 0.011f, 0.011f, Stuff.Dark, 8, false);
            // What is inside, to be seen once there's a hole.
            var yellow = new Stuff(Stuff.Inside, new Color(0.95f, 0.68f, 0.08f), 0f, 0.4f);
            var board = new Stuff(Stuff.Inside, new Color(0.10f, 0.50f, 0.25f), 0f, 0.35f);
            var motor = new Stuff(Stuff.Inside, new Color(0.55f, 0.56f, 0.60f), 0.7f, 0.35f);
            var cable = new Stuff(Stuff.Inside, new Color(0.85f, 0.12f, 0.08f), 0f, 0.5f);
            Vector3 In(Part p) => spec.Parts[(int)p] - m;
            float fit = Mathf.Min(0.075f, y * 0.55f);
            shop.Box(In(Sim.Part.Battery), new Vector3(x * 0.42f, fit, z * 0.20f), yellow, 0.01f);
            for (int s = -1; s <= 1; s += 2) shop.Box(In(Sim.Part.Battery) + new Vector3(s * x * 0.2f, fit, 0f), new Vector3(0.012f, 0.006f, z * 0.2f), Stuff.Black, 0.002f);
            shop.Box(In(Sim.Part.Brain), new Vector3(0.07f, 0.008f, 0.09f), board, 0.002f);
            shop.Box(In(Sim.Part.Brain) + new Vector3(0f, 0.012f, 0.01f), new Vector3(0.022f, 0.008f, 0.022f), Stuff.Black, 0.002f);
            foreach (var p in new[] { Sim.Part.MotorLeft, Sim.Part.MotorRight })
            {
                Vector3 at = In(p);
                shop.Rod(at - Vector3.right * 0.08f, at + Vector3.right * 0.08f, fit * 0.8f, fit * 0.8f, motor, 12);
            }
            Vector3 w = In(Sim.Part.WeaponMotor);
            shop.Rod(w - Vector3.right * 0.10f, w + Vector3.right * 0.10f, fit, fit, motor, 14);
            shop.Pipe(0.007f, cable, 6, In(Sim.Part.Battery) + new Vector3(0.05f, fit, 0f), In(Sim.Part.Battery) + new Vector3(0.09f, fit * 0.9f, z * 0.3f), In(Sim.Part.Brain));
            shop.Pipe(0.007f, new Stuff(Stuff.Inside, new Color(0.1f, 0.1f, 0.12f), 0f, 0.5f), 6, In(Sim.Part.Battery) + new Vector3(-0.05f, fit, 0f), In(Sim.Part.Battery) + new Vector3(-0.10f, fit * 0.7f, z * 0.3f), w);

            // On the roof: a lid with its handles, the aerial, and what was chosen as the extra.
            float back = -z, front = z - t, deck = y + 0.012f + build.Top * 0.0016f;
            bool shell = build.Weapon == Weapon.Shell;
            if (build.Weapon != Weapon.Hammer && !shell)
            {
                float mid = Mathf.Lerp(back, front, 0.34f);
                for (int s = -1; s <= 1; s += 2) shop.Pipe(0.008f, Stuff.Steel, 8, new Vector3(s * x * 0.55f, deck - 0.01f, mid - 0.07f), new Vector3(s * x * 0.55f, deck + 0.035f, mid - 0.055f), new Vector3(s * x * 0.55f, deck + 0.035f, mid + 0.055f), new Vector3(s * x * 0.55f, deck - 0.01f, mid + 0.07f));
            }
            shop.Rod(new Vector3(-x * 0.78f, deck - 0.01f, back + 0.06f), new Vector3(-x * 0.78f, deck + 0.02f, back + 0.06f), 0.012f, 0.010f, Stuff.Black, 10);
            shop.Rod(new Vector3(-x * 0.78f, deck + 0.02f, back + 0.06f), new Vector3(-x * 0.80f, deck + 0.24f, back + 0.02f), 0.0035f, 0.002f, Stuff.Black, 6);
            shop.Rod(new Vector3(x * 0.78f, deck - 0.01f, back + 0.06f), new Vector3(x * 0.78f, deck + 0.012f, back + 0.06f), 0.022f, 0.022f, Stuff.Paint(new Color(0.9f, 0.1f, 0.06f)), 12); // the switch that turns it off
            switch (build.Extra)
            {
                case Extra.Battery:
                    shop.Box(new Vector3(0f, deck + 0.022f, back + 0.13f), new Vector3(x * 0.40f, 0.026f, 0.08f), Stuff.Yellow, 0.01f);
                    for (int i = -1; i <= 1; i++) shop.Box(new Vector3(i * x * 0.24f, deck + 0.05f, back + 0.13f), new Vector3(0.01f, 0.004f, 0.082f), Stuff.Black, 0.002f);
                    break;
                case Extra.Extinguisher:
                    shop.Rod(new Vector3(-0.10f, deck + 0.03f, back + 0.09f), new Vector3(0.09f, deck + 0.03f, back + 0.09f), 0.036f, 0.036f, Stuff.Paint(new Color(0.86f, 0.05f, 0.04f), 0.25f), 16);
                    shop.Rod(new Vector3(0.09f, deck + 0.03f, back + 0.09f), new Vector3(0.14f, deck + 0.03f, back + 0.09f), 0.018f, 0.012f, Stuff.Steel, 10);
                    break;
                case Extra.Mounts:
                    for (int s = -1; s <= 1; s += 2) for (int e = 0; e < 2; e++) shop.Rod(new Vector3(s * x * 0.84f, deck - 0.01f, Mathf.Lerp(back, front, 0.12f + 0.76f * e)), new Vector3(s * x * 0.84f, deck + 0.02f, Mathf.Lerp(back, front, 0.12f + 0.76f * e)), 0.030f, 0.024f, Stuff.Rubber, 12);
                    break;
                case Extra.Forks:
                    float low = -y - Spec.Clearance;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float at = s * x * 0.72f;
                        shop.Cut(new Vector3(at, 0f, 0f), Vector3.forward, Vector3.up, 0.007f, Stuff.Hard, new Vector2(z - 0.04f, -y * 0.2f), new Vector2(z + 0.03f, -y * 0.2f), new Vector2(z + 0.21f, low + 0.012f), new Vector2(z + 0.21f, low + 0.004f), new Vector2(z - 0.04f, low + 0.008f));
                        shop.Rod(new Vector3(at - 0.02f, -y * 0.35f, z + 0.012f), new Vector3(at + 0.02f, -y * 0.35f, z + 0.012f), 0.016f, 0.016f, Stuff.Dark, 10);
                    }
                    break;
            }
            if (spec.Drive.Feet == 2 && build.Weapon != Weapon.Bar) for (int s = -1; s <= 1; s += 2)
                shop.Turned(new Vector3(s * x * 0.5f, -y - Spec.Clearance + 0.012f, z * 0.86f - t * 0.1f), Vector3.up, Stuff.Hard, 12, new Vector2(0f, -0.008f), new Vector2(0.022f, 0f), new Vector2(0.026f, 0.03f));
            Part("Frame", gear, Vector3.zero, Keep("Frame"));

            // Its lights, in the colour of who drives it. They go out with it.
            Color c = global::Make.PlayerColors[player];
            shop.In(m);
            var glow = Stuff.Glows(c, 3.2f);
            for (int s = -1; s <= 1; s += 2)
                shop.Box(new Vector3(s * (x + 0.016f), y * 0.55f, -z * 0.55f), new Vector3(0.005f, 0.010f, 0.07f), glow, 0.002f);
            shop.Box(new Vector3(0f, y * 0.45f, -z - 0.016f), new Vector3(x * 0.4f, 0.010f, 0.005f), glow, 0.002f);
            shop.Rod(new Vector3(-x * 0.80f, deck + 0.235f, back + 0.02f), new Vector3(-x * 0.80f, deck + 0.25f, back + 0.02f), 0.007f, 0.007f, Stuff.Glows(c, 5f), 8);
            lights = Part("Lights", gear, Vector3.zero, Keep("Lights")).gameObject;

            if (build.Extra == Extra.Righter)
            {
                float arm = Mathf.Min(z * 1.1f, 0.5f), at = shell ? 0.09f : 0.03f;
                shop.Box(new Vector3(0f, 0f, arm * 0.5f), new Vector3(0.022f, 0.012f, arm * 0.5f), Stuff.Steel, 0.004f);
                shop.Rod(new Vector3(-0.05f, 0f, 0f), new Vector3(0.05f, 0f, 0f), 0.022f, 0.022f, Stuff.Dark, 12);
                shop.Box(new Vector3(0f, 0f, arm), new Vector3(0.05f, 0.014f, 0.02f), Stuff.Rubber, 0.006f);
                righter = Part("Self-righter", gear, m + new Vector3(x * 0.32f, deck + at, back + 0.10f), Keep("Self-righter"));
            }
        }

        void Drives()
        {
            float x = spec.Half(0), y = spec.Half(1), z = spec.Half(2), R = spec.Drive.Radius;
            Vector3 m = spec.Middle;
            shop.In(Vector3.zero);
            Color c = global::Make.PlayerColors[player];
            switch (build.Drive)
            {
                case Drive.Tracks:
                    // One loop for each side, round its three feet.
                    for (int s = 0; s < 2; s++)
                    {
                        float way = s == 0 ? -1f : 1f, front = spec.Feet[s].z - spec.Feet[2 + s].z, back = spec.Feet[4 + s].z - spec.Feet[2 + s].z, r = R - 0.006f, wide = 0.058f, high = Mathf.Min(0.05f, y);
                        var loop = new List<Vector2>();
                        for (int i = 0; i <= 8; i++) { float a = -Mathf.PI / 2f + i * Mathf.PI / 8f; loop.Add(new Vector2(front + Mathf.Cos(a) * r, Mathf.Sin(a) * r + (i > 4 ? high : 0f))); }
                        for (int i = 0; i <= 8; i++) { float a = Mathf.PI / 2f + i * Mathf.PI / 8f; loop.Add(new Vector2(back + Mathf.Cos(a) * r, Mathf.Sin(a) * r + (i < 4 ? high : 0f))); }
                        var belt = new Stuff(Stuff.Track, Color.black, 0f, 0.7f);
                        float gone = 0f;
                        for (int i = 0; i < loop.Count; i++)
                        {
                            Vector2 p = loop[i], q = loop[(i + 1) % loop.Count], d = q - p;
                            float len = d.magnitude;
                            Vector3 n = new Vector3(0f, -d.x, d.y).normalized;
                            int A(float side, Vector2 at, float u) => shop.Corner(new Vector3(side * wide, at.y, at.x), n, belt, u, s, Vector4.zero);
                            shop.Four(A(-1f, p, gone), A(1f, p, gone), A(1f, q, gone + len), A(-1f, q, gone + len));
                            for (int e = -1; e <= 1; e += 2) shop.Quad(new Vector3(e * wide, p.y, p.x), new Vector3(e * wide, q.y, q.x), new Vector3(e * wide, q.y * 0.86f, q.x * 0.98f), new Vector3(e * wide, p.y * 0.86f, p.x * 0.98f), Vector3.right * e, Stuff.Rubber);
                            gone += len;
                        }
                        for (int k = 0; k < 5; k++)
                        {
                            float at = Mathf.Lerp(front, back, k / 4f), rr = r * (k == 0 || k == 4 ? 0.80f : 0.62f), up = k == 0 || k == 4 ? 0f : -r * 0.2f;
                            shop.Rod(new Vector3(-wide * 0.9f, up, at), new Vector3(wide * 0.9f, up, at), rr, rr, Stuff.Dark, 14);
                            shop.Rod(new Vector3(way * wide * 0.8f, up, at), new Vector3(way * (wide + 0.008f), up, at), rr * 0.45f, rr * 0.4f, Stuff.Paint(c), 10);
                        }
                        shop.Box(new Vector3(-way * 0.02f, high * 0.5f, (front + back) * 0.5f), new Vector3(wide * 0.5f, r * 0.55f, (front - back) * 0.5f), Stuff.Black, 0.01f);
                        Foot(s, spec.Feet[2 + s], Keep("Track"));
                    }
                    WheelMesh = feet[0].GetComponent<MeshFilter>().sharedMesh;
                    break;
                case Drive.Legs:
                    for (int i = 0; i < 6; i++)
                    {
                        // From its hip on the hull, out and down.
                        float s = i % 2 == 0 ? -1f : 1f, hip = m.x + s * x;
                        Vector3 foot = spec.Feet[i], from = new Vector3(hip, m.y, foot.z), to = foot - from;
                        to.y -= R - 0.012f;
                        Vector3 knee = new Vector3(s * 0.15f, 0.09f, 0f);
                        shop.Rod(new Vector3(-s * 0.02f, 0f, -0.035f), new Vector3(-s * 0.02f, 0f, 0.035f), 0.036f, 0.036f, Stuff.Dark, 12);
                        shop.Rod(Vector3.zero, knee, 0.026f, 0.020f, Stuff.Paint(c), 10);
                        shop.Rod(new Vector3(0f, -0.03f, 0f), knee * 0.75f + new Vector3(0f, -0.02f, 0f), 0.009f, 0.009f, Stuff.Steel, 8);
                        shop.Rod(knee - Vector3.forward * 0.03f, knee + Vector3.forward * 0.03f, 0.028f, 0.028f, Stuff.Steel, 12);
                        shop.Rod(knee, to + Vector3.up * 0.02f, 0.021f, 0.014f, Stuff.Dark, 10);
                        shop.Turned(to, Vector3.up, Stuff.Rubber, 12, new Vector2(0f, -0.012f), new Vector2(0.032f, -0.010f), new Vector2(0.028f, 0.016f), new Vector2(0f, 0.022f));
                        Foot(i, from, Keep("Leg"));
                    }
                    WheelMesh = feet[1].GetComponent<MeshFilter>().sharedMesh;
                    break;
                case Drive.Hover:
                {
                    // A skirt all round, in four pieces, and a fan on top.
                    float low = -y - Spec.Clearance + 0.004f;
                    for (int i = 0; i < 4; i++)
                    {
                        float sx = i % 2 == 0 ? -1f : 1f, sz = i < 2 ? 1f : -1f, fz = i < 2 ? z - spec.Shape.SlopeTop * 0.15f : -z;
                        Vector3 off = m - spec.Feet[i];
                        shop.In(off);
                        shop.Pipe(0.045f, new Stuff(Stuff.Plain, new Color(0.17f, 0.17f, 0.19f), 0f, 0.62f), 12, new Vector3(0f, low + 0.045f, fz + sz * 0.02f), new Vector3(sx * (x - 0.02f), low + 0.045f, fz + sz * 0.02f), new Vector3(sx * (x + 0.035f), low + 0.045f, fz - sz * 0.05f), new Vector3(sx * (x + 0.035f), low + 0.045f, 0f));
                        shop.Pipe(0.012f, Stuff.Paint(c), 8, new Vector3(sx * (x + 0.035f), low + 0.095f, fz - sz * 0.05f), new Vector3(sx * (x + 0.035f), low + 0.095f, 0f));
                        shop.In(Vector3.zero);
                        Foot(i, spec.Feet[i], Keep("Skirt"));
                    }
                    WheelMesh = feet[0].GetComponent<MeshFilter>().sharedMesh;
                    float r = Mathf.Min(x * 0.42f, 0.16f);
                    Vector3 fan = m + new Vector3(0f, y + 0.03f, -z + r + 0.05f);
                    shop.In(fan);
                    shop.Turned(Vector3.zero, Vector3.up, Stuff.Dark, 24, new Vector2(r * 1.02f, -0.03f), new Vector2(r * 1.14f, -0.02f), new Vector2(r * 1.10f, 0.03f), new Vector2(r * 1.02f, 0.03f), new Vector2(r * 1.02f, -0.03f));
                    for (int i = 0; i < 4; i++) { var q = Quaternion.Euler(0f, i * 45f, 0f); shop.Rod(q * new Vector3(-r * 1.05f, 0.028f, 0f), q * new Vector3(r * 1.05f, 0.028f, 0f), 0.003f, 0.003f, Stuff.Steel, 6, false); }
                    Part("Fan", gear, Vector3.zero, Keep("Fan"));
                    shop.In(Vector3.zero);
                    for (int i = 0; i < 5; i++)
                    {
                        shop.In(Vector3.zero, Quaternion.Euler(0f, i * 72f, 0f));
                        shop.Box(new Vector3(0f, 0f, r * 0.52f), new Vector3(0.03f, 0.002f, r * 0.46f), Stuff.Paint(new Color(0.92f, 0.92f, 0.9f)), 0f, Quaternion.Euler(0f, 0f, 24f));
                    }
                    shop.In(Vector3.zero);
                    shop.Rod(new Vector3(0f, -0.02f, 0f), new Vector3(0f, 0.018f, 0f), 0.026f, 0.018f, Stuff.Black, 12);
                    prop = Part("Blades", gear, fan, Keep("Blades"));
                    break;
                }
                default:
                {
                    float wide = build.Drive == Drive.Mecanum ? 0.046f : build.Drive == Drive.SixWheels ? 0.032f : build.Drive == Drive.TwoWheels ? 0.040f : 0.036f;
                    for (int kind = 0; kind < 2; kind++) // the rollers of a mecanum wheel lean the other way on its neighbour
                    {
                        if (kind == 1 && build.Drive != Drive.Mecanum) break;
                        if (build.Drive == Drive.Mecanum)
                        {
                            for (int i = 0; i < 9; i++)
                            {
                                shop.In(Vector3.zero, Quaternion.Euler(i * 40f, 0f, 0f));
                                Vector3 lean = new Vector3(1f, 0f, kind == 0 ? 1f : -1f).normalized * 0.056f, at = new Vector3(0f, R - 0.024f, 0f);
                                shop.Rod(at - lean, at, 0.013f, 0.024f, Stuff.Rubber, 10); shop.Rod(at, at + lean, 0.024f, 0.013f, Stuff.Rubber, 10);
                            }
                            shop.In(Vector3.zero);
                            for (int s = -1; s <= 1; s += 2) shop.Rod(new Vector3(s * wide, 0f, 0f), new Vector3(s * (wide + 0.006f), 0f, 0f), R * 0.86f, R * 0.84f, Stuff.Paint(c), 20);
                            shop.Rod(new Vector3(-wide, 0f, 0f), new Vector3(wide, 0f, 0f), R * 0.6f, R * 0.6f, Stuff.Dark, 16, false);
                        }
                        else
                        {
                            bool magnet = build.Drive == Drive.Magnets;
                            var tyre = magnet ? Stuff.Dark : Stuff.Rubber;
                            shop.Turned(Vector3.zero, Vector3.right, tyre, 26, new Vector2(R * 0.60f, -wide), new Vector2(R * 0.93f, -wide), new Vector2(R, -wide * 0.7f), new Vector2(R, wide * 0.7f), new Vector2(R * 0.93f, wide), new Vector2(R * 0.60f, wide));
                            for (int i = 0; i < 18; i++) // tread
                            {
                                shop.In(Vector3.zero, Quaternion.Euler(i * 20f, 0f, 0f));
                                shop.Box(new Vector3((i % 2 - 0.5f) * wide * 0.8f, R - 0.0005f, 0f), new Vector3(wide * 0.42f, 0.003f, R * 0.075f), magnet ? Stuff.Steel : Stuff.Rubber, 0.001f);
                            }
                            shop.In(Vector3.zero);
                            for (int s = -1; s <= 1; s += 2) shop.Turned(Vector3.zero, Vector3.right * s, Stuff.Paint(c, 0.3f), 22, new Vector2(R * 0.62f, wide * 0.95f), new Vector2(R * 0.56f, wide * 0.78f), new Vector2(R * 0.24f, wide * 0.72f), new Vector2(R * 0.20f, wide * 1.12f), new Vector2(0f, wide * 1.14f));
                        }
                        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 5; i++)
                        {
                            float a = i * 72f * Mathf.Deg2Rad;
                            Vector3 at = new Vector3(s * wide * (build.Drive == Drive.Mecanum ? 1.1f : 0.74f), Mathf.Cos(a) * R * 0.40f, Mathf.Sin(a) * R * 0.40f);
                            shop.Rod(at, at + Vector3.right * s * 0.008f, 0.008f, 0.007f, Stuff.Steel, 6);
                        }
                        var mesh = Keep("Wheel");
                        if (kind == 0) WheelMesh = mesh;
                        for (int i = 0; i < spec.Drive.Feet; i++) if (build.Drive != Drive.Mecanum || (i == 0 || i == 3 ? 0 : 1) == kind) Foot(i, spec.Feet[i], mesh);
                    }
                    // Axles.
                    for (int i = 0; i < spec.Drive.Feet; i++) shop.Rod(new Vector3(m.x, spec.Feet[i].y, spec.Feet[i].z), spec.Feet[i], 0.014f, 0.014f, Stuff.Steel, 10, false);
                    Part("Axles", gear, Vector3.zero, Keep("Axles"));
                    if (build.Drive == Drive.Magnets)
                    {
                        shop.In(m);
                        for (int s = -1; s <= 1; s += 2) shop.Box(new Vector3(s * x * 0.45f, -y - Spec.Clearance + 0.014f, -z * 0.05f), new Vector3(0.05f, 0.011f, z * 0.45f), Stuff.Paint(new Color(0.75f, 0.10f, 0.08f)), 0.003f);
                        Part("Magnets", gear, Vector3.zero, Keep("Magnets"));
                    }
                    break;
                }
            }
        }

        void Foot(int i, Vector3 at, Mesh mesh) { feet[i] = Part("Foot " + i, gear, at, mesh); feetSeen[i] = feet[i].GetComponent<MeshRenderer>(); }

        /// <summary>A round blade with teeth: seen from its side, turning towards +e2 from +e1.</summary>
        static Vector2[] Teeth(float r, int teeth, float deep, int fine)
        {
            var o = new Vector2[teeth * fine];
            for (int t = 0; t < teeth; t++)
                for (int k = 0; k < fine; k++)
                {
                    float a = (t + k / (float)fine) * 2f * Mathf.PI / teeth, far = k == 0 ? r : k == 1 ? r - deep : r - deep * (1f - 0.75f * (k - 1f) / (fine - 2f)) * 0.8f;
                    if (k == 1) a = (t + 0.03f) * 2f * Mathf.PI / teeth;
                    o[t * fine + k] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far;
                }
            return o;
        }

        void Blur(Transform under, Vector3 axis, float r, float wide, float middle = 0f)
        {
            // Where the teeth are is only a shimmer once it's fast.
            Vector3 a = Mathf.Abs(axis.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(axis, a);
            const int n = 36;
            for (int side = -1; side <= 1; side += wide > 0.1f ? 1 : 2)
            {
                int first = shop.Air(axis * (middle + side * wide), axis, new Color(0.75f, 0.77f, 0.82f, 0.16f), 0f, 0f, 12);
                for (int i = 0; i <= n; i++) { float t = i * 2f * Mathf.PI / n; shop.Air((a * Mathf.Cos(t) + b * Mathf.Sin(t)) * (r * 1.01f) + axis * (middle + side * wide), axis, new Color(0.75f, 0.77f, 0.82f, 0.16f), 1f, 0f, 12); }
                for (int i = 0; i < n; i++) shop.Three(first, first + 1 + i, first + 2 + i);
            }
            blur = Shop.Hang(under, "Blur", Keep("Blur"), air != null ? air : air = Shop.Air(2), false);
            blur.gameObject.layer = Root.gameObject.layer;
        }
        static Material air;

        void Weapons()
        {
            float x = spec.Half(0), y = spec.Half(1), z = spec.Half(2), R = spec.Radius, W = spec.HalfWidth;
            Vector3 m = spec.Middle, hub = spec.Hub;
            var tool = Stuff.Hard;
            var painted = Stuff.Paint(global::Make.PlayerColors[player]);
            shop.In(Vector3.zero);
            switch (build.Weapon)
            {
                case Weapon.Disc:
                    shop.Cut(Vector3.zero, Vector3.forward, Vector3.down, W, tool, Teeth(R, spec.Weapon.Teeth, R * 0.20f, 14));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        shop.Rod(new Vector3(s * W, 0f, 0f), new Vector3(s * (W + 0.012f), 0f, 0f), R * 0.36f, R * 0.34f, Stuff.Dark, 20);
                        for (int i = 0; i < 6; i++) { float a = i * 60f * Mathf.Deg2Rad; Vector3 at = new Vector3(s * (W + 0.0005f), Mathf.Sin(a), Mathf.Cos(a)); at.y *= R * 0.56f; at.z *= R * 0.56f; shop.Rod(at - Vector3.right * s * 0.002f, at, R * 0.105f, R * 0.105f, Stuff.Black, 14); }
                    }
                    shop.Rod(new Vector3(-0.09f, 0f, 0f), new Vector3(0.09f, 0f, 0f), 0.018f, 0.018f, Stuff.Steel, 12);
                    break;
                case Weapon.Drum:
                    shop.Turned(Vector3.zero, Vector3.right, tool, 28, new Vector2(0f, -W), new Vector2(R * 0.62f, -W), new Vector2(R * 0.84f, -W * 0.94f), new Vector2(R * 0.84f, W * 0.94f), new Vector2(R * 0.62f, W), new Vector2(0f, W));
                    for (int t = 0; t < spec.Weapon.Teeth; t++) for (int k = 0; k < 4; k++)
                    {
                        shop.In(Vector3.zero, Quaternion.Euler(t * 360f / spec.Weapon.Teeth, 0f, 0f));
                        shop.Box(new Vector3(((k + 0.5f) / 4f * 2f - 1f) * W * 0.86f, 0f, R * 0.84f), new Vector3(W * 0.14f, R * 0.16f, R * 0.16f), Stuff.Steel, 0.004f);
                    }
                    shop.In(Vector3.zero);
                    shop.Rod(new Vector3(-W - 0.05f, 0f, 0f), new Vector3(W + 0.05f, 0f, 0f), 0.02f, 0.02f, Stuff.Steel, 12);
                    break;
                case Weapon.Bar:
                    shop.Cut(Vector3.zero, Vector3.forward, Vector3.right, W, tool, new Vector2(R, -0.055f), new Vector2(R, 0.045f), new Vector2(R * 0.86f, 0.062f), new Vector2(0f, 0.075f), new Vector2(-R, 0.055f), new Vector2(-R, -0.045f), new Vector2(-R * 0.86f, -0.062f), new Vector2(0f, -0.075f));
                    for (int s = -1; s <= 1; s += 2) shop.Box(new Vector3(0f, 0f, s * (R - 0.03f)), new Vector3(0.04f, W + 0.012f, 0.03f), Stuff.Steel, 0.006f);
                    shop.Rod(new Vector3(0f, -W - 0.02f, 0f), new Vector3(0f, W + 0.03f, 0f), 0.065f, 0.055f, Stuff.Dark, 18);
                    break;
                case Weapon.Shell:
                {
                    // A cage round the whole of it.
                    float low = m.y - y - hub.y + 0.012f, top = m.y + y - hub.y + 0.055f, r = R - 0.035f;
                    void Ring(float at, float wide, float half) => shop.Turned(new Vector3(0f, at, 0f), Vector3.up, tool, 40, new Vector2(wide - 0.014f, -half), new Vector2(wide, -half), new Vector2(wide, half), new Vector2(wide - 0.014f, half), new Vector2(wide - 0.014f, -half));
                    Ring(0f, r, 0.045f); Ring(low + 0.012f, r, 0.012f); Ring(top - 0.01f, r * 0.80f, 0.012f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f * Mathf.Deg2Rad;
                        Vector3 o = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        shop.Rod(o * (r - 0.008f) + Vector3.up * low, o * (r - 0.008f) + Vector3.up * 0.03f, 0.010f, 0.010f, Stuff.Dark, 8, false);
                        shop.Rod(o * (r - 0.008f) + Vector3.up * 0.03f, o * (r * 0.79f) + Vector3.up * top, 0.010f, 0.010f, Stuff.Dark, 8, false);
                        if (i % 2 == 0) shop.Box(o * (r * 0.44f) + Vector3.up * top, new Vector3(0.018f, 0.008f, r * 0.36f), painted, 0.003f, Quaternion.Euler(0f, i * 30f, 0f));
                    }
                    shop.Rod(new Vector3(0f, top - 0.03f, 0f), new Vector3(0f, top + 0.02f, 0f), 0.09f, 0.075f, Stuff.Dark, 20);
                    for (int t = 0; t < spec.Weapon.Teeth; t++)
                    {
                        shop.In(Vector3.zero, Quaternion.Euler(0f, t * 360f / spec.Weapon.Teeth, 0f));
                        shop.Box(new Vector3(0f, 0f, R - 0.03f), new Vector3(0.055f, 0.04f, 0.032f), Stuff.Steel, 0.008f);
                    }
                    shop.In(Vector3.zero);
                    break;
                }
                case Weapon.Flipper:
                    shop.Box(new Vector3(0f, -0.004f, R * 0.52f), new Vector3(W, 0.006f, R * 0.49f), tool, 0.003f);
                    for (int s = -1; s <= 1; s++) shop.Box(new Vector3(s * W * 0.7f, -0.02f, R * 0.40f), new Vector3(0.012f, 0.014f, R * 0.36f), Stuff.Dark, 0.003f);
                    for (int i = 0; i < 5; i++) shop.Box(new Vector3((i - 2f) * W * 0.4f, 0.004f, R * 0.90f), new Vector3(W * 0.11f, 0.003f, R * 0.07f), painted, 0.001f);
                    shop.Rod(new Vector3(-W - 0.02f, 0f, 0f), new Vector3(W + 0.02f, 0f, 0f), 0.020f, 0.020f, Stuff.Steel, 12);
                    break;
                case Weapon.Hammer:
                    shop.Box(new Vector3(0f, 0f, R * 0.5f), new Vector3(0.018f, 0.026f, R * 0.5f), painted, 0.006f);
                    shop.Rod(new Vector3(0f, 0.07f, R), new Vector3(0f, -0.055f, R), 0.052f, 0.052f, Stuff.Dark, 16);
                    shop.Rod(new Vector3(0f, -0.055f, R), new Vector3(0f, -0.15f, R), 0.040f, 0.004f, tool, 12);
                    shop.Rod(new Vector3(-0.09f, 0f, 0f), new Vector3(0.09f, 0f, 0f), 0.034f, 0.034f, Stuff.Steel, 14);
                    shop.Box(new Vector3(0f, 0f, -0.07f), new Vector3(0.05f, 0.04f, 0.05f), Stuff.Dark, 0.01f);
                    break;
                case Weapon.Crusher:
                    for (int s = -1; s <= 1; s += 2)
                        shop.Cut(new Vector3(s * 0.028f, 0f, 0f), Vector3.forward, Vector3.up, 0.010f, painted, new Vector2(-0.10f, 0.03f), new Vector2(-0.02f, 0.07f), new Vector2(R * 0.45f, 0.115f), new Vector2(R * 0.86f, 0.075f), new Vector2(R * 0.92f, 0f), new Vector2(R * 0.72f, 0.03f), new Vector2(R * 0.42f, 0.045f), new Vector2(0f, -0.035f), new Vector2(-0.10f, -0.03f));
                    shop.Rod(new Vector3(0f, 0.055f, R * 0.82f), new Vector3(0f, -0.07f, R * 1.01f), 0.032f, 0.003f, tool, 12);
                    shop.Rod(new Vector3(-0.08f, 0f, 0f), new Vector3(0.08f, 0f, 0f), 0.028f, 0.028f, Stuff.Steel, 14);
                    break;
                case Weapon.Saw:
                    for (int s = -1; s <= 1; s += 2) shop.Box(new Vector3(s * 0.034f, 0f, 0.12f), new Vector3(0.008f, 0.024f, 0.135f), painted, 0.004f);
                    shop.Rod(new Vector3(-0.055f, 0f, 0f), new Vector3(0.055f, 0f, 0f), 0.030f, 0.030f, Stuff.Dark, 14);
                    shop.Rod(new Vector3(-0.05f, 0f, 0.24f), new Vector3(0.05f, 0f, 0.24f), 0.022f, 0.022f, Stuff.Steel, 12);
                    break;
                case Weapon.Flame:
                    shop.Rod(new Vector3(0f, 0f, -0.10f), new Vector3(0f, 0f, 0.02f), 0.036f, 0.036f, Stuff.Dark, 16);
                    shop.Rod(new Vector3(0f, 0f, 0.02f), new Vector3(0f, 0f, 0.07f), 0.030f, 0.044f, Stuff.Steel, 16, false);
                    shop.Rod(new Vector3(0f, 0f, 0.045f), new Vector3(0f, 0f, 0.05f), 0.034f, 0.034f, Stuff.Black, 14);
                    for (int s = -1; s <= 1; s += 2) shop.Pipe(0.007f, Stuff.Steel, 6, new Vector3(s * 0.05f, 0.02f, -0.10f), new Vector3(s * 0.05f, 0.03f, 0.02f), new Vector3(s * 0.02f, 0.04f, 0.06f));
                    shop.Rod(new Vector3(0f, 0.045f, 0.05f), new Vector3(0f, 0.045f, 0.075f), 0.008f, 0.005f, Stuff.Glows(new Color(0.4f, 0.6f, 1f), 4f), 8);
                    break;
                default:
                {
                    float low = m.y - y - Spec.Clearance + 0.01f - hub.y;
                    shop.Cut(Vector3.zero, Vector3.forward, Vector3.up, W, tool, new Vector2(-0.02f, low), new Vector2(R * 0.62f, low), new Vector2(R * 0.55f, low + 0.03f), new Vector2(R * 0.18f, 0.02f), new Vector2(0.02f, 0.10f), new Vector2(-0.02f, 0.10f));
                    for (int s = -2; s <= 2; s++) shop.Rod(new Vector3(s * 0.13f, -0.01f, 0.02f), new Vector3(s * 0.13f, -0.02f, R * 1.02f), 0.026f, 0.003f, Stuff.Steel, 10);
                    for (int s = -1; s <= 1; s += 2) shop.Box(new Vector3(s * W * 0.9f, 0.03f, 0.01f), new Vector3(0.012f, 0.055f, 0.04f), painted, 0.004f);
                    break;
                }
            }
            WeaponMesh = Keep("Weapon");
            weapon = Part("Weapon", gear, hub, WeaponMesh);
            if (build.Weapon == Weapon.Saw)
            {
                shop.Cut(Vector3.zero, Vector3.forward, Vector3.down, 0.006f, tool, Teeth(spec.Radius, 16, 0.022f, 4));
                shop.Rod(new Vector3(-0.012f, 0f, 0f), new Vector3(0.012f, 0f, 0f), 0.05f, 0.05f, Stuff.Dark, 16);
                blade = Part("Blade", weapon, new Vector3(0f, 0f, 0.24f), Keep("Blade"));
                Blur(blade, Vector3.right, spec.Radius, 0.007f);
            }
            else if (spec.Weapon.Spins && build.Weapon != Weapon.Shell) Blur(weapon, spec.Axis, R, W);

            // What holds it.
            shop.In(Vector3.zero);
            switch (build.Weapon)
            {
                case Weapon.Disc: case Weapon.Drum:
                    float beside = build.Weapon == Weapon.Disc ? 0.075f : W + 0.035f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float back = m.z + z - 0.10f, nose = hub.z + 0.045f, up = Mathf.Min(m.y + y * 0.7f, hub.y + 0.06f);
                        shop.Cut(new Vector3(s * beside, 0f, 0f), Vector3.forward, Vector3.up, 0.012f, painted, new Vector2(back, m.y - y * 0.7f), new Vector2(nose, hub.y - 0.045f), new Vector2(nose + 0.012f, hub.y), new Vector2(nose, hub.y + 0.045f), new Vector2(back, Mathf.Max(up, m.y + y * 0.5f)));
                        shop.Rod(hub + Vector3.right * s * (beside + 0.010f), hub + Vector3.right * s * (beside + 0.022f), 0.026f, 0.022f, Stuff.Steel, 8);
                    }
                    break;
                case Weapon.Bar:
                    shop.Box(new Vector3(0f, hub.y + 0.065f, (m.z + z + hub.z) * 0.5f - 0.06f), new Vector3(0.05f, 0.016f, (hub.z - m.z - z) * 0.5f + 0.12f), painted, 0.006f);
                    shop.Box(new Vector3(0f, hub.y - 0.055f, (m.z + z + hub.z) * 0.5f - 0.06f), new Vector3(0.045f, 0.012f, (hub.z - m.z - z) * 0.5f + 0.12f), Stuff.Dark, 0.004f);
                    break;
                case Weapon.Shell:
                    shop.Rod(new Vector3(0f, m.y + y, 0f), new Vector3(0f, m.y + y + 0.07f, 0f), 0.045f, 0.045f, Stuff.Steel, 16);
                    break;
                case Weapon.Flipper: case Weapon.Hammer: case Weapon.Crusher:
                    float out_ = build.Weapon == Weapon.Flipper ? W + 0.03f : build.Weapon == Weapon.Hammer ? 0.10f : 0.095f, floor = m.y + y - 0.01f;
                    for (int s = -1; s <= 1; s += 2) shop.Cut(new Vector3(s * out_, 0f, hub.z), Vector3.forward, Vector3.up, 0.010f, Stuff.Dark, new Vector2(-0.10f, floor), new Vector2(0.09f, floor), new Vector2(0.03f, hub.y + 0.035f), new Vector2(-0.03f, hub.y + 0.035f));
                    if (build.Weapon == Weapon.Crusher)
                    {
                        // The lower jaw.
                        float low = m.y - y - Spec.Clearance, nose = m.z + z;
                        for (int s = -1; s <= 1; s += 2) shop.Cut(new Vector3(s * 0.13f, 0f, 0f), Vector3.forward, Vector3.up, 0.012f, tool, new Vector2(nose - 0.05f, low + 0.09f), new Vector2(nose + 0.05f, low + 0.075f), new Vector2(nose + 0.19f, low + 0.03f), new Vector2(nose + 0.20f, low + 0.008f), new Vector2(nose - 0.05f, low + 0.012f));
                    }
                    if (build.Weapon == Weapon.Flipper) shop.Rod(new Vector3(0f, m.y + y, hub.z + 0.08f), new Vector3(0f, m.y - y * 0.2f, m.z + z * 0.8f), 0.032f, 0.032f, Stuff.Steel, 12);
                    break;
                case Weapon.Saw:
                    for (int s = -1; s <= 1; s += 2) shop.Box(new Vector3(s * 0.06f, hub.y, m.z + z), new Vector3(0.010f, 0.04f, 0.09f), Stuff.Dark, 0.004f);
                    break;
            }
            if (shop.Corners > 0) Part("Mount", gear, Vector3.zero, Keep("Mount"));
        }

        // ---------------------------------------------------------------- what is left of its plates

        void Damage(Robot r)
        {
            since++;
            float most = 0f;
            for (int i = 0; i < Rules.Cells; i++) most = Mathf.Max(most, Mathf.Max(Mathf.Abs(r.Wear[i] - wear[i]), Mathf.Abs(r.Dent[i] - dent[i])));
            if (most < 0.012f || since < 3 && most < 0.5f) return;
            since = 0;
            for (int i = 0; i < Rules.Cells; i++)
            {
                wear[i] = r.Wear[i]; dent[i] = r.Dent[i];
                pushed[i] = spec.Normals[Spec.FaceOf(i)] * (-Deep * dent[i]);
            }
            Hull();
        }

        /// <summary>How far the metal at a spot has been pushed in by all the dents round it.</summary>
        Vector3 Bent(Vector3 p, out float much)
        {
            Vector3 by = Vector3.zero;
            much = 0f;
            for (int i = 0; i < Rules.Cells; i++)
            {
                if (dent[i] <= 0.004f) continue;
                float far = (p - middles[i]).sqrMagnitude / (Wide * Wide);
                if (far >= 1f) continue;
                float w = (1f - far) * (1f - far);
                by += pushed[i] * w;
                much += dent[i] * w;
            }
            much = Mathf.Min(much, 1.5f);
            if (much > 0f)
            {
                // Metal doesn't bend smoothly: it crumples.
                float a = Mathf.Sin(p.x * 61f + p.z * 23f) + Mathf.Sin(p.y * 71f - p.x * 37f), b = Mathf.Sin(p.z * 53f + p.y * 41f) + Mathf.Sin(p.x * 47f + p.z * 67f);
                by += new Vector3(b, a, a - b) * (0.0045f * much);
            }
            return Vector3.ClampMagnitude(by, 0.13f);
        }

        static float Any(int i) { float v = Mathf.Sin(i * 127.1f + 3.7f) * 43758.55f; return v - Mathf.Floor(v); }

        void Hull()
        {
            shop.In(Vector3.zero);
            for (int f = 0; f < 6; f++)
            {
                Rules.Grid(f, out int across, out int along);
                int plate = build.Plate(f), first = Rules.FirstCell(f), nu = across * Fine, nv = along * Fine;
                Vector3 n = spec.Normals[f], u = spec.Across[f], v = spec.Along[f];
                float wide = u.magnitude, high = v.magnitude, thick = plate == 0 ? 0.001f : 0.005f + plate * 0.0016f, inset = plate == 0 ? 0.004f : 0.010f;
                var outside = new Stuff(Stuff.Armour, Color.white, 0f, 0.3f);
                var inside = new Stuff(Stuff.Inside, new Color(0.30f, 0.31f, 0.34f), 0.4f, 0.6f);
                bool Gone(int cu, int cv) => cu < 0 || cv < 0 || cu >= across || cv >= along || wear[first + cv * across + cu] >= 0.999f;
                float Worn(int cu, int cv) => Mathf.Max(0f, wear[first + Mathf.Clamp(cv, 0, along - 1) * across + Mathf.Clamp(cu, 0, across - 1)]);

                var at = new Vector3[(nu + 1) * (nv + 1)];
                var worn = new float[at.Length];
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        // Set in a little from the edge: the frame shows between the plates.
                        float pu = Mathf.Lerp(inset / wide, 1f - inset / wide, i / (float)nu), pv = Mathf.Lerp(inset / high, 1f - inset / high, j / (float)nv);
                        Vector3 p = spec.Corner[f] + u * pu + v * pv, by = Bent(p, out float much);
                        int k = j * (nu + 1) + i, lu = (i + Fine - 1) / Fine - 1, hu = i / Fine, lv = (j + Fine - 1) / Fine - 1, hv = j / Fine;
                        bool inner = i > 0 && i < nu && j > 0 && j < nv, border = Gone(lu, lv) || Gone(hu, lv) || Gone(lu, hv) || Gone(hu, hv);
                        if (border && (inner || i % Fine != 0 || j % Fine != 0) && !(Gone(lu, lv) && Gone(hu, hv) && Gone(hu, lv) && Gone(lu, hv)) && inner)
                        {
                            // Round a hole it is torn, and curls in.
                            float c = Any(k + f * 977), d = Any(k * 3 + f * 311);
                            by += u.normalized * ((c - 0.5f) * 0.045f) + v.normalized * ((d - 0.5f) * 0.045f) + n * (0.012f - 0.05f * c * d);
                            much = 1f;
                        }
                        at[k] = p + n * thick + by;
                        float su = i / (float)Fine - 0.5f, sv = j / (float)Fine - 0.5f;
                        int cu = Mathf.FloorToInt(su), cv = Mathf.FloorToInt(sv);
                        su -= cu; sv -= cv;
                        worn[k] = Mathf.Clamp01(Mathf.Lerp(Mathf.Lerp(Worn(cu, cv), Worn(cu + 1, cv), su), Mathf.Lerp(Worn(cu, cv + 1), Worn(cu + 1, cv + 1), su), sv) * 0.85f + much * 0.35f);
                    }
                // Which way it looks, from its neighbours.
                Vector3 Way(int i, int j)
                {
                    int w = nu + 1, l = Mathf.Max(0, i - 1), r = Mathf.Min(nu, i + 1), d = Mathf.Max(0, j - 1), t = Mathf.Min(nv, j + 1);
                    Vector3 c = Vector3.Cross(at[t * w + i] - at[d * w + i], at[j * w + r] - at[j * w + l]);
                    return c.sqrMagnitude > 1e-12f ? c.normalized : n;
                }
                var out_ = new int[at.Length];
                var in_ = new int[at.Length];
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        int k = j * (nu + 1) + i;
                        float edge = Mathf.Clamp01(1f - Mathf.Min(Mathf.Min(i, nu - i) * wide / nu, Mathf.Min(j, nv - j) * high / nv) / 0.05f);
                        Vector3 p = at[k], w = Way(i, j), o = p - spec.Middle;
                        var where = new Vector4(o.x, o.y, o.z, worn[k]);
                        out_[k] = shop.Corner(p, w, outside, 0f, edge, where);
                        in_[k] = shop.Corner(p - w * (thick + 0.002f), -w, inside, 0f, 0f, where);
                    }
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        if (Gone(i / Fine, j / Fine)) continue;
                        int a = j * (nu + 1) + i, b = a + 1, c = a + nu + 2, d = a + nu + 1;
                        shop.Four(out_[a], out_[b], out_[c], out_[d]);
                        shop.Four(in_[a], in_[b], in_[c], in_[d]);
                        // The edge of the plate, all round it and round every hole: bare metal.
                        void Rim(int p, int q, Vector3 way)
                        {
                            var s = new Stuff(Stuff.Armour, Color.white, 0f, 0.3f);
                            int Put(int k, bool back) { Vector3 e = back ? at[k] - n * (thick + 0.002f) : at[k], o = e - spec.Middle; return shop.Corner(e, way, s, 0f, 1f, new Vector4(o.x, o.y, o.z, 0.9f)); }
                            shop.Four(Put(p, false), Put(q, false), Put(q, true), Put(p, true));
                        }
                        Vector3 du = u.normalized, dv = v.normalized;
                        if (i % Fine == 0 && Gone(i / Fine - 1, j / Fine)) Rim(a, d, -du);
                        if (i % Fine == Fine - 1 && Gone(i / Fine + 1, j / Fine)) Rim(b, c, du);
                        if (j % Fine == 0 && Gone(i / Fine, j / Fine - 1)) Rim(a, b, -dv);
                        if (j % Fine == Fine - 1 && Gone(i / Fine, j / Fine + 1)) Rim(d, c, dv);
                    }
                // Bolts, where there still is something for them to hold.
                if (plate == 0 || f == (int)Face.Belly) continue;
                for (int cv = 0; cv <= 1; cv++) for (int cu = 0; cu <= across; cu++)
                {
                    int cell = Mathf.Min(cu, across - 1), row = cv * (along - 1), i = Mathf.Clamp(cu * Fine, 1, nu - 1), j = cv == 0 ? 1 : nv - 1;
                    if (Gone(cell, row) || cu > 0 && cu < across && Gone(cu - 1, row)) continue;
                    Vector3 p = at[j * (nu + 1) + i], w = Way(i, j);
                    shop.Rod(p - w * 0.002f, p + w * 0.005f, 0.0095f, 0.0080f, Stuff.Steel, 6);
                }
            }
            hull = shop.Bake("Hull", hull);
        }
    }
}
