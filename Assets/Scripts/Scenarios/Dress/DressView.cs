using Robed.Sim;
using Foresight;
using UnityEngine;

namespace Robed
{
    /// <summary>
    /// What there is to see: the two, the stage, light, and the camera, which looks past the shoulder of whoever sits here. While robes are
    /// chosen it shows whoever chooses.
    /// </summary>
    public sealed class DressView : IPicture<Game>
    {
        struct Was { public Vector3 At; public float Face, T; public int N; }
        sealed class Ring { public MeshRenderer Shape; public Material Paint; public float Age = 9f, Life = 1f, Size, Any; public int Kind; }

        static readonly int what = Shader.PropertyToID("_What"), glow = Shader.PropertyToID("_Glow");
        static readonly float[] lives = { 0.3f, 0.42f, 0.5f, 0.6f };
        const float Turn = Mathf.Rad2Deg;

        readonly DressWorld world;
        readonly DressTrails trails;
        readonly DressFilm film;
        readonly Mesh card;
        readonly Ring[] rings = new Ring[8];
        readonly Was[] was = new Was[2];
        readonly Slip[] slip = new Slip[2];
        readonly float[] echo = new float[2];
        readonly int[] dashes = new int[2];
        readonly bool[] acts = new bool[8];
        readonly PlayerView whose;
        int ring;
        float clock, shake, hit, angle, far = 4f, high = 1.5f, low = 1f, open = 40f;
        Vector3 middle;
        bool cut = true;

        public readonly Camera Camera;
        public readonly DressMan[] Men = new DressMan[2];
        /// <summary>Whose shoulder this is.</summary>
        public int Me { get; private set; }
        /// <summary>Looks from here to there instead, for the menu's picture (Tools/DressPress).</summary>
        public (Vector3 From, Vector3 To, float Open)? Eye;

        public DressView(Transform root)
        {
            Camera = Make.Cam(root, "Stage camera", Color.black);
            Camera.nearClipPlane = 0.05f; Camera.farClipPlane = 420f;
            Camera.GetComponent<PostFx>().enabled = false; // DressFilm does it here
            film = Camera.gameObject.AddComponent<DressFilm>();
            whose = Camera.gameObject.AddComponent<PlayerView>();
            DressLook.Load();
            world = new DressWorld(root);
            trails = new DressTrails(root, world.Air, world.Below);
            for (int i = 0; i < 2; i++) Men[i] = new DressMan(root, i);
            card = DressLook.New("Card");
            card.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            card.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
            card.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            card.bounds = DressLook.Everywhere;
            for (int i = 0; i < rings.Length; i++)
            {
                var m = DressLook.Paint("DressRing");
                rings[i] = new Ring { Paint = m, Shape = DressLook.Put(root, "Burst", card, m) };
                rings[i].Shape.enabled = false;
            }
        }

        public void Destroy()
        {
            world.Destroy(); trails.Destroy(); Object.Destroy(card);
            foreach (var m in Men) m.Destroy();
            foreach (var r in rings) Object.Destroy(r.Paint);
        }

        public void Reset(Game g)
        {
            Dressed(g);
            foreach (var m in Men) m.Fresh();
            trails.Clear(); world.Clear();
            for (int i = 0; i < 2; i++) { slip[i] = default; echo[i] = 0f; }
            shake = hit = 0f;
            cut = true;
            Before(g);
        }

        void Dressed(Game g) { for (int i = 0; i < 2; i++) Men[i].Wear(g.P[i].Robe, g.P[1 - i].Robe); }

        // ---------------------------------------------------------------- between two steps

        /// <summary>How it was a step ago.</summary>
        public void Before(Game g) { for (int i = 0; i < 2; i++) was[i] = new Was { At = g.P[i].At, Face = g.P[i].Face, T = g.P[i].T, N = g.P[i].N }; }

        void IPicture<Game>.Mark(Game a, Game b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Vector3.Lerp(a.P[i].At, b.P[i].At, t)); }
        void IPicture<Game>.Settle(Game a, Game b, float t) { for (int i = 0; i < 2; i++) slip[i].Settle(Vector3.Lerp(a.P[i].At, b.P[i].At, t), 1.5f); }
        void IPicture<Game>.Fade(float left) { for (int i = 0; i < 2; i++) slip[i].Fade(left); }

        // ---------------------------------------------------------------- what happens

        void Burst(Vector3 at, Vector3 color, int kind, float size)
        {
            var r = rings[ring = (ring + 1) % rings.Length];
            r.Age = 0f; r.Kind = kind; r.Size = size; r.Life = lives[kind]; r.Any = Random.value * 6f;
            r.Shape.transform.position = at;
            r.Shape.enabled = true;
            r.Paint.SetVector(glow, new Vector4(color.x, color.y, color.z, 0f));
        }

        void Shake(float by) => shake = Mathf.Max(shake, by);

        /// <summary>Where the striking hand or foot is, if it is near where the rules say.</summary>
        Vector3 Contact(int who, Move move, Vector3 at)
        {
            var m = Men[who];
            if (move == Move.None) { var hand = m.Bones.Hands[1]; return (hand - at).magnitude < 0.6f ? Vector3.Lerp(hand, at, 0.35f) : at; }
            var limb = m.Striking(Rules.Of(move).Limb);
            return (limb - at).magnitude < 0.6f ? Vector3.Lerp(limb, at, 0.35f) : at;
        }

        public void Happen(Game g, in Sim.Event e)
        {
            if (e.Kind == Ev.Intro) { Reset(g); return; }
            if (e.Who < 0) return;
            var p = g.P[e.Who]; var m = Men[e.Who]; var o = Men[1 - e.Who];
            Vector3 own = m.Glow, other = o.Glow, ground = new Vector3(p.X, 0.15f, p.Z), at = e.At, white = new Vector3(0.82f, 0.97f, 1f);
            switch (e.Kind)
            {
                case Ev.Hit:
                {
                    var q = g.P[1 - e.Who];
                    if (e.N > 0) at = Contact(1 - e.Who, (Move)e.N, at);
                    var way = new Vector3(Mathf.Sin(q.Face), 0.25f, Mathf.Cos(q.Face));
                    bool big = e.More > 0, last = e.More == 2;
                    Burst(at, other, 0, big ? 1.5f : 0.95f);
                    trails.Add(at, other, big ? 34 : 14, big ? 4.2f : 2.6f, way, 4f);
                    trails.Add(at, own, big ? 16 : 7, 2.4f, way, 2.5f);
                    m.Flash = big ? 0.62f : 0.42f; m.Slip = last ? 0.8f : big ? 0.42f : 0.2f;
                    Shake(last ? 1f : big ? 0.62f : 0.3f);
                    hit = last ? 1f : big ? 0.6f : 0.2f;
                    world.Ripple(p.At, other, big ? 1.3f : 0.6f);
                    break;
                }
                case Ev.Block:
                    at = Contact(1 - e.Who, (Move)e.N, at);
                    Burst(at, own, 2, 0.7f);
                    trails.Add(at, own, e.More > 0 ? 14 : 6, 2f);
                    Shake(e.More > 0 ? 0.35f : 0.14f);
                    m.Flash = 0.4f;
                    break;
                case Ev.Parry:
                    at = Contact(1 - e.Who, Move.None, at);
                    Burst(at, white, 1, 1.9f);
                    trails.Add(at, Vector3.one, 26, 5f, fall: 2f);
                    Shake(0.4f);
                    world.Ripple(p.At, white, 1.4f);
                    m.Flash = 0.8f; o.Slip = 0.5f;
                    break;
                case Ev.Avoid: m.LeaveGhost(); break;
                case Ev.Dash: m.LeaveGhost(); trails.Add(ground, own, 8, 1.6f, up: 1f); break;
                case Ev.Missed:
                {
                    bool late = e.More == 1;
                    m.LeaveGhost();
                    echo[e.Who] = late ? 0.3f : 0.15f;
                    if (late) Burst(new Vector3(p.X, 1.05f, p.Z), own, 3, 2.6f);
                    world.Ripple(p.At, own, late ? 1.3f : 0.6f);
                    trails.Add(at, own, late ? 16 : 7, 2.2f, fall: 1f);
                    break;
                }
                case Ev.Break: case Ev.Crush:
                    Burst(at, own, 1, 2.4f);
                    trails.Add(at, own, 60, 4.5f, wide: 0.5f, fall: 3f, life: 1f);
                    m.Slip = m.Flash = 1f;
                    Shake(0.7f);
                    world.Ripple(p.At, own, 1.8f);
                    break;
                case Ev.Edge:
                    Burst(at, Vector3.one, 0, 1.6f);
                    trails.Add(at, own, 24, 3f);
                    Shake(0.5f);
                    m.Slip = 0.6f;
                    break;
                case Ev.Wave:
                    world.Ripple(p.At, own, 2.4f);
                    Burst(at, own, 0, 3.2f);
                    trails.Add(ground, own, 50, 4f, up: 1.4f, wide: 0.8f, life: 0.9f);
                    Shake(0.5f);
                    break;
                case Ev.Swing: if (Rules.Of((Move)e.N).Heavy) world.Ripple(p.At, own, 0.14f); break;
                case Ev.Ready: world.Ripple(p.At, own, 1.8f); m.Flash = 0.5f; break;
            }
        }

        // ---------------------------------------------------------------- a picture

        static float Toward(float a, float b, float k, float dt) => a + (b - a) * (1f - Mathf.Exp(-k * dt));

        /// <summary>How much of somebody is there, and how they shine.</summary>
        void Form(Fighter p, DressMan m, Game g, float t, float dt)
        {
            m.Worn = Toward(m.Worn, p.Falls > 0 ? 0.55f : 0f, 4f, dt);
            float form = 1f;
            if (p.Act == Act.Dead)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.75f);
                form = Mathf.Lerp(0.34f, 0f, k);
                if (k > 0f && k < 0.95f && Random.value < dt * 70f) trails.Add(m.Bones.At[DressLook.Pel] + new Vector3((Random.value - 0.5f) * 1.2f, 0.05f, (Random.value - 0.5f) * 1.2f), m.Glow, 3, 0.5f, fall: -3.4f, life: 1.1f, size: 0.034f);
            }
            else if (p.Act == Act.Rise) form = Mathf.SmoothStep(0f, 1f, (t - 0.05f) / 1f);
            else if (g.Phase == Phase.Intro) form = Mathf.SmoothStep(0f, 1f, (g.Since - 0.55f) / 0.85f);
            m.Form = form;
            bool seen = form > 0.002f;
            if (seen != m.Seen) m.See(seen);
            m.Flash = Toward(m.Flash, 0f, 14f, dt);
            m.Slip = Toward(m.Slip, p.Act == Act.Broken ? 0.1f : p.Act == Act.Rise ? 0.22f : p.Falls > 0 ? 0.012f : 0f, 9f, dt);
            m.Bright = Toward(m.Bright, p.Act == Act.Broken ? 0.75f + 0.5f * Mathf.Sin(clock * 22f) : p.Act == Act.Charge ? 1.5f + p.Charge * 2.4f : p.Act == Act.Take ? 2.6f : p.Focus >= 1f ? 1.95f : 1.5f, 10f, dt);
        }

        /// <param name="blend">How far from the last step to this one.</param>
        /// <param name="ready">It is about to begin, or has.</param>
        public void Draw(Game g, float blend, bool ready, float dt)
        {
            Me = whose.Player = GameManager.LocalPlayer;
            clock += dt;
            DressWorld.Clock(clock, Camera.pixelHeight);
            float step = dt * g.Pace;
            if (g.Phase == Phase.Dress) Dressed(g);
            for (int i = 0; i < 2; i++)
            {
                var p = g.P[i]; var m = Men[i];
                bool same = p.N == was[i].N;
                float t = same ? Mathf.Lerp(was[i].T, p.T, blend) : p.T * blend, face = Mathf.LerpAngle(was[i].Face * Turn, p.Face * Turn, blend) / Turn;
                Form(p, m, g, t, dt);
                if (echo[i] > 0f)
                {
                    float before = echo[i];
                    echo[i] -= step > 0f ? step : dt * 0.3f;
                    if (Mathf.FloorToInt(before / 0.075f) != Mathf.FloorToInt(echo[i] / 0.075f)) m.LeaveGhost();
                }
                if (p.Act == Act.Dodge && t < 0.26f) { int k = Mathf.FloorToInt(t / 0.07f); if (k != dashes[i]) { dashes[i] = k; m.LeaveGhost(); } } else dashes[i] = 0;
                var at = Vector3.Lerp(was[i].At, p.At, blend) + slip[i].By;
                if (g.Stop > 0f && (p.Act == Act.Hurt || p.Act == Act.Shaken || p.Act == Act.Taken || p.Act == Act.Down || p.Act == Act.Parried)) at.x += 0.012f * Mathf.Sin(clock * 150f); // a jolt
                m.Draw(p, g.P[1 - i], Men[1 - i], at, face, t, step, dt, clock);
                for (int k = 0; k < 4; k++) acts[i * 4 + k] = Acts(p, k);
            }
            Look(g, ready, dt);
            world.Draw(Men, middle, Camera.transform, step + dt * 0.2f);
            trails.Draw(Men, acts, Camera, step, dt);
            foreach (var r in rings)
            {
                if (!r.Shape.enabled) continue;
                r.Age += dt * (g.Stop > 0f ? 0.35f : 1f);
                float k = r.Age / r.Life;
                if (k >= 1f) { r.Shape.enabled = false; continue; }
                r.Paint.SetVector(what, new Vector4(k, r.Kind, r.Any, 0f));
                r.Shape.transform.localScale = Vector3.one * (r.Size * (0.7f + 0.5f * k));
                r.Shape.transform.rotation = Camera.transform.rotation;
            }
            hit = Toward(hit, 0f, 9f, dt);
            film.Hit = hit; film.Slip = Mathf.Max(0f, hit - 0.55f) * 0.9f;
            film.Focus = Toward(film.Focus, g.FocusBy >= 0 ? 1f : g.Slow > 0.1f ? 0.35f : 0f, 12f, dt);
        }

        /// <summary>Whether that hand or foot is what they strike or dodge with.</summary>
        static bool Acts(Fighter p, int limb)
        {
            if (p.Act == Act.Avoid || p.Act == Act.Dodge || p.Act == Act.Parry || p.Act == Act.Take) return true;
            if (p.Act != Act.Attack) return false;
            var l = p.Blow.Limb;
            return limb == 0 ? l == Limb.Lead || l == Limb.Elbow || l == Limb.Both : limb == 1 ? l == Limb.Rear || l == Limb.Both : l == (limb == 2 ? Limb.LeadFoot : Limb.RearFoot);
        }

        // ---------------------------------------------------------------- the camera

        void Look(Game g, bool ready, float dt)
        {
            Vector3 a = Men[Me].At, b = Men[1 - Me].At, mid = (a + b) * 0.5f;
            float apart = (b - a).magnitude, way = Mathf.Atan2(b.x - a.x, b.z - a.z), to, dist, h, l = 1.02f, wide, k, aside = 0f;
            Fighter take = g.P[0].Act == Act.Take ? g.P[0] : g.P[1].Act == Act.Take ? g.P[1] : null;
            if (g.Phase == Phase.Dress && ready && !NetSession.Watching) // whoever chooses, beside the list
            {
                mid = a; to = way + Mathf.PI + 0.42f + Mathf.Sin(clock * 0.35f) * 0.22f; dist = 3.75f; h = 1.15f; l = 0.9f; wide = 36f; k = 5f; aside = 0.25f;
            }
            else if (g.Phase == Phase.Dress) { to = way + Mathf.PI / 2f + Mathf.Sin(clock * 0.2f) * 0.25f; dist = 5.2f; h = 1.3f; wide = 38f; k = 3f; }
            else if (g.Phase == Phase.Over && g.Since > 1.2f && g.Winner >= 0)
            {
                mid = Men[g.Winner].At; to = g.P[g.Winner].Face + Mathf.PI + 0.35f + Mathf.Sin(clock * 0.3f) * 0.2f; dist = 4.4f; h = 1f; l = 0.8f; wide = 36f; k = 2.4f;
            }
            else if (take != null) { to = (take.I == Me ? way : way + Mathf.PI) + Mathf.PI / 2f + 0.35f - take.T * 0.22f; dist = 2.75f; h = take.Which > 0 ? 0.75f : 1f; l = 0.95f; wide = 42f; k = 6.5f; }
            else if (NetSession.Watching) { to = way + Mathf.PI / 2f + 0.25f + Mathf.Sin(clock * 0.21f) * 0.5f; dist = 3.35f + Mathf.Max(0f, apart - 1.6f) * 0.75f; h = 1.25f + Mathf.Sin(clock * 0.17f) * 0.35f; wide = 38f; k = 1.9f; }
            else { to = way + 0.72f; dist = 3.75f + Mathf.Max(0f, apart - 1f) * 0.62f; h = 1.66f; l = 0.9f; wide = 42f; k = 3.2f; mid = Vector3.Lerp(mid, a, 0.12f); }
            dist *= Mathf.Pow(Mathf.Max(1f, 1.25f / Camera.aspect), 0.72f);
            if (g.FocusBy >= 0) { dist *= 0.92f; wide -= 3f; l += 0.12f; }

            if (cut) { cut = false; angle = to; far = dist; high = h; low = l; open = wide; middle = mid; }
            angle += Game.Near(to - angle) * (1f - Mathf.Exp(-k * dt));
            far = Toward(far, dist, k, dt); high = Toward(high, h, k, dt); low = Toward(low, l, k, dt); open = Toward(open, wide, 5f, dt);
            middle = Vector3.Lerp(middle, mid, 1f - Mathf.Exp(-Mathf.Max(6f, k) * dt));

            shake = Mathf.Max(0f, shake - dt * 3.4f);
            float q = shake * shake * 0.085f;
            var from = new Vector3(middle.x - Mathf.Sin(angle) * far + q * Mathf.Sin(clock * 91f), high + q * Mathf.Sin(clock * 113f + 1f), middle.z - Mathf.Cos(angle) * far + q * Mathf.Cos(clock * 83f));
            var turn = Quaternion.LookRotation(new Vector3(middle.x, low, middle.z) - from);
            if (aside > 0f) turn = Quaternion.AngleAxis(-Mathf.Atan(aside * Mathf.Tan(open * Mathf.Deg2Rad / 2f) * Camera.aspect) * Turn, Vector3.up) * turn;
            if (Eye is (Vector3 eye, Vector3 there, float how)) { from = eye; turn = Quaternion.LookRotation(there - eye); open = how; }
            Camera.fieldOfView = open;
            Camera.transform.position = from;
            Camera.transform.rotation = turn * Quaternion.AngleAxis(q * 20f * Mathf.Sin(clock * 71f), Vector3.forward);
        }
    }
}
