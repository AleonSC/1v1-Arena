using Splash.Sim;
using UnityEngine;

namespace Splash
{
    // What lies over the fight: the panels before a splash page, and health, meter and moves.
    public sealed partial class Page
    {
        /// <summary>Whose machine this is: their meter is the large one, and the list of moves is theirs.</summary>
        public int Me;
        public readonly string[] Names = { "", "" };
        /// <summary>What to press to get up in the air again: any button does, but one is easier to say.</summary>
        public string Catch = "Space";
        /// <summary>What to press: Hail, Crescent, Riser, Vanish, Splash.</summary>
        public readonly string[] Keys = { "J", "K", "L", "I", "Q" };
        public bool Bare;

        static readonly string[] Called = { "Rai", "Gozu" }, Moves = { "Hail", "Crescent", "Riser", "Vanish", "Splash" };
        static readonly Color32 Lost = Fill.Hex(0xa9a9a9), Half = Fill.Hex(0x8d8d92);
        static Vector2 V(float x, float y) => new Vector2(x, y);

        // ---------------------------------------------------------------- panels

        /// <summary>The page splits up: their eyes, their fist, and who it is meant for. f: steps since it began.</summary>
        void Panels(int by, float f)
        {
            var s = Sheet; Fill ink = Look.K;
            float On(float from) { float u = 1f - Mathf.Clamp01((f - from) / 7f); return 1f - u * u * u; }
            s.Left = Mathf.Clamp01(f / 7f); s.Box(0f, 0f, W, H, ink); s.Left = 1f;
            int slow = Mathf.FloorToInt(f / 3f);
            float mid = W / 2f - 640f, wide = W - 24f; // the panels go to the edges of any page, what is in them stays in the middle

            void Panel(float from, float dx, float dy, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Fill paper, System.Action draw)
            {
                float u = On(from);
                if (u <= 0f) return;
                s.Save(); s.Move(dx * (1f - u), dy * (1f - u));
                Frame(a, b, c, d, 11f, Look.P); Frame(a, b, c, d, 4.5f, ink);
                s.Clip(a, b, c, d);
                s.Quad(a, b, c, d, paper);
                draw();
                s.Whole();
                s.Restore();
            }

            Panel(0f, -W, 0f, V(24, 24), V(wide, 24), V(wide, 214), V(24, 300), Look.White, () =>
            {
                Marks.Rush(s, ink, slow, 44, W, 320f);
                s.Save(); s.Move(mid + (by == 0 ? 690f : 600f) + f * 0.8f, by == 0 ? 152f : 420f); s.Anchor(0f, 0f);
                if (by == 0) Eyes(3.3f); else { s.Size(7.4f, 7.4f); figure.Head(s, Look.Page, 1, Face.Grit, 1.1f); }
                s.Restore();
            });
            Panel(14f, -200f, 760f, V(24, 334), V(mid + 640, 291), V(mid + 560, 696), V(24, 696), Look.Own[by], () =>
            {
                Marks.Focus(s, mid + 320f, 520f, 170f, ink, slow, 70);
                s.Save(); s.Move(mid + 250f + slow % 2 * 4f, 508f); s.Turn(-9f); s.Anchor(0f, 0f); figure.Fist(s, Look.Page, by, 9.2f + f * 0.03f); s.Restore();
                Marks.Smear(s, Path.Line(V(mid + 330f, 760f), V(mid + 600f, 250f), 60f), 120f, Look.Heat[by], f % 12f / 14f, slow, new Brush { Hairs = 16, Lines = 7, Lead = 1.9f }, ink);
            });
            Panel(27f, 900f, 300f, V(mid + 676, 288), V(wide, 247), V(wide, 696), V(mid + 596, 696), ink, () =>
            {
                Marks.Focus(s, mid + 930f, 480f, 210f, Look.White, slow, 80);
                s.Save(); s.Move(mid + 910f + new Dice(slow).Off() * 9f, by == 0 ? 650f : 665f); s.Size(-4.4f, 4.4f); s.Anchor(0f, 0f); figure.Head(s, Look.Page, 1 - by, Face.Shout, 1.1f); s.Restore();
            });
            float outs = Mathf.Clamp01((f - (Rules.SplashHolds - 9f)) / 8f);
            if (outs > 0f) { s.From = Vector2.zero; s.Left = outs; s.Box(0f, 0f, W, H, Look.White); s.Left = 1f; }
        }

        /// <summary>A line of that width around these four corners, outside of them.</summary>
        void Frame(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float wide, Fill f)
        {
            Vector2[] p = corners; p[0] = a; p[1] = b; p[2] = c; p[3] = d;
            for (int i = 0; i < 4; i++)
            {
                Vector2 u = (p[i] - p[(i + 3) & 3]).normalized, v = (p[(i + 1) & 3] - p[i]).normalized, nu = V(u.y, -u.x), nv = V(v.y, -v.x);
                far[i] = p[i] + (nu + nv) * (wide / Mathf.Max(0.3f, 1f + Vector2.Dot(nu, nv)));
            }
            Sheet.Quad(far[0], far[1], far[2], far[3], f);
        }
        readonly Vector2[] corners = new Vector2[4], far = new Vector2[4];

        static readonly Shape
            Brow = Shape.Poly(-190, -70, 118, -70, 122, -14, 112, 10, 124, 40, 110, 90, -190, 90), Tape = Shape.Poly(4, 24, 112, 18, 114, 36, 6, 44),
            Locks = Shape.Spikes(-210, -90, 0, -210, 80, 0, -150, 60, 0, -122, 96, 0, -112, -10, 0, -74, 20, 0, -70, -40, 0, -24, -8, 0, -14, -50, 0, 34, -20, 0, 40, -56, 0, 84, -30, 0, 92, -60, 0, 140, 6, 0, 130, -90, 0);
        static readonly float[][] LockLines = { new float[] { -150, -60, -140, 0, -124, 60 }, new float[] { -100, -60, -92, -30, -78, 4 }, new float[] { -40, -70, -34, -44, -26, -18 }, new float[] { 20, -70, 24, -50, 32, -30 } };

        /// <summary>Rai's, from close up.</summary>
        void Eyes(float size)
        {
            var s = Sheet; var c = Look.Page.Of[0]; Fill ink = Look.K;
            s.Size(size, size);
            s.Part(Brow, c.Skin, ink, 26f, 0f, 1.4f);
            void Eye(float x, float w)
            {
                s.Part(Shape.Poly(x - w * .52f, -13, x - w * .1f, -9, x + w * .5f, 3, x + w * .42f, 12, x - w * .05f, 16, x - w * .42f, 9), new Pair(Look.White), ink, 0f, 0f, 0f);
                s.Oval(x + w * .08f, 1f, w * .24f, 14.5f, ink, true); s.Oval(x + w * .08f, 1f, w * .205f, 12.5f, c.Iris, true); s.Oval(x + w * .08f, 0f, w * .08f, w * .08f, ink, true); s.Oval(x + w * .17f, -4f, w * .06f, w * .06f, Look.White, true);
                s.Pen(V(x - w * .72f, -17), V(x - w * .1f, -11), V(x + w * .6f, 4), 9f, ink, .2f, false); s.Pen(V(x - w * .4f, 12), V(x, 18), V(x + w * .4f, 14), 2.6f, ink, .35f, false); s.Pen(V(x - w * .4f, 22), V(x, 26), V(x + w * .3f, 24), 1.6f, ink, .35f, false);
            }
            Eye(-22f, 70f); Eye(74f, 48f);
            s.Pen(V(-92, -44), V(-30, -34), V(22, -7), 14f, ink, .25f, false); s.Pen(V(116, -34), V(84, -24), V(42, -5), 12f, ink, .3f, false); s.Pen(V(28, -20), V(32, -6), V(27, 6), 2.6f, ink, .35f, false); s.Pen(V(37, -18), V(36, -6), V(40, 4), 2.2f, ink, .35f, false);
            s.Part(Tape, c.Wrap, ink, 0f, 4f, 1.4f);
            for (int q = 18; q < 100; q += 16) s.Pen(V(q, 25), V(q + 2, 33), V(q, 41), 1.4f, ink);
            s.Part(Locks, c.Hair, ink, 9f, 12f, 1.4f);
            foreach (var l in LockLines) s.Pen(V(l[0], l[1]), V(l[2], l[3]), V(l[4], l[5]), 2.6f, ink);
        }

        // ---------------------------------------------------------------- health and the rest

        void Slant(float x0, float x1, float y, float h, Fill f) => Sheet.Quad(V(x0 + h * .5f, y), V(x1 + h * .5f, y), V(x1, y + h), V(x0, y + h), f);

        void Hud(Game g)
        {
            if (Bare) return;
            var s = Sheet;
            // The arena's own scores and clock are in the middle
            float x0 = 128f, x1 = Mathf.Max(x0 + 160f, W / 2f - 232f);
            for (int i = 0; i < 2; i++)
            {
                var a = who[i]; var p = g.P[i]; Fill col = Look.Own[i];
                s.Save();
                if (i == 1) { s.Move(W, 0f); s.Size(-1f, 1f); }
                float hp = Mathf.Clamp01(p.Hp / Rules.Health), lag = Mathf.Clamp01(a.Lag);
                Slant(x0 - 10f, x1 + 10f, 32f, 46f, Look.K); Slant(x0, x1, 40f, 30f, Look.P);
                if (lag > hp) Slant(x0, Mathf.Lerp(x0, x1, lag), 40f, 30f, Lost);
                if (hp > 0f)
                {
                    float e = Mathf.Lerp(x0, x1, hp);
                    Slant(x0, e, 40f, 30f, hp < 0.25f && ticks / 8 % 2 == 0 ? (Fill)Look.K : col);
                    if (hp < 0.995f) for (int k = 0; k < 4; k++) { float y = 40f + k * 7.5f, at = e + 15f - (y - 40f) * .5f; s.Tri(V(at - 1f, y), V(at + 9f - k % 2 * 4f, y + 1.5f), V(at - 4.5f, y + 7.5f), col); } // torn, not cut
                    var R = new Dice(5);
                    for (int k = 0; k < 4; k++) { float l = 50f + R.Next() * 90f, q = x0 + 12f + R.Next() * (x1 - x0) * .7f, y = 46f + k * 1.8f; if (q + l < e) s.Quad(V(q, y), V(q + l * .6f, y - 1.6f), V(q + l, y), V(q + l * .5f, y + 1.2f), Look.White); }
                }
                // The guard: a thin line that wears away
                float guard = p.Act == Act.Broken ? 0f : Mathf.Clamp01(p.Guard / Rules.Guard);
                Slant(x0 - 6f, x0 + (x1 - x0) * .62f + 5f, 80f, 13f, Look.K); Slant(x0, x0 + (x1 - x0) * .62f, 83f, 7f, Lost);
                if (guard > 0f) Slant(x0, x0 + (x1 - x0) * .62f * guard, 83f, 7f, guard < .35f ? col : (Fill)Look.White);
                // Their face
                Vector2 c0 = V(22, 18), c1 = V(128, 18), c2 = V(104, 122), c3 = V(22, 122);
                Frame(c0, c1, c2, c3, 7f, Look.P); Frame(c0, c1, c2, c3, 3.5f, Look.K);
                s.Clip(c0, c1, c2, c3);
                s.Quad(c0, c1, c2, c3, col);
                Marks.Focus(s, 70f, 72f, 34f, Look.K, 3, 34);
                s.Save(); s.Move(i == 0 ? 62f : 58f, i == 0 ? 128f : 124f); float head = i == 0 ? 1.2f : 1.08f; s.Size(head, head); s.Anchor(0f, 0f); figure.Head(s, Look.Page, i, a.Now.Face == Face.Hurt || g.Over && g.Winner == 1 - i ? Face.Hurt : Face.Set, 2f); s.Restore();
                s.Whole(); s.From = Vector2.zero;
                s.Restore();
                float side = i == 0 ? -1f : 1f, edge = i == 0 ? 0f : W;
                s.Text(Called[i], edge - side * 124f, 122f, 25f, (int)side, Look.White, 4f, Look.K);
                if (Names[i].Length > 0) s.Text(Names[i], edge - side * (134f + Glyph.Wide(Called[i]) * 25f), 121f, 13f, (int)side, Look.White, 3f, Look.K);
                Hits(1 - i, a);
            }
            Meter(g.P[Me], who[Me], 34f, 654f, 1f, Look.Own[Me], true);
            // The other one's, small, under their name
            int o = 1 - Me;
            s.Save(); if (o == 1) { s.Move(W, 0f); s.Size(-1f, 1f); }
            Meter(g.P[o], who[o], 24f, 147f, .36f, Look.Own[o], false);
            s.Restore();
            List(g.P[Me]);
            Caught(g.P[Me]);
            if (g.Over && over > 6) End(g);
        }

        /// <summary>How often they have been hit, on the side of whoever does it.</summary>
        void Hits(int by, Actor a)
        {
            if (a.Combo < 2 || a.ComboAge > 70) return;
            var s = Sheet; string n = a.Combo.ToString();
            float x = by == 0 ? 60f : W - 60f - (Glyph.Wide(n) * 104f + 86f);
            s.Save(); s.Move(x, 276f); s.Turn(-5f); s.Skew(1f, 0f, -.16f, 1f);
            s.Text(n, 0f, 0f, 104f, -1, Look.K, 11f, Look.K); s.Text(n, 0f, 0f, 104f, -1, Look.Own[by], 5f, Look.White);
            float after = Glyph.Wide(n) * 104f + 10f;
            s.Text("hits", after, 0f, 38f, -1, Look.White, 6f, Look.K);
            s.Text(Mathf.RoundToInt(a.ComboHurt).ToString(), after + 8f, -44f, 22f, -1, Look.White, 4f, Look.K);
            s.Restore();
        }

        void Meter(Fighter p, Actor a, float x, float y, float size, Fill col, bool number)
        {
            var s = Sheet;
            s.Save(); s.Move(x + (a.Short < 18 ? Mathf.Sin(a.Short * 1.6f) * 7f * (1f - a.Short / 18f) : 0f), y); s.Size(size, size);
            float bars = p.Meter / Rules.Bar + .001f;
            if (number)
            {
                string n = Mathf.FloorToInt(bars).ToString();
                s.Text(n, 0f, 10f, 66f, -1, Look.K, 9f, Look.K); s.Text(n, 0f, 10f, 66f, -1, col, 4f, Look.White);
                s.Move(68f, 0f);
            }
            for (int i = 0; i < 3; i++)
            {
                float at = i * 92f, u = Mathf.Clamp01(bars - i);
                Bar(at - 7f, 96f, -21f, 34f, 1f, Look.K); Bar(at, 82f, -15f, 22f, 1f, Look.P);
                if (u > 0f) Bar(at, 82f, -15f, 22f, u, u >= 1f ? col : (Fill)Half);
            }
            s.Restore();
        }
        void Bar(float x, float wide, float y, float h, float u, Fill f) => Sheet.Quad(V(x + h * .45f, y), V(x + h * .45f + wide * u, y), V(x + wide * u, y + h), V(x, y + h), f);

        /// <summary>The moves with their keys, bottom right. Pips: what they cost.</summary>
        void List(Fighter p)
        {
            var s = Sheet;
            const float Wide = 104f, Gap = 8f;
            for (int i = 0; i < 5; i++)
            {
                float x = W - 24f - (5 - i) * (Wide + Gap) + Gap, y = 634f;
                int cost = i == 3 ? 1 : i == 4 ? 3 : 0;
                bool on = p.Act == Act.Attack && (int)p.Move == i + 1, can = p.Meter >= cost * Rules.Bar - .001f;
                Vector2 a = V(x + 8f, y), b = V(x + Wide, y), c = V(x + Wide - 8f, y + 60f), d = V(x, y + 60f);
                Frame(a, b, c, d, 4f, Look.K);
                s.Quad(a, b, c, d, on ? Look.Own[Me] : can ? (Fill)Look.P : Lost);
                Fill ink = on ? (Fill)Look.White : Look.K;
                float size = Mathf.Min(27f, 27f * 84f / Mathf.Max(1f, Glyph.Wide(Keys[i]) * 27f));
                s.Text(Keys[i], x + Wide / 2f, y + 30f, size, 0, ink);
                s.Text(Moves[i], x + Wide / 2f, y + 50f, 14.5f, 0, ink);
                for (int k = 0; k < cost; k++) { float q = x + Wide - 17f - k * 10f; s.Quad(V(q + 2f, y + 6f), V(q + 9f, y + 6f), V(q + 7f, y + 12f), V(q, y + 12f), on ? (Fill)Look.White : Look.Own[Me]); }
            }
        }

        /// <summary>Over whoever sits here, while they are in the air and a button would catch them.</summary>
        void Caught(Fighter p)
        {
            if (p.Act != Act.Air || p.Hp <= 0f || p.Stun > Rules.Early) return;
            var s = Sheet;
            View(1f, out var at, out float size, out _);
            const string what = "Recover";
            float key = Mathf.Max(44f, Glyph.Wide(Catch) * 26f + 26f), wide = key + 12f + Glyph.Wide(what) * 30f, pop = ticks / 5 % 2 == 0 ? 1.08f : 1f;
            s.Save();
            s.Move(Mathf.Clamp(at.x + who[Me].At.x * size, wide / 2f + 30f, W - wide / 2f - 30f), Mathf.Clamp(at.y + (who[Me].At.y - 330f) * size, 210f, 560f));
            s.Size(pop, pop); s.Turn(-3f); s.Move(-wide / 2f, 0f);
            Vector2 a = V(6f, -25f), b = V(key, -25f), c = V(key - 6f, 17f), d = V(0f, 17f);
            Frame(a, b, c, d, 8f, Look.White); Frame(a, b, c, d, 4f, Look.K); s.Quad(a, b, c, d, Look.Own[Me]);
            s.Text(Catch, key / 2f, 5f, 26f, 0, Look.White);
            s.Text(what, key + 12f, 7f, 30f, -1, Look.White, 6f, Look.K);
            s.Restore();
        }

        void End(Game g)
        {
            var s = Sheet;
            bool down = g.P[0].Hp <= 0f || g.P[1].Hp <= 0f;
            string text = !down ? "TIME!" : g.Winner < 0 ? "DOUBLE K.O." : "K.O.";
            float u = Mathf.Clamp01((over - 6f) / 7f), size = Mathf.Lerp(420f, text.Length > 6 ? 150f : 210f, 1f - (1f - u) * (1f - u)), at = over > 62 ? Mathf.Clamp01((over - 62f) / 8f) : 0f;
            if (at >= 1f) return;
            s.Save(); s.Move(W / 2f, 300f); s.Turn(-7f); s.Skew(1f, 0f, -.14f, 1f - at * at);
            Fill col = g.Winner >= 0 ? Look.Own[g.Winner] : Look.K;
            s.Text(text, 6f, 8f, size, 0, Look.K, size * .1f, Look.K); s.Text(text, 0f, 0f, size, 0, col, size * .045f, Look.White);
            s.Restore();
        }
    }
}
