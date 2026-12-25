using Masked.Sim;
using UnityEngine;

namespace Masked
{
    /// <summary>
    /// The picture, on both machines, from a BallState. The room, the guests and their light were made in Blender (Art/Masquerade);
    /// this puts them where they belong and shows what is going on.
    /// </summary>
    public sealed class BallView
    {
        static readonly Color Gold = new Color(1f, 0.74f, 0.3f), Night = new Color(0.012f, 0.008f, 0.018f), Danger = new Color(1f, 0.13f, 0.07f);

        /// <summary>Middles of the wall lights: SCONCES in Art/Masquerade/ball.py. Each has three candles.</summary>
        static readonly float[] Sconces = { -8.9f, -1.25f, 2.45f, 6.35f };
        /// <summary>Where the clock's hand and its pendulum turn.</summary>
        static readonly Vector3 Dial = new Vector3(0.6f, 2.36f, 5.785f), Swing = new Vector3(0.6f, 1.83f, 6.1f);
        /// <summary>The chandeliers, as in Masked.cginc: they hang above the picture, but shadows fall away from them.</summary>
        static readonly Vector3[] Chandeliers = { new Vector3(-7f, 4.3f, 0f), new Vector3(0f, 4.3f, 0f), new Vector3(7f, 4.3f, 0f) };
        const int Shades = 32; // as in MaskedFloor.shader

        readonly Transform root;
        readonly Camera cam;
        readonly PostFx fx;
        readonly BallGuest[] guests = new BallGuest[Rules.Guests];
        readonly BallMark[] errands = new BallMark[Ballroom.Stations.Length], aims = new BallMark[2], reveals = new BallMark[2];
        readonly Transform[] lines = new Transform[2];
        readonly Renderer[] flames = new Renderer[Sconces.Length * 4];
        readonly BallMark chime;
        readonly Transform hand, pendulum;
        readonly Vector4[] feet = new Vector4[Shades], shades = new Vector4[Shades];
        static readonly int feetId = Shader.PropertyToID("_MaskedFeet"), shadesId = Shader.PropertyToID("_MaskedShades"), color = Shader.PropertyToID("_Color");
        int chimes = -1, shots = -1;
        float clock = -1f, time, fear, bang;
        Vector3 bangAt;

        /// <summary>Seconds since the last chime, for the HUD.</summary>
        public float SinceChime { get; private set; } = 99f;

        public BallView(Transform root)
        {
            this.root = root;
            // Only bits that fly about are lit by Unity.
            Make.Atmosphere(new Color(0.75f, 0.62f, 0.5f), new Color(0.6f, 0.45f, 0.36f), new Color(0.3f, 0.2f, 0.16f), Night, 0f);
            BallLook.Prepare();

            cam = Make.Cam(root, "Camera", Night);
            fx = cam.GetComponent<PostFx>();
            fx.Set(0.55f, 0.8f, 0.35f, 1.08f, 0.16f);
            Frame();

            BallLook.Put("Ball", root, still: true);
            BallLook.Put("Flowers", root);
            hand = BallLook.Put("ClockHands", root);
            hand.localPosition = Dial;
            pendulum = BallLook.Put("Pendulum", root);
            pendulum.localPosition = Swing;
            for (int i = 0; i < flames.Length; i++)
            {
                int c = i % 4; // three candles, and the glow round all of them
                var at = c == 3 ? new Vector3(Sconces[i / 4], 2.1f, Ballroom.HalfDepth - 0.5f) : new Vector3(Sconces[i / 4] + (c - 1) * 0.21f, c == 1 ? 2.31f : 2.24f, Ballroom.HalfDepth - 0.16f - (c == 1 ? 0.34f : 0.24f));
                flames[i] = Make.Prim(PrimitiveType.Cube, root, at, Vector3.one * (c == 3 ? 2.6f : 0.42f), Color.white, "Flame", collider: false).GetComponent<Renderer>();
                flames[i].material = Looks.New(Looks.Kind.Glow, Gold);
                Make.NoShadow(flames[i].gameObject);
            }
            for (int i = 0; i < guests.Length; i++) guests[i] = new BallGuest(root, i);
            for (int i = 0; i < errands.Length; i++) errands[i] = BallLook.On(root, BallLook.Mark.Errand, Gold, Ballroom.Stations[i].Reach, "Errand " + i);
            chime = BallLook.On(root, BallLook.Mark.Chime, Gold, 4.6f, "Chime");
            for (int p = 0; p < 2; p++)
            {
                aims[p] = BallLook.On(root, BallLook.Mark.Aim, Danger, 1.25f, "Aim " + p);
                reveals[p] = BallLook.On(root, BallLook.Mark.Player, Make.PlayerColors[p], 1.15f, "Reveal " + p);
                lines[p] = Make.Glow(PrimitiveType.Cube, root, Vector3.zero, Vector3.one, UI.Alpha(Danger, 0.6f), "Line").transform;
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
            cam.nearClipPlane = far * 0.25f; cam.farClipPlane = far + 40f; // tight: the inlays of the floor lie two millimetres apart
        }

        /// <summary>Where something in the room is on the HUD.</summary>
        public Vector2 OnHud(Vector2 at, float height)
        {
            var s = cam.WorldToScreenPoint(new Vector3(at.x, height, at.y));
            return new Vector2(s.x / Screen.width * UI.W, (1f - s.y / Screen.height) * UI.H);
        }

        static Vector3 World(Vector2 at, float up = 0f) => new Vector3(at.x, up, at.y);

        // ---------------------------------------------------------------- every frame

        public void Update(BallState s, float dt)
        {
            bool fresh = s.Clock > clock + 0.5f; // a new round, perhaps with the same view
            clock = s.Clock;
            if (fresh) { chimes = s.Chimes; shots = s.Shots; SinceChime = 99f; bang = 0f; }
            SinceChime += dt;
            time += dt;
            Frame();

            bool pistol = false;
            for (int i = 0; i < guests.Length; i++)
            {
                guests[i].Pose(s.Guests[i], dt, fresh, time);
                pistol |= s.Guests[i].Gun > 0f;
                Shade(i, guests[i]);
            }
            Shader.SetGlobalVectorArray(feetId, feet);
            Shader.SetGlobalVectorArray(shadesId, shades);

            for (int i = 0; i < errands.Length; i++)
                if (System.Array.IndexOf(s.List, i) >= 0) errands[i].Show(Ballroom.Stations[i].At, 0.03f, s.End == Ending.None ? 1f : 0.3f);
                else errands[i].Hide();
            // The hand reaches twelve when the time runs out.
            hand.localRotation = Quaternion.Euler(0f, 0f, s.Clock / Rules.Seconds * 90f) * Quaternion.Euler(0f, 180f, 0f);
            pendulum.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(time * Mathf.PI)) * Quaternion.Euler(0f, 180f, 0f);
            Pistols(s);

            for (int p = 0; p < 2; p++)
                if (s.Who[p] >= 0) reveals[p].Show(guests[s.Who[p]].At, 0.05f + 0.004f * p);
                else reveals[p].Hide();

            if (s.Chimes != chimes)
            {
                chimes = s.Chimes;
                SinceChime = 0f;
                if (s.LastChime >= 0) Fx.Burst(root, World(Ballroom.Stations[s.LastChime].At, 1.9f) + Vector3.back * 0.4f, Gold, 14, 4f, 0.07f, 0.9f, 6f, glow: true);
            }
            if (SinceChime < 1.4f && s.LastChime >= 0) chime.Show(Ballroom.Stations[s.LastChime].At, 0.04f, 1f, 1f - Mathf.Pow(1f - SinceChime / 1.4f, 2f));
            else chime.Hide();

            if (s.Shots != shots)
            {
                shots = s.Shots;
                Vector3 from = World(s.ShotFrom, 1.27f), to = World(s.ShotTo, 1.2f), dir = (to - from).normalized;
                bangAt = from + dir;
                bang = 1f;
                Fx.Tracer(root, from + dir * 0.9f, to, new Color(1f, 0.93f, 0.7f), 0.07f, 0.16f);
                Fx.Burst(root, bangAt, new Color(1f, 0.8f, 0.4f), 12, 7f, 0.08f, 0.25f, 4f, glow: true, bias: dir * 2f);
                Fx.Burst(root, to, new Color(0.96f, 0.95f, 0.92f), 16, 5f, 0.07f, 0.7f, 12f, bias: dir); // bits of mask
                Fx.Shake(cam, 0.5f);
            }
            bang *= Mathf.Exp(-11f * dt);
            fear = Mathf.MoveTowards(fear, pistol || s.Fear > 0f ? 1f : 0f, dt * 2.5f);
            Candles();
            fx.Vignette = Mathf.Lerp(fx.Vignette, s.Fear > 0f || s.End != Ending.None ? 0.6f : 0.35f, 1f - Mathf.Exp(-6f * dt));
        }

        void Candles()
        {
            float room = 1f + 0.012f * Mathf.Sin(time * 7.3f) + 0.012f * Mathf.Sin(time * 11.9f);
            BallLook.Mood(room, fear, bangAt, bang * 26f);
            for (int i = 0; i < flames.Length; i++)
            {
                float flicker = 0.85f + 0.09f * Mathf.Sin(time * 9f + i * 2.1f) + 0.06f * Mathf.Sin(time * 17f + i * 4.7f);
                var c = i % 4 == 3 ? new Color(1f, 0.5f, 0.18f, 0.2f * flicker) : new Color(1f, 0.66f, 0.28f, 0.95f * flicker);
                flames[i].sharedMaterial.SetColor(color, c); // each flame has a material of its own
            }
        }

        /// <summary>The shadow of a guest: dark round their feet, and falling away from the chandeliers.</summary>
        void Shade(int i, BallGuest g)
        {
            if (!g.Shown) { feet[i] = new Vector4(0f, 0f, 1f, 0f); shades[i] = new Vector4(1f, 0f, 1f, 0f); return; }
            Vector3 body = World(g.At, 0.9f), from = Vector3.zero;
            foreach (var c in Chandeliers)
            {
                var to = c - body;
                from += to / (to.sqrMagnitude * to.magnitude);
            }
            var away = new Vector2(-from.x, -from.z) / Mathf.Max(from.y, 0.0001f) * 1.5f;
            float wide = 0.4f;
            if (g.Fallen > 0f) // lying on their back, feet where they stood
            {
                away = Vector2.Lerp(away, Ballroom.Heading(g.Yaw) * -1.5f, g.Fallen);
                wide = Mathf.Lerp(wide, 0.5f, g.Fallen);
            }
            float far = Mathf.Clamp(away.magnitude, 0.05f, 2.2f);
            var way = away.sqrMagnitude > 1e-6f ? away.normalized : Vector2.up;
            feet[i] = new Vector4(g.At.x, g.At.y, wide, 1f);
            shades[i] = new Vector4(way.x, way.y, far, 0f);
        }

        /// <summary>A line to whoever is in front of a pistol, and a ring that closes round them until it can fire.</summary>
        void Pistols(BallState s)
        {
            int n = 0;
            for (int i = 0; i < s.Guests.Length && n < 2 && s.End == Ending.None; i++)
            {
                var g = s.Guests[i];
                if (g.Gun <= 0f || g.Mark < 0) continue;
                float ready = Mathf.Clamp01(g.Gun / Rules.DrawTime);
                Vector3 to = World(guests[g.Mark].At, 1.2f), from = World(guests[i].At, 1.27f), dir = to - from;
                aims[n].Show(guests[g.Mark].At, 0.06f + 0.004f * n, ready < 1f ? 0.75f : 1f + 0.5f * UI.Pulse(14f), ready);
                float far = dir.magnitude;
                bool line = far > 1f;
                lines[n].gameObject.SetActive(line);
                if (line) // from the muzzle
                {
                    from += dir / far * 0.85f;
                    lines[n].localPosition = (from + to) / 2f;
                    lines[n].localRotation = Quaternion.LookRotation(dir);
                    lines[n].localScale = new Vector3(0.03f, 0.03f, (to - from).magnitude);
                }
                n++;
            }
            for (; n < 2; n++) { aims[n].Hide(); lines[n].gameObject.SetActive(false); }
        }
    }
}
