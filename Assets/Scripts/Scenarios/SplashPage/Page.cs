using System.Collections.Generic;
using Foresight;
using Splash.Sim;
using UnityEngine;

namespace Splash
{
    /// <summary>
    /// What is seen of the fight: which drawing each of them is in, what every move leaves in the air, and the camera. It reads all of it
    /// from the game and from what happened in it, so it doesn't matter whether that is the real one or the joiner's own.
    /// Drawings change on every second frame, as in a cartoon; where they stand and the camera move with every one.
    /// </summary>
    public sealed partial class Page : IPicture<Game>
    {
        public const float H = 720f;
        /// <summary>The page is this wide: as much as fits next to 720.</summary>
        public float W { get; private set; } = 1280f;

        const float Beat = Rules.Frame;
        /// <summary>Two flashes are never closer together than this many frames.</summary>
        const int Calm = 26;

        sealed class Actor
        {
            public readonly Pose Now = new Pose(), From = new Pose();
            public Pose To = Pose.Idle[0][0], Hurt = Pose.Head;
            public float Since, For = 1f;
            /// <summary>Where they are drawn, and how fast that changes.</summary>
            public Vector2 At, Was, Speed;
            public float Walked;
            /// <summary>Health that has just been lost.</summary>
            public float Lag = 1f;
            public int Combo; public float ComboHurt; public int ComboAge = 999;
            public int Short = 999;
            public bool Ran, Charged;
            /// <summary>How far they have turned over, in degrees.</summary>
            public float Over;
            public Slip Slip;
            public Vector2[][] Tail, Pull;
        }

        enum On { Floor, Back, Mid, Front, Top }
        delegate void Draws(Sheet g, float p, float age);
        sealed class Mark { public float Born, Life; public On On; public Draws Draw; }

        readonly Actor[] who = { new Actor(), new Actor() };
        readonly List<Mark> marks = new List<Mark>();
        readonly Figure figure = new Figure();
        readonly Vector2[] was = new Vector2[2];
        public readonly Sheet Sheet = new Sheet(60f, 50f, 9000);

        float acc, clock; // steps, but for those in which everything holds still
        int ticks, seed = 1, flash, calm, front;
        bool held;
        float shake;
        Vector2 spot, cam = new Vector2(0f, -250f), camWas = new Vector2(0f, -250f);
        float zoom = 1f, zoomWas = 1f, roll, rollWas;
        int cut, over;

        /// <summary>Where the camera is, for the layers behind the page. Nothing is seen of them while it flashes.</summary>
        public Vector2 Cam { get; private set; }
        public float Zoom { get; private set; } = 1f;
        public float Roll { get; private set; }
        public Vector2 Shaken { get; private set; }
        public bool Flashing { get; private set; }

        /// <summary>For the sounds: how loud it is on this side of the page, from -1 to 1.</summary>
        public float Side(float x) => Mathf.Clamp((x - Cam.x) * Zoom / (W / 2f), -1f, 1f);

        public void Reset(Game g)
        {
            marks.Clear();
            flash = calm = cut = over = 0; shake = 0f; acc = 0f;
            for (int i = 0; i < 2; i++)
            {
                var a = who[i];
                a.To = Pose.Idle[i][0]; a.Now.Take(a.To); a.From.Take(a.To); a.Since = clock; a.For = 1f;
                a.At = a.Was = was[i] = Spot(g.P[i]); a.Speed = Vector2.zero; a.Lag = g.P[i].Hp / Rules.Health; a.ComboAge = a.Short = 999; a.Tail = null; a.Slip = default; a.Ran = a.Charged = false;
            }
            cam = camWas = new Vector2((who[0].At.x + who[1].At.x) / 2f, -250f); zoom = zoomWas = 1f; roll = rollWas = 0f;
        }

        static Vector2 Spot(Fighter p) => new Vector2(p.X, p.Y);

        /// <summary>How it stood a step before what is drawn next.</summary>
        public void Before(Game g) { for (int i = 0; i < 2; i++) was[i] = Spot(g.P[i]); }

        Vector2 Where(Vector2 before, Vector2 now, float blend) => (now - before).sqrMagnitude > 110f * 110f ? now : Vector2.Lerp(before, now, blend);

        // ---- the joiner's copy may be put right by the host's word: that shouldn't jump
        void IPicture<Game>.Mark(Game before, Game now, float blend) { for (int i = 0; i < 2; i++) who[i].Slip.Mark(Where(Spot(before.P[i]), Spot(now.P[i]), blend)); }
        void IPicture<Game>.Settle(Game before, Game now, float blend) { for (int i = 0; i < 2; i++) who[i].Slip.Settle(Where(Spot(before.P[i]), Spot(now.P[i]), blend), 150f); }
        void IPicture<Game>.Fade(float left) { for (int i = 0; i < 2; i++) who[i].Slip.Fade(left); }

        // ---------------------------------------------------------------- a frame

        /// <summary>Moves on by that much time, and draws it. blend: how far between the step before and this one.</summary>
        public void Draw(Game g, float blend, float dt, float aspect)
        {
            W = Mathf.Max(960f, H * aspect);
            for (int i = 0; i < 2; i++) who[i].At = Where(was[i], Spot(g.P[i]), blend) + (Vector2)who[i].Slip.By;
            acc = Mathf.Min(acc + dt / Beat, 6f);
            while (acc >= 0.999f) { acc -= 1f; Go(g); }
            float u = Mathf.Clamp01(acc);
            Cam = Vector2.Lerp(camWas, cam, u); Zoom = Mathf.Lerp(zoomWas, zoom, u); Roll = Mathf.Lerp(rollWas, roll, u);
            Paint(g, aspect);
        }

        /// <summary>One sixtieth of a second.</summary>
        void Go(Game g)
        {
            ticks++;
            held = g.Stop > 0 || g.Cut > 0;
            if (flash > 0) flash--;
            if (calm > 0) calm--;
            if (g.Cut > 0) cut = g.Cut; else cut = 0;
            if (!held) { clock++; shake *= 0.84f; } else shake *= 0.9f;
            if (shake < 0.4f) shake = 0f;
            if (g.Over) over++; else over = 0;
            for (int i = 0; i < 2; i++)
            {
                Actor a = who[i]; Fighter p = g.P[i];
                if (!held)
                {
                    a.Speed = Vector2.Lerp(a.Speed, a.At - a.Was, 0.5f);
                    a.Walked += (a.At.x - a.Was.x) * p.Face;
                    if (a.Speed.sqrMagnitude > 90f * 90f) a.Speed = Vector2.zero;
                    a.Was = a.At;
                }
                Choose(g, i);
                float since = Mathf.Floor((clock - a.Since) / 2f) * 2f, u = Mathf.Clamp01((since + 1f) / a.For);
                a.Now.Mix(a.From, a.To, 1f - (1f - u) * (1f - u));
                float hp = p.Hp / Rules.Health;
                a.Lag = p.Helpless && a.Lag > hp ? a.Lag : Mathf.Max(hp, a.Lag - 0.007f);
                if (p.Combo > 0) { a.Combo = p.Combo; a.ComboHurt = p.ComboHurt; a.ComboAge = 0; } else a.ComboAge++;
                a.Short++;
                if (!held) Sway(i, p.Face);
            }
            for (int i = marks.Count - 1; i >= 0; i--) if (clock - marks[i].Born >= marks[i].Life) marks.RemoveAt(i);
            Aim(g);
        }

        // ---------------------------------------------------------------- the camera

        void Aim(Game g)
        {
            camWas = cam; zoomWas = zoom; rollWas = roll;
            Vector2 a = who[0].At, b = who[1].At;
            // Whoever lies there takes up room behind them
            if (g.P[0].Act == Act.Down) a.x -= g.P[0].Face * 240f;
            if (g.P[1].Act == Act.Down) b.x -= g.P[1].Face * 240f;
            float gap = Mathf.Abs(a.x - b.x), z = 0f, r = 0f, x = 0f, y = 0f;
            bool busy = false;
            for (int i = 0; i < 2; i++)
            {
                var p = g.P[i];
                if (p.Act != Act.Attack || p.Touch == 0 && gap > 520f && p.Move != Move.Splash) continue;
                busy = true;
                switch (p.Move)
                {
                    case Move.Hail: if (p.Part == 0) { z = 0.26f; r = 2f; x = 30f; y = -20f; } else if (p.Part == 2) { z = 0.34f; y = -20f; } break;
                    case Move.Crescent: if (p.F < Rules.CrescentAt) { z = 0.16f; r = -2f; } else if (p.F < 26) { z = 0.34f; r = -5f; y = 14f; } break;
                    case Move.Riser: if (p.Part == 0 && p.F < Rules.RiserAt) { z = 0.24f; r = 3f; y = 40f; } else if (p.Part == 0) { z = 0.14f; r = 6f; y = -95f; } break;
                    case Move.Vanish: if (p.F < Rules.VanishBack && p.Part == 0) { z = 0.14f; r = 3f; } else if (p.Part == 0) { z = 0.06f; r = -4f; x = 40f; y = -6f; } break;
                    case Move.Splash: if (p.F < Rules.SplashAt) { z = 0.3f; y = -10f; } else if (p.F < 44) { z = 0.06f; r = -4f; x = 90f; y = -10f; } break;
                    case Move.Drop: z = 0.1f; r = -2f; break;
                }
                x *= p.Face; r *= p.Face;
            }
            if (g.Over && over > 20) { z = 0.16f; busy = true; }
            float k = busy ? 0.2f : 0.08f, fits = W / (gap + 340f), size = Mathf.Min(Mathf.Clamp(900f / (gap + 560f), 0.74f, 1f) * (1f + z), Mathf.Max(0.74f, fits));
            // Nobody leaves the page at the top either, however high they are thrown, and whoever stays on the ground keeps their feet on it
            float top = Mathf.Min(Top(g.P[0], a.y), Top(g.P[1], b.y)), low = Mathf.Max(a.y, b.y);
            size = Mathf.Min(size, Mathf.Max(0.6f, (H - 110f) / (low - top)));
            zoom = Mathf.Lerp(zoom, size, k);
            bool lies = g.P[0].Act == Act.Down || g.P[1].Act == Act.Down;
            float mid = (a.x + b.x) / 2f, edge = Mathf.Max(0f, Rules.Wall + (lies ? 330f : 230f) - W / 2f / zoom);
            if (g.Over && over > 20 && g.Winner >= 0) mid = Mathf.Lerp(mid, who[g.Winner].At.x, 0.15f);
            cam.x = Mathf.Lerp(cam.x, Mathf.Clamp(mid + x, -edge, edge), k);
            float high = -250f + y;
            if (a.y < -60f || b.y < -60f) high = Mathf.Max(Mathf.Min(high, top + (H / 2f - 40f) / zoom), low - (H / 2f - 60f) / zoom);
            cam.y = Mathf.Lerp(cam.y, high, Mathf.Max(k, 0.14f));
            roll = Mathf.Lerp(roll, r, k);
        }

        /// <summary>How far up somebody goes whose feet are there: less when they are thrown about, more with a fist over their head.</summary>
        static float Top(Fighter p, float y) => y - (p.Act == Act.Air || p.Act == Act.Down ? 320f : p.Act == Act.Attack && (p.Move == Move.Riser || p.Move == Move.Vanish) ? 560f : 440f);

        /// <summary>From where the fighters are to where that is on the page. k: how much of the camera a layer goes along with.</summary>
        public void View(float k, out Vector2 at, out float size, out float turn)
        {
            size = 1f + (Zoom - 1f) * k;
            turn = Roll * k;
            float c = Mathf.Cos(turn * Mathf.Deg2Rad), s = Mathf.Sin(turn * Mathf.Deg2Rad), x = -Cam.x * k * size, y = (-Cam.y + 2f) * k * size;
            at = new Vector2(W / 2f + Shaken.x * k + x * c - y * s, H / 2f + Shaken.y * k + x * s + y * c);
        }

        // ---------------------------------------------------------------- which drawing

        void Choose(Game g, int i)
        {
            Actor a = who[i]; Fighter p = g.P[i];
            float speed = p.VX * p.Face;
            bool ran = p.RunFor > 0 && p.RunBy > 14f;
            Pose to = a.To; float takes = 4f;
            void Be(Pose pose, float b) { to = pose; takes = b; }
            void Stand(float b) => Be(Pose.Idle[i][(int)((clock + i * 12f) / 34f) & 1], a.To == Pose.Idle[i][0] || a.To == Pose.Idle[i][1] ? 28f : b);
            a.Over = p.Act == Act.Recover ? -360f * Mathf.SmoothStep(0f, 1f, (p.F / 2 * 2 + 1f) / (Rules.RecoverFor - 2f)) : 0f;
            switch (p.Act)
            {
                case Act.Free:
                    if (g.Over && over > 30 && g.Winner == i) Be(over < 66 ? Pose.Proud : Pose.Won, over < 66 ? 9f : 7f);
                    else if (Mathf.Abs(speed) > 1.3f) { int n = Mathf.FloorToInt(a.Walked / 58f) & 3; Be(n == 0 ? Pose.Step1 : n == 1 ? Pose.Step2 : n == 2 ? Pose.Step3 : Pose.Step4, 7f); }
                    else Stand(7f);
                    break;
                case Act.Dash: Be(Pose.Dash, 1f); break;
                case Act.Back: Be(Pose.HopBack, 2f); break;
                case Act.Jump: if (p.VY < 4f) Be(Pose.Jump, 3f); else Be(Pose.Fall, 7f); break;
                case Act.Guard: if (p.Stun > 0) Be(Pose.GuardHit, 1f); else Be(Pose.Guard, 2f); break;
                case Act.Hurt: if (p.Stun > 7) Be(a.Hurt, 1f); else Stand(8f); break;
                case Act.Air: Be(a.Hurt == Pose.Fly ? Pose.Fly : Pose.Air, 1f); break;
                case Act.Recover: if (p.F < 11) Be(Pose.Tuck, 3f); else Be(Pose.Fall, 5f); break;
                case Act.Down: Be(Pose.Down, 2f); break;
                case Act.Rise: Be(Pose.Land, 7f); break;
                case Act.Broken: Be(((int)clock / 17 & 1) == 0 ? Pose.Dizzy1 : Pose.Dizzy2, 14f); break;
                case Act.Attack:
                    switch (p.Move)
                    {
                        case Move.Hail:
                            if (p.Part == 0 && p.F < Rules.HailFirst) { if (ran && p.F < 5) Be(Pose.Dash, 1f); else Be(Pose.JabWind, 2f); }
                            else if (p.Part == 0) Be(((p.F - Rules.HailFirst) / Rules.HailEvery & 1) == 0 ? Pose.JabN : Pose.JabF, 1f);
                            else if (p.Part == 1) { if (p.F < 5) Be(Pose.JabWind, 4f); else Stand(8f); }
                            else if (p.F < Rules.HailLast) Be(Pose.JabWind, 3f);
                            else if (p.F < Rules.HailLast + 11) Be(Pose.JabN, 1f);
                            else Stand(7f);
                            break;
                        case Move.Crescent:
                            if (ran && p.F < 5) Be(Pose.Dash, 1f);
                            else if (p.F < Rules.CrescentAt) Be(Pose.KickWind, 2f);
                            else if (p.F < Rules.CrescentAt + 9) Be(Pose.Kick, 1f);
                            else if (p.F < Rules.CrescentEnd - 8) Be(Pose.KickEnd, 3f);
                            else Stand(7f);
                            break;
                        case Move.Riser:
                            if (p.Part == 1) { if (p.F < 9) Be(Pose.Land, 2f); else Stand(9f); }
                            else if (ran && p.F < 4) Be(Pose.Dash, 1f);
                            else if (p.F < Rules.RiserAt) Be(Pose.UpWind, 2f);
                            else if (p.VY < 1f) Be(Pose.Up, 1f);
                            else Be(Pose.Fall, 6f);
                            break;
                        case Move.Vanish:
                            if (p.Part == 1) { if (p.F < 8) Be(Pose.Land, 2f); else Stand(9f); }
                            else if (p.F < Rules.VanishBack) Stand(2f);
                            else if (p.F < Rules.VanishAt) Be(Pose.AxeWind, 1f);
                            else if (p.F < Rules.VanishAt + 12) Be(Pose.Axe, 1f);
                            else Be(Pose.Fall, 5f);
                            break;
                        case Move.Splash:
                            if (p.F < Rules.SplashAt) Be(Pose.Charge, 3f);
                            else if (p.F < 46) Be(Pose.BigPunch, 1f);
                            else Be(Pose.Proud, 9f);
                            break;
                        case Move.Drop:
                            if (p.Part == 1) { if (p.F < 8) Be(Pose.Land, 2f); else Stand(8f); }
                            else if (p.F < Rules.DropAt) Be(Pose.AxeWind, 3f);
                            else Be(Pose.Axe, 1f);
                            break;
                    }
                    break;
            }
            if (to != a.To) { a.From.Take(a.Now); a.To = to; a.Since = clock; a.For = Mathf.Max(1f, takes); }

            // Wherever they run to, and when they gather everything they have
            if (ran != a.Ran) { a.Ran = ran; if (ran) Streak(a.At, p.RunBy * p.RunFor, p.Face); }
            bool charged = p.Act == Act.Attack && p.Move == Move.Splash && p.F < Rules.SplashAt;
            if (charged != a.Charged) { a.Charged = charged; if (charged) Gather(i); }
        }
        

        // ---------------------------------------------------------------- scarf and sash

        static readonly Build[] build = Build.Of;

        void Sway(int i, int face)
        {
            var a = who[i]; var o = build[i]; bool big = o.Big;
            var j = Bones.Of(a.Now, o);
            Vector2 at = big ? j.F1 * -30f : j.Chest - j.F2 * 20f, root = new Vector2(a.At.x + at.x * face, a.At.y - j.Low + at.y);
            int n = big ? 6 : 9; float l = big ? 19f : 25f;
            if (a.Tail == null || Mathf.Abs(a.Tail[0][0].x - root.x) > 260f)
            {
                a.Tail = new Vector2[2][]; a.Pull = new Vector2[2][];
                for (int k = 0; k < 2; k++)
                {
                    a.Tail[k] = new Vector2[n - k * 2]; a.Pull[k] = new Vector2[n - k * 2];
                    for (int m = 0; m < n - k * 2; m++) a.Tail[k][m] = root + new Vector2(-face * m * l, m * 6f * (k + 1));
                }
            }
            float floor = Mathf.Max(-6f, a.At.y - 6f) * 0f - 6f;
            for (int k = 0; k < 2; k++)
            {
                Vector2[] t = a.Tail[k], v = a.Pull[k];
                t[0] = root + new Vector2(0f, k * 7f);
                for (int m = 1; m < t.Length; m++)
                {
                    v[m].x = v[m].x * 0.8f - face * (big ? 0.5f : 1.3f) + Mathf.Sin(clock * 0.11f + m * 0.8f + k * 2f) * 0.5f;
                    v[m].y = v[m].y * 0.8f + (big ? 1.4f : 0.5f) + Mathf.Cos(clock * 0.13f + m * 0.9f + k) * 0.9f;
                    Vector2 from = t[m], p = from + v[m], d = p - t[m - 1];
                    p = t[m - 1] + d / Mathf.Max(0.01f, d.magnitude) * l;
                    p.y = Mathf.Min(floor, p.y);
                    t[m] = p;
                    v[m] = new Vector2(Mathf.Clamp(p.x - from.x, -30f, 30f), Mathf.Clamp(p.y - from.y, -30f, 30f)) * 0.8f;
                }
            }
        }

        // ---------------------------------------------------------------- what moves leave behind

        void Add(float life, On on, Draws draw) => marks.Add(new Mark { Born = clock, Life = life, On = on, Draw = draw });
        void Arc(int i, Path f, float w, float life, Brush o) { int s = ++seed; Add(life, On.Front, (g, p, age) => Marks.Smear(g, f, w, Look.Heat[i], p, s, o, Ink)); }
        void Dust(float x, float w, float life = 26f, float way = 0f) { int s = ++seed; Add(life, On.Back, (g, p, age) => Marks.Puffs(g, Ink, x, 0f, w, p, s, way)); }
        void Rock(float x, float power, int n) { int s = ++seed; Add(60f, On.Back, (g, p, age) => Marks.Rocks(g, Ink, x, 0f, power, age, s, n)); }
        void Word(string text, float x, float y, float size, float turn, Fill c, float life, On on = On.Back, float across = 0.86f, float down = 0.1f)
        {
            // As far in as it takes to be read
            float half = text.Length * size * across * 0.5f + size * 0.2f, near = Mathf.Max(1.2f, Zoom), wide = W / 2f / near - half - 20f, high = Cam.y - H / 2f / near + size * 0.75f + (text.Length * down * 0.5f) * size + 20f;
            if (wide > 0f) x = Mathf.Clamp(x, Cam.x - wide, Cam.x + wide);
            y = Mathf.Max(y, high);
            int s = ++seed; Add(life, on, (g, p, age) => Marks.Letters(g, text, x, y, size, turn, c, Ink, p, s, across, down));
        }
        void Flash(int frames) { if (calm > 0) return; flash = frames; calm = Calm; }

        static readonly Color32[] stripes = { Look.White, Look.K, Look.White, Look.K };

        void Streak(Vector2 at, float by, int way)
        {
            if (Mathf.Abs(by) < 70f) return;
            int s = ++seed; var f = Path.Line(at + new Vector2(-60f * way, -170f), at + new Vector2(by * way - 60f * way, -170f));
            Add(14f, On.Back, (g, p, age) => Marks.Smear(g, f, 170f, stripes, p, s, new Brush { Hairs = 30, Lines = 10, Lead = 1.9f, Even = true }, Ink));
            if (at.y > -10f) Dust(at.x, 70f, 24f, -way);
        }

        void Gather(int i)
        {
            float x = who[i].At.x, y = who[i].At.y, d = who[1 - i].At.x > x ? 1f : -1f;
            Dust(x, 120f, 30f);
            for (int k = 0; k < 7; k++)
            {
                int s = ++seed; float a = x + (k - 3) * 44f, b = x + (k - 3) * 62f, up = 300f + k % 3 * 110f; var f = Path.Line(new Vector2(a, y + 10f), new Vector2(b, y - up), (k - 3) * 12f);
                Add(22f + k * 6f, On.Back, (g, p, age) => Marks.Smear(g, f, 58f, Look.Heat[i], age % 14f / 14f, s + (int)(age / 14f), new Brush { Hairs = 12, Lines = 4, Lead = 1.9f }, Ink));
            }
            Word("ゴゴゴ", x - 70f * d, y - 470f, 104f, 12f, Look.K, 60f, On.Back, 0.9f, 0.3f);
        }

        /// <summary>The drawing they were in, falling apart into dots.</summary>
        void Ghost(int i, float x, float y, int face)
        {
            var pose = new Pose(); pose.Take(who[i].Now);
            int s = ++seed;
            Add(26f, On.Back, (g, p, age) =>
            {
                g.Save(); g.Move(x, 0f); g.Size(1f + p * 0.5f, 1f); g.Left = 1f - p * p;
                figure.Draw(g, p < 0.2f ? look : Look.Shadow, i, pose, 0f, y, face, Vector2.zero);
                g.Restore(); g.Left = 1f;
                var R = new Dice(s);
                for (int k = 0; k < 16; k++)
                {
                    float at = y - 30f - k * 24f, l = (90f + R.Next() * 260f) * p * 1.6f, h = (3f + R.Next() * 10f) * (1f - p), off = R.Off() * 240f * p;
                    g.Quad(new Vector2(x + off - l, at), new Vector2(x + off, at - h), new Vector2(x + off + l, at), new Vector2(x + off, at + h), k % 3 == 0 ? (Fill)Look.White : Ink);
                }
            });
        }

        void Boom(int by, float x, float y, float r, float flat, float life = 20f)
        {
            int s = ++seed;
            Add(life, On.Mid, (g, p, age) => Marks.Burst(g, x, y, r, Look.Heat[by], Ink, p, s));
            if (r > 60f) Add(24f, On.Back, (g, p, age) => Marks.Ring(g, x, y, r * 2.4f, r * flat, Ink, Look.Heat[by][2], p, s));
        }

        /// <summary>Something has happened.</summary>
        public void Happen(Game g, in Sim.Event e)
        {
            int i = Mathf.Clamp(e.Who, 0, 1);
            Fighter p = g.P[i]; Vector2 at = Spot(p); float x = at.x, y = at.y; int d = p.Face;
            switch (e.Kind)
            {
                case Ev.Swing: front = i; Swing(i, (Move)e.N, e.More, x, y, d); break;
                case Ev.Hit: front = 1 - i; Hit(g, i, (Move)e.N, e.More, e.At, g.P[1 - i].Face); break;
                case Ev.Block:
                    Boom(i, e.At.x, e.At.y, (Move)e.N == Move.Hail ? 38f : 76f, 1.2f, 14f);
                    Word("ガッ", e.At.x + d * 40f, e.At.y - 150f, 66f, -8f, Look.Own[i], 24f);
                    shake = (Move)e.N == Move.Hail ? 4f : 10f; Dust(x, 50f, 20f, -d);
                    break;
                case Ev.Sharp:
                    Boom(i, e.At.x, e.At.y, 120f, 2f, 24f); Word("ギンッ", e.At.x, e.At.y - 210f, 118f, -8f, Look.Own[i], 40f);
                    shake = 12f; spot = e.At; Flash(3);
                    break;
                case Ev.Break:
                    Boom(1 - i, e.At.x, e.At.y, 140f, 1.6f, 26f); Word("バリッ", e.At.x + d * 60f, e.At.y - 210f, 130f, -9f, Look.Own[1 - i], 48f);
                    shake = 18f; spot = e.At; Flash(3); who[i].Hurt = Pose.Head;
                    break;
                case Ev.Dash: if (e.N == 0) Streak(at, Rules.DashBy, d); else Streak(at, Rules.BackBy, -d); break;
                case Ev.Jump: Dust(x, 60f, 22f); break;
                case Ev.Land: Dust(x, 55f, 20f); break;
                case Ev.Fall: Dust(x, 120f, 30f); Rock(x, 0.5f, 9); shake = Mathf.Max(shake, 12f); break;
                case Ev.Recover:
                    front = i; int r = ++seed;
                    Add(22f, On.Back, (sheet, q, age) => Marks.Ring(sheet, x, y - 190f, 250f, 210f, Ink, Look.Own[i], q, r));
                    Add(14f, On.Back, (sheet, q, age) => { sheet.Left = 1f - q; Marks.Focus(sheet, x, y - 190f, 210f, Ink, r, 34, 0.9f, 620f); sheet.Left = 1f; });
                    Word("バッ", x - 150f * d, y - 400f, 96f, -8f, Look.Own[i], 32f);
                    break;
                case Ev.Gone: Ghost(i, x, y, d); Word("シュン", x - 120f * d, y - 430f, 74f, -6f, Look.White, 34f); break;
                case Ev.Back:
                    int s = ++seed;
                    Add(12f, On.Back, (sheet, q, age) => { sheet.Left = 1f - q; Marks.Focus(sheet, x, y - 260f, 190f, Ink, s, 40, 0.62f, 900f); sheet.Left = 1f; });
                    break;
                case Ev.Cut: marks.Clear(); break;
                case Ev.Beam:
                    marks.Clear(); front = i; Flash(4); shake = 20f; spot = at + new Vector2(310f * d, -236f);
                    int b = ++seed; float from = x + 310f * d;
                    Add(40f, On.Back, (sheet, q, age) => Marks.Beam(sheet, from, y - 236f, d, Look.Heat[i], Ink, q, b));
                    Dust(x + 200f * d, 200f, 40f, -d); Rock(x + 330f * d, 1.3f, 26);
                    break;
                case Ev.Short: who[i].Short = 0; break;
            }
        }

        void Swing(int i, Move move, int more, float x, float y, int d)
        {
            var usual = Brush.Usual; var second = new Brush { Hairs = 18, Lines = 10, Lead = 1.9f };
            switch (move)
            {
                case Move.Hail when more < Rules.HailMost:
                    var R = new Dice(++seed);
                    for (int k = 0; k < 3; k++)
                    {
                        float at = -300f + R.Next() * 170f, l = 150f + R.Next() * 110f, tilt = Mathf.Atan2(at + 238f, l) * Mathf.Rad2Deg * 0.4f, size = (1f + R.Next() * 0.5f) * (i == 0 ? 1.2f : 1.75f);
                        Vector2 to = new Vector2(x + (60f + l) * d, y + at);
                        Arc(i, Path.Line(new Vector2(x + 40f * d, y + Mathf.Lerp(at, -238f, 0.6f)), to), 26f + R.Next() * 18f, 10f, new Brush { Hairs = 11, Lines = 3, Lead = 3f });
                        Add(5f, On.Front, (g, p, age) => { g.Save(); g.Move(to); g.Size(d, 1f); g.Turn(tilt); g.Anchor(0f, 0f); figure.Fist(g, look, i, size); g.Restore(); });
                    }
                    break;
                case Move.Hail: Arc(i, Path.Line(new Vector2(x - 74f * d, y - 226f), new Vector2(x + 350f * d, y - 244f)), 92f, 16f, new Brush { Hairs = 30, Lines = 7, Lead = 3f }); break;
                case Move.Crescent:
                    Arc(i, Path.Arc(x + 18f * d, y - 186f, 262f, 176f, -16f, 205f, 8f, d), 128f, 22f, usual);
                    Arc(i, Path.Arc(x + 18f * d, y - 196f, 196f, 128f, -16f, 170f, 14f, d), 74f, 18f, second);
                    break;
                case Move.Riser:
                    Arc(i, Path.Arc(x - 10f * d, y - 300f, 176f, 262f, 8f, 118f, -62f, d), 116f, 24f, usual);
                    Arc(i, Path.Arc(x - 20f * d, y - 320f, 128f, 200f, 8f, 100f, -70f, d), 56f, 20f, second);
                    Rock(x, 0.8f, 12);
                    break;
                case Move.Vanish: Arc(i, Path.Arc(x - 30f * d, y - 180f, 236f, 262f, 0f, -118f, 48f, d), 138f, 24f, usual); break;
                case Move.Drop: Arc(i, Path.Arc(x - 20f * d, y - 180f, 206f, 226f, 0f, -118f, 40f, d), 104f, 18f, usual); break;
            }
        }

        void Hit(Game g, int hurt, Move move, int more, Vector2 at, int d)
        {
            int by = 1 - hurt; var a = who[hurt]; Fighter v = g.P[hurt];
            var R = new Dice(++seed);
            bool last = v.Hp <= 0f;
            a.Hurt = Pose.Head; spot = at;
            void Big(float r, string word, float size, float lx, float ly, float turn, int flashes, float flat = 1.5f, float life = 20f, float stays = 46f)
            {
                Boom(by, at.x, at.y, r, flat, life);
                Word(word, at.x + lx * d, at.y + ly, size, turn, Look.Own[by], stays);
                Flash(last ? 6 : flashes);
            }
            switch (move)
            {
                case Move.Hail when more < Rules.HailMost:
                    if (more % 3 == 2) a.Hurt = Pose.Gut;
                    Boom(by, at.x + R.Off() * 50f, at.y + R.Off() * 100f, 34f + R.Next() * 20f, 1.5f, 12f);
                    shake = 5f;
                    if (more == 1) Word("ダダダダダ", at.x, at.y - 235f, 92f, -7f, Look.K, 62f, On.Back, 0.8f, 0.06f);
                    if (last) Flash(6);
                    break;
                case Move.Hail: a.Hurt = Pose.Gut; Big(98f, "バキッ", 140f, 40f, -200f, -10f, 2); shake = 14f; Dust(v.X, 60f, 26f, d); break;
                case Move.Crescent: Big(112f, "ドガッ", 136f, -60f, -150f, -9f, 3); shake = 16f; Dust(v.X, 60f, 26f, d); break;
                case Move.Riser: Big(100f, "ズドォン", 128f, 150f, 60f, -14f, 3); shake = 15f; break;
                case Move.Vanish:
                    Big(124f, "ドゴォン", 128f, 130f, -270f, -8f, 3, 0.6f); shake = 18f;
                    if (at.y > -260f)
                    {
                        Rock(v.X, 1.25f, 24); Dust(v.X, 190f, 34f);
                        float x = v.X; int s = ++seed; Add(150f, On.Floor, (sheet, p, age) => Marks.Crack(sheet, x, Mathf.Min(1f, p / 0.04f), 1f - Mathf.Clamp01((p - 0.7f) / 0.3f), Ink, s));
                    }
                    break;
                case Move.Splash: a.Hurt = Pose.Fly; Big(200f, "ドッゴォォン", 124f, -70f, -205f, -7f, 4, 1.5f, 34f, 74f); shake = 30f; break;
                case Move.Drop: Big(92f, "バキッ", 112f, 40f, -170f, -9f, 2); shake = 12f; break;
            }
            if (last) { shake = Mathf.Max(shake, 26f); if (a.Hurt != Pose.Fly) a.Hurt = Pose.Air; }
        }

        // ---------------------------------------------------------------- onto the paper

        static bool Blank(Fighter p) => p.Act == Act.Attack && p.Move == Move.Splash && p.F >= Rules.SplashCut && p.F < Rules.SplashAt;

        Look look = Look.Page;
        Fill Ink => look.Ink;
        public static bool Flashes = true;

        void Layer(On on) { foreach (var m in marks) if (m.On == on) m.Draw(Sheet, Mathf.Clamp01((clock - m.Born) / m.Life), clock - m.Born); }

        void Paint(Game g, float aspect)
        {
            var s = Sheet;
            s.Clear();
            Flashing = flash > 0 && Flashes;
            look = Flashing ? Look.Flash : Look.Page;
            var R = new Dice(ticks / 2 + 3);
            Shaken = new Vector2(R.Off(), R.Off()) * (shake * 1.6f);
            if (Flashing) s.Box(0f, 0f, W, H, Look.Black);
            View(1f, out var at, out float size, out float turn);
            s.Save(); s.Move(at); s.Turn(turn); s.Size(size, size);
            // What a hit pulls in from the edges of the page
            if (held && g.Cut == 0 && shake > 6f || Flashing) Marks.Focus(s, spot.x, spot.y, 340f, Flashing ? (Fill)Look.White : Look.K, (int)clock + ticks / 4, Flashing ? 110 : 84, 0.62f, 2100f);
            if (!Flashing)
                for (int i = 0; i < 2; i++)
                    if (!g.P[i].Gone) { float up = Mathf.Clamp(1f + who[i].At.y / 600f, 0.4f, 1f); s.Oval(who[i].At.x, 6f, (i == 1 ? 150f : 118f) * up, 13f * up, Look.K); }
            Layer(On.Floor); Layer(On.Back);
            for (int k = 0; k < 2; k++)
            {
                int i = k == 0 ? 1 - front : front; var a = who[i]; var p = g.P[i];
                if (k == 1) Layer(On.Mid);
                if (p.Gone) continue;
                s.Anchor(a.At.x, a.At.y);
                if (a.Tail != null) for (int t = 1; t >= 0; t--) figure.Ribbon(s, look, i, a.Tail[t], a.Tail[t].Length, t == 0 ? 20f : 16f);
                figure.Draw(s, look, i, a.Now, a.At.x, a.At.y, p.Face, new Vector2(Mathf.Clamp(a.Speed.x * 0.9f, -26f, 26f), Mathf.Clamp(a.Speed.y * 0.9f, -20f, 20f)), a.Over);
            }
            Layer(On.Front); Layer(On.Top);
            s.Restore();
            s.From = Vector2.zero;
            if (g.Cut > 0) Panels(g.CutBy, Rules.SplashHolds - g.Cut + Mathf.Clamp01(acc));
            else if (Blank(g.P[0]) || Blank(g.P[1])) s.Box(0f, 0f, W, H, Look.White); // the blink between the panels and what they were for
            else Hud(g);
            if (H * aspect < W - 1f) { s.Box(-50f, -W, W + 100f, W, Look.K); s.Box(-50f, H, W + 100f, W, Look.K); } // a tall window: nothing above or below the page
        }
    }
}
