using System.Collections.Generic;
using Foresight;
using Laser.Sim;
using UnityEngine;

namespace Laser
{
    /// <summary>
    /// What there is to see: a vector monitor from 1983. Everything is black, with glowing lines on its edges, and drawn anew for every
    /// picture (LaserPen). The way it glows is LaserTube's.
    /// </summary>
    public sealed class LaserView : IPicture<Match>
    {
        struct Beam { public Vector3 From, To; public int Who; public float Age; }
        struct Bit { public Vector3 At, Speed; public Color Ink; public float Age, Life; }
        struct Ring { public Vector3 At; public Color Ink; public float Age; }

        const float Round = 2f * Mathf.PI, Open = 64f;

        readonly LaserPen sky, floor, world, held, page;
        readonly LaserTube tube;
        readonly LaserHud hud;
        readonly List<Beam> beams = new List<Beam>();
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Ring> rings = new List<Ring>();
        readonly float[] lit = new float[Field.Solids.Length], tower = new float[2], kick = new float[2];
        readonly Vector3[] muzzle = new Vector3[2];
        readonly LaserPerson.Pose[] was = new LaserPerson.Pose[2], now = new LaserPerson.Pose[2];
        readonly Slip[] slip = new Slip[2];
        float clock, shake, hurt, off;

        public readonly Camera Camera;
        readonly PlayerView whose;
        /// <summary>Whose eyes these are.</summary>
        public int Me { get; private set; }
        /// <summary>Looks from here to there instead, for the menu's picture (Tools/LaserPress).</summary>
        public (Vector3 From, Vector3 To, float Open)? Eye;

        public LaserView(Transform parent)
        {
            Camera = Make.Cam(parent, "Laser camera", Color.black);
            Camera.nearClipPlane = 0.03f; Camera.farClipPlane = 900f;
            Camera.allowMSAA = false; // the lines are soft by themselves
            Camera.GetComponent<PostFx>().enabled = false;
            tube = Camera.gameObject.AddComponent<LaserTube>();
            whose = Camera.gameObject.AddComponent<PlayerView>();
            sky = new LaserPen(parent, "Sky"); floor = new LaserPen(parent, "Floor", fades: true); world = new LaserPen(parent, "Field"); held = new LaserPen(parent, "Phaser", held: true); page = new LaserPen(parent, "Page", flat: true);
            hud = new LaserHud(page);
            DrawSky(); DrawFloor();
        }

        public void Destroy() { foreach (var p in new[] { sky, floor, world, held, page }) p.Destroy(); }

        public void Reset(Match g)
        {
            beams.Clear(); bits.Clear(); rings.Clear();
            System.Array.Clear(lit, 0, lit.Length);
            for (int i = 0; i < 2; i++) { tower[i] = kick[i] = 0f; slip[i] = default; }
            shake = hurt = off = 0f;
            tube.Forget();
            hud.Reset();
            Before(g);
        }

        // ---------------------------------------------------------------- between two steps

        static LaserPerson.Pose Of(Player p) => new LaserPerson.Pose { At = p.At, Speed = p.Speed, Yaw = p.Yaw, Pitch = p.Pitch, Tall = p.Tall, Walked = p.Walked, Out = p.Out, Safe = p.Safe, Power = p.Power / (float)Rules.Shots, Ground = p.Ground };

        /// <summary>How it was a step ago.</summary>
        public void Before(Match g) { for (int i = 0; i < 2; i++) was[i] = Of(g.P[i]); }

        void IPicture<Match>.Mark(Match a, Match b, float t) { for (int i = 0; i < 2; i++) slip[i].Mark(Vector3.Lerp(a.P[i].At, b.P[i].At, t)); }
        void IPicture<Match>.Settle(Match a, Match b, float t) { for (int i = 0; i < 2; i++) slip[i].Settle(Vector3.Lerp(a.P[i].At, b.P[i].At, t), 4f); }
        void IPicture<Match>.Fade(float left) { for (int i = 0; i < 2; i++) slip[i].Fade(left); }

        // ---------------------------------------------------------------- what happens

        public void Happen(Match g, in Laser.Sim.Event e)
        {
            Color c = LaserPerson.Team[e.Who], other = LaserPerson.Team[1 - e.Who];
            switch (e.Kind)
            {
                case Ev.Shot:
                    var from = kick[e.Who] < 0f || (muzzle[e.Who] - g.P[e.Who].Eye).sqrMagnitude > 4f ? g.P[e.Who].Eye : muzzle[e.Who];
                    beams.Add(new Beam { From = from, To = e.At, Who = e.Who });
                    kick[e.Who] = 1f;
                    if (e.N != Match.Air) Burst(e.At, (from - e.At).normalized, c, e.N == Match.Body ? 26 : 9, e.N == Match.Body ? 5.5f : 3.2f);
                    if (e.N < lit.Length) lit[e.N] = 1f;
                    if (e.Who == Me) shake = Mathf.Max(shake, 0.12f);
                    break;
                case Ev.Tag:
                    rings.Add(new Ring { At = e.At, Ink = c });
                    if (e.Who != Me) { hurt = 1f; shake = 0.6f; }
                    break;
                case Ev.Chip:
                    rings.Add(new Ring { At = e.At, Ink = other });
                    tower[1 - e.Who] = 1f;
                    break;
                case Ev.Tower:
                    var at = Field.Tower(1 - e.Who);
                    for (float y = 0.5f; y < 4f; y += 0.7f) Burst(new Vector3(at.x, y, at.y), Vector3.zero, other, 16, 7f);
                    break;
            }
            hud.Happen(g, e, Me);
        }

        void Burst(Vector3 at, Vector3 off, Color c, int many, float fast)
        {
            for (int i = 0; i < many && bits.Count < 400; i++)
            {
                var d = Random.onUnitSphere * (fast * Random.Range(0.35f, 1.35f)) + Vector3.up;
                float into = Vector3.Dot(d, off);
                if (into < 0f) d -= 2f * into * off;
                bits.Add(new Bit { At = at, Speed = d, Ink = Random.value < 0.4f ? Color.white : c, Life = Random.Range(0.25f, 0.6f) });
            }
        }

        // ---------------------------------------------------------------- a picture

        /// <param name="blend">How far from the last step to this one.</param>
        /// <param name="ready">It is about to begin, or has: through their own eyes. Until then the camera goes round the field.</param>
        public void Draw(Match g, Hands hands, float blend, bool ready, float dt)
        {
            Me = whose.Player = GameManager.LocalPlayer;
            clock += dt;
            shake = Mathf.Max(0f, shake - dt * 2.2f); hurt = Mathf.Max(0f, hurt - dt * 1.6f);
            for (int i = 0; i < 2; i++)
            {
                kick[i] = Mathf.Max(0f, kick[i] - dt * 8f); tower[i] = Mathf.Max(0f, tower[i] - dt * 3f);
                var a = was[i]; var b = Of(g.P[i]);
                b.At = Vector3.Lerp(a.At, b.At, blend) + slip[i].By;
                b.Walked = Mathf.Lerp(a.Walked, b.Walked, blend); b.Tall = Mathf.Lerp(a.Tall, b.Tall, blend);
                b.Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, blend); b.Pitch = Mathf.Lerp(a.Pitch, b.Pitch, blend);
                b.Kick = kick[i];
                now[i] = b;
            }
            for (int i = 0; i < lit.Length; i++) lit[i] = Mathf.Max(0f, lit[i] - dt * 4f);

            ref var me = ref now[Me];
            float go = me.Ground ? Mathf.Min(1f, new Vector2(me.Speed.x, me.Speed.z).magnitude / 6f) : 0f, step = me.Walked / Rules.Stride * Mathf.PI;
            float yaw = me.Yaw, pitch = me.Pitch;
            if (ready)
            {
                if (hands != null && !g.Over) { yaw = hands.Yaw; pitch = hands.Pitch; }
                float loose = shake * shake * 2.9f;
                Camera.fieldOfView = Open;
                Camera.transform.position = me.At + Vector3.up * (me.Tall - 0.14f + Mathf.Abs(Mathf.Sin(step)) * 0.045f * go);
                Camera.transform.rotation = Quaternion.Euler(-pitch + Random.Range(-0.5f, 0.5f) * loose, yaw + Random.Range(-0.5f, 0.5f) * loose, 0f);
            }
            else
            {
                float a = clock * 0.09f + 0.5f;
                var at = new Vector3(Mathf.Sin(a) * 21f, 5.2f, -Mathf.Cos(a) * 23f);
                Camera.fieldOfView = 54f;
                Camera.transform.position = at;
                Camera.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 1.6f, 0f) - at);
                if (Eye is (Vector3 from, Vector3 to, float wide)) { Camera.fieldOfView = wide; Camera.transform.position = from; Camera.transform.rotation = Quaternion.LookRotation(to - from); }
            }

            world.Clear();
            DrawField(g, ready);
            for (int i = 0; i < 2; i++) if (!ready || i != Me) muzzle[i] = LaserPerson.Draw(world, now[i], i, clock, (now[i].At - Camera.transform.position).magnitude);
            held.Show(ready);
            if (ready) DrawHeld(me, go, step);
            DrawSparks(dt);
            world.Done();

            float w = Mathf.Max(1, Camera.pixelWidth), h = Mathf.Max(1, Camera.pixelHeight), high = Mathf.Max(1080f, 1180f * h / w), broad = high * w / h;
            page.Clear();
            if (ready) hud.Draw(g, Me, yaw, clock, broad, high, dt);
            page.Page(broad, high);
            page.Done();

            off = Mathf.MoveTowards(off, ready && me.Out > 0f ? 1f : 0f, dt * 12f);
            tube.Off = off; tube.Hurt = ready ? hurt : 0f;
        }

        static Color Ink(Solid s)
        {
            if (s.Tower >= 0) return LaserPerson.Team[s.Tower];
            switch (s.Ink)
            {
                case Laser.Sim.Ink.Green: return LaserPerson.Green;
                case Laser.Sim.Ink.Yellow: return LaserPerson.Yellow;
                case Laser.Sim.Ink.Orange: return LaserPerson.Orange;
                case Laser.Sim.Ink.Magenta: return LaserPerson.Magenta;
                case Laser.Sim.Ink.Cyan: return LaserPerson.Cyan;
                default: return LaserPerson.Team[1];
            }
        }

        void DrawField(Match g, bool ready)
        {
            for (int n = 0; n < Field.Solids.Length; n++)
            {
                var s = Field.Solids[n];
                var c = Ink(s);
                float much = 0.95f;
                if (s.Tower >= 0) much = g.Down[s.Tower] > 0f ? 0.14f + 0.08f * Random.value : 0.95f + tower[s.Tower] * 2.2f;
                much += lit[n] * 1.3f;
                foreach (var f in s.Faces) world.Face(f, 0, f.Length, c, 0.010f + lit[n] * 0.03f);
                foreach (var (a, b) in s.Edges) world.Line(a, b, c, much, 1.5f);
            }
            for (int i = 0; i < 2; i++)
            {
                var at = Field.Tower(i);
                var c = LaserPerson.Team[i];
                Vector3 On(float angle, float r, float y) => new Vector3(at.x + Mathf.Cos(angle) * r, y, at.y + Mathf.Sin(angle) * r);
                // Where you get power, and from where you can hurt theirs
                if (i == Me || !ready)
                {
                    float much = ready && g.P[Me].Power < 3 ? 0.77f + 0.42f * Mathf.Sin(clock * 7f) : 0.7f;
                    for (int k = 0; k < 40; k++) world.Line(On(k / 40f * Round, Rules.Ring, 0.02f), On((k + 1) / 40f * Round, Rules.Ring, 0.02f), c, much, 1.3f);
                }
                else for (int k = 0; k < 72; k += 2)
                {
                    Vector3 a = On(k / 72f * Round, Rules.Reach, 0.02f), b = On((k + 1) / 72f * Round, Rules.Reach, 0.02f);
                    if (Mathf.Abs(a.x) < Rules.HalfWide && Mathf.Abs(b.x) < Rules.HalfWide && Mathf.Abs(a.z) < Rules.HalfLong) world.Line(a, b, c, 0.75f, 1.3f);
                }
                if (g.Down[i] > 0f) continue;
                for (int k = 0; k < g.Hits[i]; k++) { float a = clock * 0.9f + k / (float)Rules.Hits * Round; world.Line(On(a, 0.62f, 2.08f), On(a, 0.62f, 2.52f), Color.white, 1.1f, 1.8f); }
            }
        }

        void DrawHeld(in LaserPerson.Pose p, float go, float step)
        {
            bool out_ = p.Out > 0f;
            float down = off * 0.16f;
            var eye = new Place { At = Camera.transform.position, X = Camera.transform.right, Y = Camera.transform.up, Z = -Camera.transform.forward };
            var gun = Place.In(new Vector3(0.20f + Mathf.Cos(step) * 0.008f * go, -0.205f + Mathf.Abs(Mathf.Sin(step)) * 0.012f * go - down, -0.40f + p.Kick * 0.05f), 0.045f, 0.035f + p.Kick * 0.07f - off * 0.4f);
            held.Clear();
            held.To = eye.Of(gun).Sized(0.92f);
            held.Wide = 1.7f; held.Much = out_ ? 0.3f : 0.95f;
            LaserPerson.Phaser(held, LaserPerson.Cyan, Color.white, out_ ? 0f : p.Power, 0f);
            muzzle[Me] = held.To.Of(LaserPerson.Muzzle);
            held.Done();
        }

        void DrawSparks(float dt)
        {
            for (int i = beams.Count - 1; i >= 0; i--)
            {
                var b = beams[i];
                float k = 1f - b.Age / 0.2f;
                world.Line(b.From, b.To, LaserPerson.Team[b.Who], 1.7f * k, 2.4f + 1.6f * k);
                world.Line(b.From, b.To, Color.white, 0.9f * k * k, 1.3f);
                b.Age += dt;
                if (b.Age < 0.2f) beams[i] = b; else beams.RemoveAt(i);
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                b.Speed.y -= 9f * dt; b.At += b.Speed * dt; b.Age += dt;
                if (b.At.y < 0.02f) { b.At.y = 0.02f; b.Speed.y *= -0.5f; }
                if (b.Age >= b.Life) { bits.RemoveAt(i); continue; }
                bits[i] = b;
                world.Line(b.At, b.At - b.Speed * 0.03f, b.Ink, 1.6f * (1f - b.Age / b.Life), 1.5f);
            }
            Vector3 right = Camera.transform.right, up = Camera.transform.up;
            for (int i = rings.Count - 1; i >= 0; i--)
            {
                var r = rings[i];
                float k = r.Age / 0.45f, wide = 0.15f + k * 1.1f;
                for (int n = 0; n < 16; n++)
                {
                    var d = right * Mathf.Cos(n / 16f * Round) + up * Mathf.Sin(n / 16f * Round);
                    bool odd = (n & 1) == 1;
                    world.Line(r.At + d * (wide * 0.55f), r.At + d * (wide * (odd ? 1.25f : 0.9f)), odd ? Color.white : r.Ink, 2f * (1f - k), 1.7f);
                }
                r.Age += dt;
                if (r.Age < 0.45f) rings[i] = r; else rings.RemoveAt(i);
            }
        }

        // ---------------------------------------------------------------- what never changes

        static readonly Color ground = new Color(0.13f, 0.33f, 1f);

        void DrawSky()
        {
            const float Far = 600f;
            var dice = new System.Random(5);
            float Any() => (float)dice.NextDouble();
            Vector3 On(float round, float up) => new Vector3(Mathf.Cos(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(round) * Mathf.Cos(up)) * Far;
            for (int i = 0; i < 260; i++) { var p = On(Any() * Round, 0.12f + Any() * 1.2f); sky.Line(p, p + Vector3.right * 0.01f, new Color(0.6f, 0.72f, 1f), 0.3f + Any() * 0.9f, 1f + Any() * 0.6f); }
            // Hills all the way round
            var hills = new List<Vector2>();
            for (float a = 0f; a < 6.2f; a += 0.06f + Any() * 0.1f) hills.Add(new Vector2(a, 8f + Any() * 46f));
            Vector3 Hill(float a, float high) => new Vector3(Mathf.Cos(a) * Far, high, Mathf.Sin(a) * Far);
            for (int i = 0; i < hills.Count; i++)
            {
                Vector2 p = hills[i], q = hills[(i + 1) % hills.Count];
                sky.Line(Hill(p.x, p.y), Hill(q.x, q.y), ground, 0.8f);
                if (i % 3 == 0) sky.Line(Hill(p.x, p.y), Hill(p.x + 0.03f, 0f), ground, 0.35f);
            }
            for (int i = 0; i < 64; i++) sky.Line(Hill(i / 64f * Round, 0f), Hill((i + 1) / 64f * Round, 0f), ground, 0.7f);
            // The moon, one for each side, so that both see it when they start
            for (int side = 0; side < 2; side++)
                foreach (var (x, y, r, n) in new[] { (0f, 0f, 0.095f, 28), (-0.03f, 0.024f, 0.023f, 8), (0.036f, -0.02f, 0.032f, 8), (-0.02f, -0.052f, 0.013f, 7) })
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 At(int k) => On((side == 0 ? 1.18f : 1.18f + Mathf.PI) - x - Mathf.Cos(k / (float)n * Round) * r * 1.05f, 0.34f + y + Mathf.Sin(k / (float)n * Round) * r);
                        sky.Line(At(i), At(i + 1), new Color(0.8f, 0.86f, 1f), 0.75f);
                    }
            sky.Done();
        }

        void DrawFloor()
        {
            for (int i = -36; i <= 36; i++)
                for (int j = -6; j < 6; j++)
                {
                    float x = i * 2f - 1f, z = j * 12f;
                    floor.Line(new Vector3(x, 0f, z), new Vector3(x, 0f, z + 12f), ground, 0.62f, 1.1f);
                    floor.Line(new Vector3(z, 0f, x), new Vector3(z + 12f, 0f, x), ground, 0.62f, 1.1f);
                }
            var fence = new Color(0.3f, 0.5f, 1f);
            const float X = Rules.HalfWide, Z = Rules.HalfLong;
            void Post(float x, float z) => floor.Line(new Vector3(x, 0f, z), new Vector3(x, 1.15f, z), fence, 1.1f, 1.3f);
            for (int i = 0; i <= 10; i++) { Post(-X + i * X / 5f, -Z); Post(-X + i * X / 5f, Z); }
            for (int i = 1; i < 12; i++) { Post(-X, -Z + i * Z / 6f); Post(X, -Z + i * Z / 6f); }
            var ends = new[] { new Vector3(-X, 0f, -Z), new Vector3(X, 0f, -Z), new Vector3(X, 0f, Z), new Vector3(-X, 0f, Z) };
            foreach (float y in new[] { 0.6f, 1.15f })
                for (int k = 0; k < 4; k++)
                    for (int i = 0; i < 6; i++) floor.Line(Vector3.Lerp(ends[k], ends[(k + 1) % 4], i / 6f) + Vector3.up * y, Vector3.Lerp(ends[k], ends[(k + 1) % 4], (i + 1) / 6f) + Vector3.up * y, fence, 1.1f, 1.3f);
            floor.Done();
        }
    }
}
