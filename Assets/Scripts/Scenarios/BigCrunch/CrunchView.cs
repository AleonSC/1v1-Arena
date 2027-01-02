using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Crunch.Sim;
using UnityEngine;

namespace Crunch
{
    /// <summary>What you see: thirty-six thousand planets round seven black holes, two gods above them, and the light of all that. How it looks is in the shaders (Resources/BigCrunch).</summary>
    public sealed class CrunchView : Foresight.IPicture<Heavens>
    {
        const int N = Rules.Planets, Across = 256, Down = (N + Across - 1) / Across, Tails = 1600, Dots = 30;

        sealed class Place
        {
            public GameObject Gas, Swirl, Ring, Hole, Power;
            public Material GasLight, SwirlLight, RingLight, PowerLight;
            public void Show(bool on) { foreach (var g in new[] { Gas, Swirl, Ring, Hole }) if (g.activeSelf != on) g.SetActive(on); }
        }
        struct Ripple { public Vector3 At; public Vector4 Color; public float Wide, Left; }

        public readonly CrunchEye Eye;
        /// <summary>Only for pictures: the camera stays close to one of them.</summary>
        public int Close = -1;
        /// <summary>Where the galaxies are shown.</summary>
        public readonly Vector2[] At = new Vector2[Rules.Galaxies];
        readonly Transform root;
        readonly Place[] places = new Place[Rules.Galaxies];
        readonly CrunchGod[] gods = new CrunchGod[2];
        readonly Vector2[] sits = new Vector2[2], push = new Vector2[2];
        readonly float[] looks = new float[2];
        readonly int who;

        // The planets: where they are and how hot, and which colour they have by now
        readonly Texture2D where, tones;
        readonly float[] dots = new float[Across * Down * 4], tone = new float[N * 3];
        readonly Color32[] colors = new Color32[Across * Down];
        readonly Mesh planets, tails;
        readonly Material ball, tail;
        bool sized;
        readonly Vector3[] tailAt = new Vector3[Tails * 4];
        readonly Color32[] tailColor = new Color32[Tails * 4];

        readonly GameObject[] waves = new GameObject[8], aims = new GameObject[Dots];
        readonly Material[] waveLight = new Material[8], aimLight = new Material[Dots];
        readonly Vector2[] way = new Vector2[Dots + 1];
        readonly List<Ripple> ripples = new List<Ripple>();
        readonly Material dark;
        readonly Vector2[] before = new Vector2[Rules.Galaxies];
        readonly Foresight.Slip[] slip = new Foresight.Slip[Rules.Galaxies];
        float clock = 7f;
        bool fresh = true;

        /// <param name="who">Who plays here, or -1 for somebody who only watches.</param>
        public CrunchView(Transform parent, int who)
        {
            this.who = who;
            root = new GameObject("Big Crunch").transform;
            root.SetParent(parent, false);
            CrunchShapes.Prepare();
            Eye = new CrunchEye(root);
            dark = CrunchLook.Get("CrunchDark");

            for (int i = 0; i < places.Length; i++)
            {
                var p = places[i] = new Place();
                (GameObject, Material) Light(string name, Mesh mesh, Glow kind) { var m = Lit(kind, CrunchLook.Team[Mathf.Min(i, 2)]); return (CrunchLook.Thing(root, name, mesh, m), m); }
                (p.Gas, p.GasLight) = Light("Gas", CrunchLook.Flat, Glow.Gas);
                (p.Swirl, p.SwirlLight) = Light("Swirl", CrunchLook.Flat, Glow.Swirl);
                (p.Ring, p.RingLight) = Light("Ring of light", CrunchLook.Upright, Glow.Ring);
                p.Hole = CrunchLook.Thing(root, "Black hole", CrunchLook.Ball, dark);
                if (i >= Rules.Gods) continue;
                (p.Power, p.PowerLight) = Light("Power", CrunchLook.Flat, Glow.Power);
                p.Power.SetActive(false);
            }
            for (int i = 0; i < 2; i++) gods[i] = new CrunchGod(root, i);

            where = new Texture2D(Across, Down, TextureFormat.RGBAFloat, false, true) { name = "Where planets are", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            tones = new Texture2D(Across, Down, TextureFormat.RGBA32, false, true) { name = "Colours of planets", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            ball = CrunchLook.Get("CrunchBall");
            ball.SetTexture("_At", where); ball.SetTexture("_Tone", tones);
            planets = new Mesh { name = "Planets", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            CrunchLook.Thing(root, "Planets", planets, ball);

            tail = Lit(Glow.Tail, CrunchLook.White);
            tails = new Mesh { name = "Tails", hideFlags = HideFlags.DontSave };
            tails.MarkDynamic();
            var uv = new Vector4[Tails * 4]; var corners = new int[Tails * 6];
            for (int i = 0; i < Tails; i++)
            {
                int a = i * 4, c = i * 6;
                for (int k = 0; k < 4; k++) uv[a + k] = new Vector4(k >> 1, k & 1, 0f, 0f);
                corners[c] = a; corners[c + 1] = a + 1; corners[c + 2] = a + 2; corners[c + 3] = a + 2; corners[c + 4] = a + 1; corners[c + 5] = a + 3;
            }
            tails.SetVertices(tailAt); tails.SetColors(tailColor); tails.SetUVs(0, uv); tails.SetTriangles(corners, 0);
            tails.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
            CrunchLook.Thing(root, "Tails", tails, tail);

            for (int i = 0; i < waves.Length; i++) { waves[i] = CrunchLook.Thing(root, "Wave", CrunchLook.Flat, waveLight[i] = Lit(Glow.Wave, CrunchLook.White)); waves[i].SetActive(false); }
            for (int i = 0; i < Dots; i++) { aims[i] = CrunchLook.Thing(root, "Aim", CrunchLook.Flat, aimLight[i] = Lit(Glow.Dot, CrunchLook.Team[Mathf.Max(0, who)])); aims[i].SetActive(false); }
        }

        static Material Lit(Glow kind, Vector4 color)
        {
            var m = CrunchLook.Get("CrunchGlow");
            m.SetFloat("_Kind", (float)kind);
            m.SetVector("_Team", color);
            m.renderQueue = 3000 + (int)kind;
            return m;
        }

        /// <summary>For another round: nothing glides there from where it was.</summary>
        public void Reset() { fresh = true; sized = false; ripples.Clear(); for (int i = 0; i < slip.Length; i++) slip[i] = default; }

        /// <summary>Before every step.</summary>
        public void Before(Heavens h) { for (int i = 0; i < before.Length; i++) before[i] = h.G[i].At; }

        void Foresight.IPicture<Heavens>.Mark(Heavens a, Heavens b, float t) { for (int i = 0; i < slip.Length; i++) slip[i].Mark(Vector2.Lerp(a.G[i].At, b.G[i].At, t)); }
        void Foresight.IPicture<Heavens>.Settle(Heavens a, Heavens b, float t) { for (int i = 0; i < slip.Length; i++) slip[i].Settle(Vector2.Lerp(a.G[i].At, b.G[i].At, t), 8f); }
        void Foresight.IPicture<Heavens>.Fade(float left) { for (int i = 0; i < slip.Length; i++) slip[i].Fade(left); }

        // ----

        void Wave(Vector2 at, Vector4 color, float wide)
        {
            if (ripples.Count == waves.Length) ripples.RemoveAt(0);
            ripples.Add(new Ripple { At = new Vector3(at.x, 0.8f, at.y), Color = color, Wide = wide, Left = 1f });
        }

        public void Happen(Heavens h, in Moment m)
        {
            var g = h.G[m.Who];
            var own = CrunchLook.Team[Mathf.Min(m.Who, 2)];
            switch (m.Kind)
            {
                case Ev.Throw: Wave(g.At, own, 9f); break;
                case Ev.Merge: Wave(h.G[Mathf.Clamp(m.N, 0, Rules.Galaxies - 1)].At, CrunchLook.White, 18f); Eye.Shake = 1.4f; break;
                case Ev.Over: Eye.Shake = 1f; break;
                case Ev.Cast:
                    bool good = Rules.Good(m.N);
                    Wave(h.G[good ? m.Who : 1 - m.Who].At, good ? own : CrunchLook.Bad, 20f);
                    Wave(g.At, own, 12f);
                    if (m.N == (int)Power.Quake) Eye.Shake = 1f;
                    break;
            }
        }

        /// <param name="blend">How far it is from the step before to this one.</param>
        /// <param name="along">The same for the planets.</param>
        /// <param name="still">For pictures: everything is where it would be after a while.</param>
        public void Draw(Heavens h, Swarm s, float blend, float along, float dt, bool still = false)
        {
            clock += dt;
            still |= fresh;
            Shader.SetGlobalFloat("_Clock", clock);
            for (int i = 0; i < At.Length; i++) { var p = (Vector2)(Vector3.Lerp(before[i], h.G[i].At, blend) + slip[i].By); At[i] = p; }
            Vector3 On(int i, float high) => new Vector3(At[i].x, high, At[i].y);
            Eye.Follow(On(Mathf.Max(0, Close), 0f), On(Close < 0 ? 1 : Close, 0f), h.Over && h.Since > 0.3f, Close >= 0, still, dt);
            Swarm(s, along, dt);
            var ahead = Eye.World.transform.localRotation;

            for (int i = 0; i < places.Length; i++)
            {
                var g = h.G[i]; var p = places[i];
                bool there = g.Alive && g.R > 0.1f;
                p.Show(there);
                Eye.Picture.Holes[i] = default;
                if (!there) { if (p.Power != null) p.Power.SetActive(false); continue; }
                float r = g.R * (1f + g.Pulse * 0.1f), full = Mathf.Min(1f, g.Count / 700f), wide = (g.Out + 0.6f) * Mathf.Max(0.2f, full);
                Set(p.Gas, On(i, -0.1f), wide); Set(p.Swirl, On(i, 0.05f), r * 2.9f); Set(p.Ring, On(i, 0f), r * 2f); Set(p.Hole, On(i, 0f), r);
                if (full <= 0.03f) p.Gas.SetActive(false);
                p.Ring.transform.localRotation = ahead;
                var own = new Vector4(g.Spin, r / wide, g.God ? Mathf.Clamp01((g.Mass - 68f) / 18f) : 0f, 0f);
                p.GasLight.SetVector("_Hole", own); p.SwirlLight.SetVector("_Hole", own); p.RingLight.SetVector("_Hole", own);
                var seen = Eye.Seen(p.Hole.transform.position);
                Eye.Picture.Holes[i] = new Vector4(seen.x, seen.y, g.R / Vector3.Distance(p.Hole.transform.position, Eye.World.transform.position) * CrunchEye.Lens * 0.5f, 1f);
                if (p.Power == null) continue;
                int which = g.Has(Power.Halo) ? 0 : g.Has(Power.Famine) ? 2 : g.Has(Power.Lead) ? 3 : g.Has(Power.Swift) ? 1 : -1;
                p.Power.SetActive(which >= 0);
                if (which < 0) continue;
                Set(p.Power, On(i, 1.1f), g.Out + 1.8f);
                p.PowerLight.SetVector("_Hole", own);
                p.PowerLight.SetVector("_Power", new Vector4(which, Mathf.Min(1f, g.On[new[] { 0, 1, 3, 4 }[which]] * 3f), 0f, 0f));
            }

            Bend();

            for (int i = 0; i < ripples.Count; i++) { var w = ripples[i]; w.Left -= dt * 1.25f; ripples[i] = w; }
            ripples.RemoveAll(w => w.Left <= 0f);
            for (int i = 0; i < waves.Length; i++)
            {
                bool on = i < ripples.Count;
                if (waves[i].activeSelf != on) waves[i].SetActive(on);
                if (!on) continue;
                var w = ripples[i];
                Set(waves[i], w.At, w.Wide * (1.05f - w.Left * w.Left));
                waveLight[i].SetVector("_Team", w.Color); waveLight[i].SetVector("_Power", new Vector4(0f, w.Left, 0f, 0f));
            }

            // The way that what they hold would fly if they let go now. White: into the rival's hole
            bool aiming = who >= 0 && h.G[who].Held.Hold && !h.Over;
            int ends = -1, points = aiming ? Crunch.Sim.Swarm.Foresee(h, who, way, 0.06f, out ends) : 0;
            for (int i = 0; i < Dots; i++)
            {
                bool on = i + 1 < points;
                if (aims[i].activeSelf != on) aims[i].SetActive(on);
                if (!on) continue;
                float slide = clock * 2.4f % 1f, far = (i + slide) / Dots;
                var at = Vector2.Lerp(way[i], way[i + 1], slide) + At[who] - h.G[who].At;
                Set(aims[i], new Vector3(at.x, 0.6f, at.y), 0.62f - far * 0.2f);
                aimLight[i].SetVector("_Team", ends == 1 - who ? CrunchLook.White : CrunchLook.Team[who]);
                aimLight[i].SetVector("_Power", new Vector4(0f, 1.5f * Mathf.Min(1f, (i + slide) * 0.5f) * (1f - far * 0.5f) * (0.8f + 0.2f * h.G[who].Wind), 0f, 0f));
            }

            for (int i = 0; i < 2; i++) God(h, i, dt, still);
            fresh = false;
        }

        /// <summary>A hole bends light less next to a larger one, and once it fills the picture: otherwise what they do to it shows twice.</summary>
        void Bend()
        {
            var all = Eye.Picture.Holes; float wide = Eye.World.aspect;
            for (int i = 0; i < all.Length; i++)
            {
                float left = 1f - Mathf.SmoothStep(0f, 1f, (all[i].z - 0.18f) / 0.17f);
                for (int j = 0; j < all.Length; j++)
                    if (all[j].z > all[i].z * 1.5f) left *= Mathf.SmoothStep(0f, 1f, new Vector2((all[i].x - all[j].x) * wide, all[i].y - all[j].y).magnitude / all[j].z - 1.6f);
                all[i].w = left;
            }
        }

        static void Set(GameObject g, Vector3 at, float size) { g.transform.localPosition = at; g.transform.localScale = Vector3.one * size; }

        void God(Heavens h, int i, float dt, bool still)
        {
            Galaxy o = h.G[i], f = h.G[1 - i];
            float gone = h.Over && h.Loser == i ? Mathf.Min(1f, h.Since / 2.6f) : h.Over && !o.Alive ? 1f : 0f, near = still ? 1f : 1f - Mathf.Exp(-dt * 6f);
            sits[i] += (At[i] - sits[i]) * near;
            // Their own z points at the camera, which is where the world's points away from
            var to = (f.At - o.At).normalized;
            float want = Mathf.Atan2(to.x * 0.8f, 0.75f - to.y * 0.35f);
            looks[i] += (want - looks[i]) * (still ? 1f : 1f - Mathf.Exp(-dt * 5f));
            float c = Mathf.Cos(looks[i]), s = Mathf.Sin(looks[i]);
            Vector2 Own(Vector2 v) => new Vector2(v.x * c + v.y * s, v.x * s - v.y * c);
            push[i] = Vector2.MoveTowards(push[i], gone > 0f ? Vector2.zero : Vector2.ClampMagnitude(o.Held.Move, 1f), still ? 9f : dt * 9f);
            var at = new Vector3(sits[i].x, 5f + Mathf.Sin(clock * 1.25f + i * 2f) * 0.3f - gone * 5f, sits[i].y + 1.6f);
            gods[i].Draw(at, looks[i], new Gesture { Push = Own(push[i]), Aim = Own(o.Aim), Wind = o.Wind, Threw = o.Threw, Cast = o.Cast, Gone = gone }, gone, still ? 0.5f : dt);
        }

        /// <summary>All planets into the two pictures, in parts side by side. They are shown as far back along their way as this moment is before the step.</summary>
        void Swarm(Swarm s, float blend, float dt)
        {
            var all = s.All;
            if (!sized) Sizes(all);
            float back = (1f - blend) * Rules.Dt, near = fresh ? 1f : 1f - Mathf.Exp(-dt * 1.6f), warm = fresh ? 1f : 1f - Mathf.Exp(-dt * 13f);
            const int parts = 8, each = N / parts;
            Parallel.For(0, parts, which =>
            {
                for (int i = which * each, last = i + each; i < last; i++)
                {
                    ref Planet p = ref all[i];
                    int q = i * 4, c = i * 3;
                    if (p.Mode == Mode.Gone) { dots[q + 1] = -999f; continue; }
                    dots[q] = p.X - p.VX * back; dots[q + 1] = p.Y - p.VY * back; dots[q + 2] = p.Z - p.VZ * back;
                    dots[q + 3] += ((p.Mode == Mode.Fly && p.Age < 1.6f && p.By >= 0 ? 1f : p.Mode == Mode.Held ? 0.8f : 0f) - dots[q + 3]) * warm;
                    // Stolen planets slowly change sides
                    var to = CrunchLook.Planets[p.Own > 2 ? 2 : p.Own][i % 5];
                    tone[c] += (to.x - tone[c]) * near; tone[c + 1] += (to.y - tone[c + 1]) * near; tone[c + 2] += (to.z - tone[c + 2]) * near;
                    colors[i] = new Color32((byte)(tone[c] * 255f + 0.5f), (byte)(tone[c + 1] * 255f + 0.5f), (byte)(tone[c + 2] * 255f + 0.5f), 255);
                }
            });
            where.SetPixelData(dots, 0); where.Apply(false);
            tones.SetPixels32(colors); tones.Apply(false);
            ball.SetVector("_Lens", new Vector4(CrunchEye.Lens, Eye.High, 0f, 0f));

            // Every second one that was thrown pulls a tail
            int n = 0;
            var eye = Eye.World.transform.localPosition;
            for (int i = 1; i < N && n < Tails; i += 2)
            {
                ref Planet p = ref all[i];
                if (p.Mode != Mode.Fly || p.Age >= 1.6f || p.By < 0) continue;
                Vector3 at = new Vector3(dots[i * 4], dots[i * 4 + 1], dots[i * 4 + 2]), end = at - new Vector3(p.VX, p.VY, p.VZ) * 0.055f, side = Vector3.Cross(end - at, eye - at).normalized * 0.055f;
                int a = n++ * 4;
                tailAt[a] = at - side; tailAt[a + 1] = at + side; tailAt[a + 2] = end - side; tailAt[a + 3] = end + side;
                var color = colors[i];
                color.a = 190; tailColor[a] = tailColor[a + 1] = color;
                color.a = 0; tailColor[a + 2] = tailColor[a + 3] = color;
            }
            if (n == 0 && tailed == 0) return;
            for (int i = n * 4; i < Mathf.Max(n, tailed) * 4; i++) tailAt[i] = default;
            tailed = n;
            tails.SetVertices(tailAt); tails.SetColors(tailColor);
        }
        int tailed;

        /// <summary>Their squares: which dot each belongs to, and how large it is. These never change in a round.</summary>
        void Sizes(Planet[] all)
        {
            sized = true;
            var at = new Vector3[N * 4]; var corner = new Vector4[N * 4]; var own = new Vector4[N * 4]; var corners = new int[N * 6];
            for (int i = 0; i < N; i++)
            {
                float u = (i % Across + 0.5f) / Across, v = (i / Across + 0.5f) / Down;
                for (int k = 0; k < 4; k++) { corner[i * 4 + k] = new Vector4((k & 1) * 2 - 1, (k >> 1) * 2 - 1, u, v); own[i * 4 + k] = new Vector4(all[i].Size, i * 0.618034f % 1f, 0f, 0f); }
                int a = i * 4, c = i * 6;
                corners[c] = a; corners[c + 1] = a + 2; corners[c + 2] = a + 1; corners[c + 3] = a + 1; corners[c + 4] = a + 2; corners[c + 5] = a + 3;
            }
            planets.Clear();
            planets.SetVertices(at); planets.SetUVs(0, corner); planets.SetUVs(1, own); planets.SetTriangles(corners, 0);
            planets.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f); // the shader puts them where they are
        }

        public void Destroy()
        {
            Eye.Free();
            foreach (var g in gods) g.Destroy();
            foreach (var m in new UnityEngine.Object[] { where, tones, planets, tails, ball, tail, dark }) UnityEngine.Object.Destroy(m);
            foreach (var p in places) foreach (var m in new[] { p.GasLight, p.SwirlLight, p.RingLight, p.PowerLight }) if (m != null) UnityEngine.Object.Destroy(m);
            foreach (var m in waveLight) UnityEngine.Object.Destroy(m);
            foreach (var m in aimLight) UnityEngine.Object.Destroy(m);
        }
    }
}
