using System.Collections.Generic;
using Masked.Sim;
using UnityEngine;

namespace Masked
{
    /// <summary>
    /// The picture, on both machines, from a BallState. A prototype: everything is a plain shape. Real art can replace Body and
    /// the props without touching the game.
    /// </summary>
    public sealed class BallView
    {
        static readonly Color Gold = new Color(1f, 0.8f, 0.35f), Night = new Color(0.03f, 0.025f, 0.05f), Danger = new Color(1f, 0.18f, 0.12f);
        /// <summary>Six guests in each. None of them is anywhere near red or blue.</summary>
        static readonly Color[] Coats =
        {
            new Color(0.45f, 0.24f, 0.5f), new Color(0.16f, 0.42f, 0.33f), new Color(0.78f, 0.53f, 0.18f),
            new Color(0.36f, 0.38f, 0.44f), new Color(0.82f, 0.76f, 0.66f),
        };

        sealed class Body
        {
            public Transform Root, Lean, Arm;
            public Vector2 At;
            public float Yaw, Stride, Fall;
        }

        readonly Transform root;
        readonly Camera cam;
        readonly PostFx fx;
        readonly Body[] bodies = new Body[Rules.Guests];
        readonly GameObject[] carpets = new GameObject[Ballroom.Stations.Length];
        readonly Transform[] rings = new Transform[2], aims = new Transform[2], reveals = new Transform[2];
        Transform hand;
        int chimes = -1, shots = -1;
        float clock = -1f;

        /// <summary>Seconds since the last chime, for the HUD.</summary>
        public float SinceChime { get; private set; } = 99f;

        public BallView(Transform root)
        {
            this.root = root;
            Make.Atmosphere(new Color(0.62f, 0.55f, 0.55f), new Color(0.42f, 0.34f, 0.34f), new Color(0.24f, 0.18f, 0.17f), Night, 0f);
            Make.Sun(root, new Color(1f, 0.88f, 0.72f), 0.75f, new Vector3(58f, -28f, 0f));

            cam = Make.Cam(root, "Camera", Night);
            fx = cam.GetComponent<PostFx>();
            fx.Set(0.5f, 0.85f, 0.35f, 1.1f, 0.2f);
            Frame();

            Room();
            Props();
            for (int i = 0; i < bodies.Length; i++) bodies[i] = Guest(i);
            for (int p = 0; p < 2; p++)
            {
                rings[p] = Disc(Vector3.zero, 1f, Danger, "Mark");
                aims[p] = Make.Glow(PrimitiveType.Cube, root, Vector3.zero, Vector3.one, UI.Alpha(Danger, 0.55f), "Aim").transform;
                reveals[p] = Disc(Vector3.zero, 1.5f, UI.Alpha(Make.PlayerColors[p], 0.85f), "Reveal");
            }
        }

        /// <summary>The whole room, whatever the shape of the window, with space above it for the HUD.</summary>
        void Frame()
        {
            cam.fieldOfView = 34f;
            float far = 28.6f * Mathf.Max(1f, 1.7778f / Mathf.Max(0.5f, (float)Screen.width / Screen.height));
            var turn = Quaternion.Euler(56f, 0f, 0f);
            cam.transform.localPosition = new Vector3(0f, 0f, 1.5f) - turn * Vector3.forward * far;
            cam.transform.localRotation = turn;
        }

        /// <summary>Where something in the room is on the HUD.</summary>
        public Vector2 OnHud(Vector2 at, float height)
        {
            var s = cam.WorldToScreenPoint(new Vector3(at.x, height, at.y));
            return new Vector2(s.x / Screen.width * UI.W, (1f - s.y / Screen.height) * UI.H);
        }

        // ---------------------------------------------------------------- the room

        GameObject Box(Vector3 at, Vector3 size, Color c, string name, float gloss = 0.2f) => Make.Look(Make.Prim(PrimitiveType.Cube, root, at, size, c, name, collider: false), gloss);
        GameObject Drum(Vector3 at, float width, float height, Color c, string name, float gloss = 0.2f) => Make.Look(Make.Prim(PrimitiveType.Cylinder, root, at, new Vector3(width, height / 2f, width), c, name, collider: false), gloss);
        GameObject Ball(Vector3 at, Vector3 size, Color c, string name, float gloss = 0.3f) => Make.Look(Make.Prim(PrimitiveType.Sphere, root, at, size, c, name, collider: false), gloss);
        Transform Disc(Vector3 at, float width, Color c, string name) => Make.Glow(PrimitiveType.Cylinder, root, at, new Vector3(width, 0.004f, width), c, name).transform;

        void Room()
        {
            const float w = Ballroom.HalfWidth, d = Ballroom.HalfDepth, high = 3f, thick = 1.4f;
            Color floor = new Color(0.5f, 0.38f, 0.29f), tile = new Color(0.43f, 0.31f, 0.235f), wall = new Color(0.36f, 0.16f, 0.2f), trim = new Color(0.7f, 0.52f, 0.26f);
            Box(new Vector3(0f, -0.2f, 0f), new Vector3(w * 2f, 0.4f, d * 2f), floor, "Floor", 0.55f);
            for (int x = 0; x < 12; x++)
                for (int z = 0; z < 6; z++)
                    if ((x + z) % 2 == 0) Box(new Vector3(-11f + x * 2f, 0.002f, -5.4f + z * 2.166f), new Vector3(2f, 0.004f, 2.166f), tile, "Tile", 0.55f);

            Box(new Vector3(0f, high / 2f, d + thick / 2f), new Vector3((w + thick) * 2f, high, thick), wall, "Wall");
            Box(new Vector3(0f, 0.15f, d - 0.03f), new Vector3(w * 2f, 0.3f, 0.06f), trim, "Skirting");
            Box(new Vector3(0f, high - 0.1f, d - 0.05f), new Vector3(w * 2f, 0.2f, 0.12f), trim, "Moulding");
            for (int s = -1; s <= 1; s += 2)
            {
                const float gap = 1.1f, at = Ballroom.DoorAt;
                float back = d - (at + gap), front = at - gap + d;
                Box(new Vector3(s * (w + 0.2f), high / 2f, at + gap + back / 2f), new Vector3(0.4f, high, back), wall, "Wall");
                Box(new Vector3(s * (w + 0.2f), 0.55f, -d + front / 2f), new Vector3(0.4f, 1.1f, front), wall, "LowWall");
                Box(new Vector3(s * (w + 0.9f), -0.2f, at), new Vector3(1.8f, 0.4f, gap * 2f), Make.Shade(floor, 0.35f), "Doorstep");
                for (int e = -1; e <= 1; e += 2) Box(new Vector3(s * (w + 0.2f), 1.2f, at + e * gap), new Vector3(0.5f, 2.4f, 0.16f), trim, "DoorPost");
            }
            foreach (float x in new[] { -10.4f, -2.7f, 3.9f, 10.7f }) // windows on the night, between the paintings
            {
                Box(new Vector3(x, 1.65f, d - 0.02f), new Vector3(1.5f, 1.9f, 0.08f), trim, "WindowFrame");
                Make.Glow(PrimitiveType.Cube, root, new Vector3(x, 1.65f, d - 0.07f), new Vector3(1.26f, 1.66f, 0.04f), new Color(0.13f, 0.17f, 0.34f), "Window");
                Box(new Vector3(x, 1.65f, d - 0.1f), new Vector3(0.06f, 1.66f, 0.04f), trim, "Bar");
            }
            foreach (float x in new[] { -8.9f, -1.3f, 2.4f, 6.6f })
            {
                Make.Glow(PrimitiveType.Sphere, root, new Vector3(x, 2f, d - 0.25f), Vector3.one * 0.26f, new Color(1f, 0.86f, 0.55f), "Candle");
                Make.Lamp(root, new Vector3(x, 2f, d - 0.9f), new Color(1f, 0.72f, 0.4f), 8f, 0.9f);
            }
        }

        void Props()
        {
            for (int i = 0; i < carpets.Length; i++)
            {
                var s = Ballroom.Stations[i];
                carpets[i] = Disc(new Vector3(s.At.x, 0.012f, s.At.y), s.Reach * 2f, UI.Alpha(Gold, 0.2f), "Carpet").gameObject;
            }
            Color wood = new Color(0.27f, 0.15f, 0.09f), gilt = new Color(0.85f, 0.65f, 0.3f);
            Vector3 On(Place p, float up) => new Vector3(Ballroom.Stations[(int)p].At.x, up, Ballroom.Stations[(int)p].At.y);

            // The punch bowl.
            var at = On(Place.Punch, 0f);
            Drum(at + Vector3.up * 0.42f, 1.8f, 0.84f, new Color(0.9f, 0.88f, 0.84f), "Tablecloth");
            Ball(at + Vector3.up * 1.02f, new Vector3(0.9f, 0.6f, 0.9f), new Color(0.75f, 0.85f, 0.9f), "Bowl", 0.9f);
            Drum(at + Vector3.up * 1.24f, 0.72f, 0.1f, new Color(0.95f, 0.25f, 0.4f), "Punch", 0.9f);
            for (int i = 0; i < 6; i++) Drum(at + new Vector3(Mathf.Cos(i * 1.05f) * 0.68f, 0.93f, Mathf.Sin(i * 1.05f) * 0.68f), 0.15f, 0.18f, new Color(0.8f, 0.9f, 0.95f), "Cup", 0.9f);

            // The painting.
            at = On(Place.Painting, 1.6f);
            Box(at + Vector3.back * 0.06f, new Vector3(2.5f, 2.1f, 0.12f), gilt, "Frame", 0.7f);
            Box(at + Vector3.back * 0.13f, new Vector3(2.1f, 1.7f, 0.04f), new Color(0.2f, 0.27f, 0.24f), "Canvas");
            Ball(at + new Vector3(0f, -0.5f, -0.15f), new Vector3(1.3f, 0.9f, 0.05f), new Color(0.55f, 0.2f, 0.2f), "Shoulders");
            Ball(at + new Vector3(0f, 0.2f, -0.16f), new Vector3(0.62f, 0.78f, 0.05f), new Color(0.9f, 0.72f, 0.58f), "Face");

            // The clock: its hand reaches twelve when the time runs out.
            at = On(Place.Clock, 0f);
            Box(at + new Vector3(0f, 1.3f, 0f), new Vector3(1f, 2.6f, 0.7f), wood, "Case", 0.5f);
            Box(at + new Vector3(0f, 2.68f, 0f), new Vector3(1.2f, 0.16f, 0.85f), gilt, "Top", 0.6f);
            var dial = Drum(at + new Vector3(0f, 2.05f, -0.36f), 0.8f, 0.05f, new Color(0.96f, 0.93f, 0.84f), "Dial");
            dial.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            hand = new GameObject("Hand").transform;
            hand.SetParent(root, false);
            hand.localPosition = at + new Vector3(0f, 2.05f, -0.41f);
            Make.Prim(PrimitiveType.Cube, hand, new Vector3(0f, 0.15f, 0f), new Vector3(0.06f, 0.32f, 0.02f), new Color(0.1f, 0.08f, 0.1f), "Pointer", collider: false);
            Box(at + new Vector3(0f, 0.95f, -0.36f), new Vector3(0.5f, 1.1f, 0.04f), Make.Shade(wood, 0.5f), "Glass", 0.9f);
            Ball(at + new Vector3(0f, 0.7f, -0.4f), new Vector3(0.26f, 0.26f, 0.06f), gilt, "Pendulum", 0.8f);

            // The piano.
            at = On(Place.Piano, 0f);
            var black = new Color(0.06f, 0.055f, 0.07f);
            Drum(at + new Vector3(0.1f, 0.85f, 0.25f), 2.1f, 0.34f, black, "Piano", 0.92f);
            Box(at + new Vector3(0f, 0.85f, -0.55f), new Vector3(2.1f, 0.34f, 0.9f), black, "Keyboard", 0.92f);
            Box(at + new Vector3(0f, 1.03f, -0.82f), new Vector3(1.8f, 0.04f, 0.3f), new Color(0.95f, 0.94f, 0.9f), "Keys", 0.7f);
            var lid = Box(at + new Vector3(0.72f, 1.32f, 0.3f), new Vector3(0.06f, 0.95f, 1.5f), Make.Shade(black, 1.6f), "Lid", 0.6f);
            lid.transform.localRotation = Quaternion.Euler(0f, 0f, -35f);
            foreach (var leg in new[] { new Vector2(-0.8f, -0.7f), new Vector2(0.8f, -0.7f), new Vector2(0f, 0.8f) }) Drum(at + new Vector3(leg.x, 0.35f, leg.y), 0.16f, 0.7f, black, "Leg");

            // The roses.
            at = On(Place.Roses, 0f);
            Drum(at + Vector3.up * 0.2f, 1.3f, 0.4f, new Color(0.75f, 0.73f, 0.7f), "Plinth");
            Ball(at + Vector3.up * 0.75f, new Vector3(1.05f, 0.95f, 1.05f), new Color(0.86f, 0.84f, 0.8f), "Urn", 0.5f);
            Ball(at + Vector3.up * 1.35f, new Vector3(1.35f, 0.75f, 1.35f), new Color(0.13f, 0.33f, 0.16f), "Leaves");
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.4f, r = 0.16f + 0.045f * i;
                Ball(at + new Vector3(Mathf.Cos(a) * r, 1.74f - 0.028f * i, Mathf.Sin(a) * r), Vector3.one * 0.27f, i % 3 == 0 ? new Color(1f, 0.72f, 0.78f) : new Color(0.88f, 0.2f, 0.34f), "Rose");
            }
        }

        // ---------------------------------------------------------------- the guests

        static readonly Dictionary<Color, Material> cloth = new Dictionary<Color, Material>();
        static void Part(PrimitiveType type, Transform parent, Vector3 at, Vector3 size, Color c, string name)
        {
            if (!cloth.TryGetValue(c, out var m) || m == null) cloth[c] = m = Make.Lit(c);
            var go = Make.Shape(type);
            go.name = name;
            Make.StripCollider(go);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m; // thirty guests share a handful
        }

        Body Guest(int i)
        {
            Color coat = Coats[i % Coats.Length], black = new Color(0.07f, 0.06f, 0.08f), skin = new Color(0.86f, 0.68f, 0.55f), mask = new Color(0.96f, 0.95f, 0.92f);
            var b = new Body { Root = new GameObject("Guest").transform };
            b.Root.SetParent(root, false);
            b.Lean = new GameObject("Lean").transform;
            b.Lean.SetParent(b.Root, false);
            Part(PrimitiveType.Cylinder, b.Lean, new Vector3(0f, 0.24f, 0f), new Vector3(0.7f, 0.24f, 0.62f), Make.Shade(coat, 0.7f), "Coattails");
            Part(PrimitiveType.Capsule, b.Lean, new Vector3(0f, 0.78f, 0f), new Vector3(0.62f, 0.46f, 0.5f), coat, "Coat");
            Part(PrimitiveType.Sphere, b.Lean, new Vector3(0f, 1.38f, 0f), Vector3.one * 0.42f, skin, "Head");
            Part(PrimitiveType.Sphere, b.Lean, new Vector3(0f, 1.41f, 0.12f), new Vector3(0.4f, 0.26f, 0.26f), mask, "Mask");
            Part(PrimitiveType.Sphere, b.Lean, new Vector3(0f, 1.34f, 0.3f), new Vector3(0.12f, 0.12f, 0.34f), mask, "Beak");
            Part(PrimitiveType.Cylinder, b.Lean, new Vector3(0f, 1.55f, -0.02f), new Vector3(0.6f, 0.02f, 0.6f), black, "Brim");
            Part(PrimitiveType.Cylinder, b.Lean, new Vector3(0f, 1.66f, -0.02f), new Vector3(0.36f, 0.11f, 0.36f), black, "Hat");

            b.Arm = new GameObject("Arm").transform;
            b.Arm.SetParent(b.Lean, false);
            b.Arm.localPosition = new Vector3(0.3f, 1.05f, 0.05f);
            Part(PrimitiveType.Cube, b.Arm, new Vector3(0f, 0f, 0.3f), new Vector3(0.15f, 0.15f, 0.6f), coat, "Sleeve");
            Part(PrimitiveType.Cube, b.Arm, new Vector3(0f, 0f, 0.6f), new Vector3(0.21f, 0.21f, 0.12f), mask, "Cuff");
            Part(PrimitiveType.Cube, b.Arm, new Vector3(0f, 0.08f, 0.95f), new Vector3(0.13f, 0.15f, 0.62f), new Color(0.72f, 0.75f, 0.82f), "Pistol");
            Part(PrimitiveType.Cube, b.Arm, new Vector3(0f, -0.06f, 0.74f), new Vector3(0.12f, 0.24f, 0.14f), new Color(0.45f, 0.28f, 0.16f), "Grip");
            b.Arm.gameObject.SetActive(false);
            return b;
        }

        static Vector3 World(Vector2 at, float up = 0f) => new Vector3(at.x, up, at.y);

        // ---------------------------------------------------------------- every frame

        public void Update(BallState s, float dt)
        {
            bool fresh = s.Clock > clock + 0.5f; // a new round, perhaps with the same view
            clock = s.Clock;
            if (fresh) { chimes = s.Chimes; shots = s.Shots; SinceChime = 99f; }
            SinceChime += dt;
            Frame();

            for (int i = 0; i < carpets.Length; i++) carpets[i].SetActive(System.Array.IndexOf(s.List, i) >= 0);
            hand.localRotation = Quaternion.Euler(0f, 0f, s.Clock / Rules.Seconds * 90f);
            for (int i = 0; i < bodies.Length; i++) Pose(bodies[i], s.Guests[i], dt, fresh);
            Pistols(s);

            for (int p = 0; p < 2; p++)
            {
                bool show = s.Who[p] >= 0;
                reveals[p].gameObject.SetActive(show);
                if (show) reveals[p].localPosition = World(bodies[s.Who[p]].At, 0.02f + 0.004f * p);
            }

            if (s.Chimes != chimes)
            {
                chimes = s.Chimes;
                SinceChime = 0f;
                if (s.LastChime >= 0)
                {
                    var at = World(Ballroom.Stations[s.LastChime].At, 0.05f);
                    Fx.Shockwave(root, at, UI.Alpha(Gold, 0.75f), 0.8f, 3.6f, 0.9f);
                    Fx.Burst(root, at + new Vector3(0f, 1.8f, -0.4f), Gold, 14, 4f, 0.1f, 0.9f, 6f, glow: true);
                }
            }
            if (s.Shots != shots)
            {
                shots = s.Shots;
                Vector3 from = World(s.ShotFrom, 1.1f), to = World(s.ShotTo, 1.05f), dir = (to - from).normalized;
                Fx.Tracer(root, from + dir * 0.9f, to, new Color(1f, 0.93f, 0.7f), 0.07f, 0.16f);
                Fx.Burst(root, from + dir, new Color(1f, 0.8f, 0.4f), 12, 7f, 0.1f, 0.25f, 4f, glow: true, bias: dir * 2f);
                Fx.Burst(root, to, new Color(0.96f, 0.95f, 0.92f), 16, 5f, 0.09f, 0.7f, 12f, bias: dir); // bits of mask
                Fx.Flash(root, from + dir, new Color(1f, 0.8f, 0.5f), 9f, 5f, 0.15f);
                Fx.Shake(cam, 0.5f);
            }
            fx.Vignette = Mathf.Lerp(fx.Vignette, s.Fear > 0f || s.End != Ending.None ? 0.62f : 0.35f, 1f - Mathf.Exp(-6f * dt));
        }

        void Pose(Body b, BallState.Figure g, float dt, bool jump)
        {
            b.Root.gameObject.SetActive(!g.Gone);
            if (g.Gone) return;
            // Glide: the game moves in steps, and for the joiner in thirty updates a second.
            float k = jump ? 1f : 1f - Mathf.Exp(-28f * dt);
            var before = b.At;
            b.At = Vector2.Lerp(b.At, g.At, k);
            b.Yaw = Mathf.LerpAngle(b.Yaw, g.Yaw, k);
            float moved = jump ? 0f : (b.At - before).magnitude;
            b.Stride += moved * 5.2f;
            float pace = dt > 0f ? Mathf.Clamp01(moved / dt / Rules.Walk) : 0f;
            b.Fall = jump ? 0f : Mathf.MoveTowards(b.Fall, g.Down ? 1f : 0f, dt * 2.6f);

            b.Root.localPosition = World(b.At, Mathf.Abs(Mathf.Sin(b.Stride)) * 0.07f * pace + 0.22f * b.Fall);
            b.Root.localRotation = Quaternion.Euler(0f, b.Yaw, 0f) * Quaternion.Euler(-86f * b.Fall * b.Fall, 0f, 0f);
            float bow = g.Act > 0f ? Mathf.Sin(Mathf.PI * g.Act / Rules.ActTime) : 0f;
            b.Lean.localRotation = Quaternion.Euler(44f * bow, 0f, Mathf.Sin(b.Stride) * 4f * pace);

            b.Arm.gameObject.SetActive(g.Gun > 0f);
            if (g.Gun > 0f) b.Arm.localRotation = Quaternion.Euler(Mathf.Lerp(80f, 0f, Mathf.SmoothStep(0f, 1f, g.Gun / Rules.DrawTime)), 0f, 0f);
        }

        /// <summary>A line to whoever is in front of a pistol, and a disc that closes in on them until it can fire.</summary>
        void Pistols(BallState s)
        {
            int n = 0;
            for (int i = 0; i < s.Guests.Length && n < 2 && s.End == Ending.None; i++)
            {
                var g = s.Guests[i];
                if (g.Gun <= 0f || g.Mark < 0) continue;
                float ready = Mathf.Clamp01(g.Gun / Rules.DrawTime), width = Mathf.Lerp(3f, 1.1f, ready);
                Vector3 from = World(bodies[i].At, 1.1f), to = World(bodies[g.Mark].At, 1.05f);
                rings[n].gameObject.SetActive(true);
                rings[n].localPosition = World(bodies[g.Mark].At, 0.03f);
                rings[n].localScale = new Vector3(width, 0.004f, width);
                rings[n].GetComponent<Renderer>().material.color = UI.Alpha(Danger, ready < 1f ? 0.3f : 0.65f + 0.3f * UI.Pulse(14f));
                aims[n].gameObject.SetActive((to - from).sqrMagnitude > 0.01f);
                if ((to - from).sqrMagnitude > 0.01f)
                {
                    aims[n].localPosition = (from + to) / 2f;
                    aims[n].localRotation = Quaternion.LookRotation(to - from);
                    aims[n].localScale = new Vector3(0.035f, 0.035f, (to - from).magnitude);
                }
                n++;
            }
            for (; n < 2; n++) { rings[n].gameObject.SetActive(false); aims[n].gameObject.SetActive(false); }
        }
    }
}
