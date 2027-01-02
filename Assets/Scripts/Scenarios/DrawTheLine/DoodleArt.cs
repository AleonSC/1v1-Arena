using System.Collections.Generic;
using Doodle.Sim;
using UnityEngine;

namespace Doodle
{
    /// <summary>
    /// What the game looks like: a pile of paper on a school desk, a runner in ballpoint, and a pencil that both of them can see. It goes by the state
    /// of the game, and by what it hears of. DoodleView puts it on the screen, and Tools/DoodlePress in a file.
    /// </summary>
    public sealed class DoodleArt
    {
        /// <summary>A crumb of eraser or a splinter of lead.</summary>
        struct Crumb { public Vector2 At, Way; public float Life, Size; public Vector4 Tint; }
        /// <summary>Something scribbled next to where it happened. DoodleHud writes it.</summary>
        public struct Word { public string Text; public Vector2 At; public float Life; public int Who; }

        public static readonly Vector4 Desk = Ink.Of(0x1c7f86);
        static readonly Vector4 Grain = Ink.Of(0x17737a), Under = Ink.Of(0x17686e), Deep = Ink.Of(0x0d5359), Black = Ink.Of(0x1d2433), Lead = Ink.Of(0x3d4250),
            Paper = Ink.Of(0xfdfdfb), Cream = Ink.Of(0xfff8e6), White = Ink.Of(0xffffff), Pink = Ink.Of(0xf58ba3), Yellow = Ink.Of(0xffd84a), Orange = Ink.Of(0xf2a900), Shade = Ink.Of(0x000000, 0.28f);
        /// <summary>Ballpoint, red and blue.</summary>
        public static readonly Vector4[] Pens = { Ink.Of(0xd62839), Ink.Of(0x2454d6) };

        readonly Ink ink;
        readonly List<Crumb> crumbs = new List<Crumb>();
        public readonly List<Word> Words = new List<Word>();
        readonly List<Vector2> path = new List<Vector2>();
        readonly System.Random dice = new System.Random(3);
        Vector2 wasPos, wasPen, slidePos, slidePen;
        float clock, quake;

        /// <summary>0 to 1: how far between the last step of the game and this one.</summary>
        public float Blend = 1f;
        /// <summary>Half of what the camera sees, for the desk.</summary>
        public Vector2 Half = new Vector2(782f, 440f);
        public float Up = 30f;

        public DoodleArt(Ink ink) { this.ink = ink; }

        public void Reset(Game g) { crumbs.Clear(); Words.Clear(); quake = 0f; slidePos = slidePen = Vector2.zero; Before(g); }
        /// <summary>Right before every step of the game.</summary>
        public void Before(Game g) { wasPos = g.Pos; wasPen = g.Pen; }
        /// <summary>Joiner: the host had them somewhere else. They slide over instead of jumping.</summary>
        public void Corrected(Vector2 pos, Vector2 pen) { if (pos.magnitude < 60f) slidePos += pos; if (pen.magnitude < 200f) slidePen += pen; }

        /// <summary>After a jump (a new sheet, back from a hole) there's nothing in between.</summary>
        static Vector2 Between(Vector2 a, Vector2 b, float t) => (a - b).sqrMagnitude > 900f ? b : Vector2.Lerp(a, b, t);
        public Vector2 Runner(Game g) => Between(wasPos, g.Pos, Blend) + slidePos;
        public Vector2 Tip(Game g) => Between(wasPen, g.Pen, Blend) + slidePen;

        float Roll(float from, float to) => from + (to - from) * (float)dice.NextDouble();

        public void Hear(Game g, Sim.Event e)
        {
            void Say(string text, int who, float up) => Words.Add(new Word { Text = text, At = e.At - new Vector2(0f, up), Life = 1.1f, Who = who });
            switch (e.Kind)
            {
                case Ev.Snap:
                    Say("Snap!", g.Runner, 40f); quake = 0.25f;
                    for (int i = 0; i < 12; i++) crumbs.Add(new Crumb { At = e.At, Way = new Vector2(Roll(-220f, 220f), Roll(-220f, 220f)), Life = Roll(0.3f, 0.7f), Size = Roll(2f, 5f), Tint = Lead });
                    break;
                case Ev.Fall: Say("Whoops!", g.Drawer, 50f); break;
                case Ev.Flip: Say("Sheet " + (g.Page + 1) + " done", g.Runner, 60f); break;
                case Ev.Rub:
                    if (crumbs.Count < 160) for (int i = 0; i < 3; i++) crumbs.Add(new Crumb { At = e.At + new Vector2(Roll(-16f, 16f), Roll(-12f, 12f)), Way = new Vector2(Roll(-60f, 60f), Roll(0f, 50f)), Life = Roll(0.4f, 0.9f), Size = Roll(3f, 6f), Tint = Pink });
                    break;
            }
        }

        public void Advance(float dt)
        {
            clock += dt;
            quake = Mathf.Max(0f, quake - dt);
            float k = Mathf.Exp(-dt * 14f);
            slidePos *= k; slidePen *= k;
            for (int i = crumbs.Count - 1; i >= 0; i--) { var c = crumbs[i]; c.Life -= dt; c.At += c.Way * dt; c.Way *= Mathf.Exp(-dt * 3f); crumbs[i] = c; if (c.Life <= 0f) crumbs.RemoveAt(i); }
            for (int i = Words.Count - 1; i >= 0; i--) { var w = Words[i]; w.Life -= dt; w.At.y -= 40f * dt; Words[i] = w; if (w.Life <= 0f) Words.RemoveAt(i); }
        }

        /// <summary>-1 to 1, always the same for the same two numbers: a hand that isn't quite steady.</summary>
        static float Wob(float i, float k) { float v = Mathf.Sin(i * 12.9898f + k * 78.233f) * 43758.5453f; return (v - Mathf.Floor(v)) * 2f - 1f; }

        // ---------------------------------------------------------------- all of it

        public void Draw(Game g)
        {
            ink.Clear();
            Table();
            float s = quake * 14f;
            var shake = new Vector2(Mathf.Sin(quake * 90f), Mathf.Cos(quake * 70f)) * s;
            bool flips = g.Now == Stage.Flip;
            for (int i = 3; i > 0; i--)
            {
                float turn = i == 3 ? 0.013f : i == 2 ? -0.009f : 0.006f;
                ink.Place(new Vector2(500f, 320f) + shake, turn);
                ink.Haze(-494f, -308f, 988f, 628f, 16f, Shade);
                ink.Box(-500f, -320f, 1000f, 640f, i == 3 ? Ink.Of(0xe2dfd6) : i == 2 ? Ink.Of(0xebe9e2) : Ink.Of(0xf4f3ee));
            }
            ink.Place(shake);
            if (flips)
            {
                Printed(g.Next); // it lies there already
                float t = 1f - Mathf.Clamp01(g.Wait / Rules.Flip), e = t * t;
                ink.Place(shake + new Vector2(-e * 1700f, -e * 160f), -e * 0.5f);
                ink.Haze(0f, 0f, Sheet.W, Sheet.H, 26f, Shade);
            }
            Printed(g.Sheet);
            foreach (var k in g.Strokes) Pencilled(k);
            if (g.Draft != null) { ink.Alpha = 0.6f; ink.Path(g.Draft, Mathf.Lerp(2.4f, 4.6f, Rules.Firm(Sim.Shape.Length(g.Draft))), Lead); ink.Alpha = 1f; }
            foreach (var c in crumbs) { ink.Alpha = Mathf.Clamp01(c.Life * 2.5f); ink.Box(c.At.x, c.At.y, c.Size, c.Size * 0.6f, c.Tint); }
            ink.Alpha = 1f;
            Runs(g, flips);
            ink.Place(shake);
            Pencil(g, shake);
            ink.Home();
        }

        void Table()
        {
            float x0 = 500f - Half.x - 30f, x1 = 500f + Half.x + 30f, y0 = 320f - Up - Half.y - 30f, y1 = 320f - Up + Half.y + 30f;
            ink.Box(x0, y0, x1 - x0, y1 - y0, Desk);
            for (int i = 0; y0 + i * 38f < y1; i++)
            {
                path.Clear();
                for (int k = 0; k <= 24; k++) { float u = k / 24f; path.Add(new Vector2(Mathf.Lerp(x0, x1, u), y0 + i * 38f + Mathf.Sin(u * 5f + i) * 9f * Wob(i, 1f) + Mathf.Sin(u * 9f + i * 2f) * 6f * Wob(i, 2f))); }
                ink.Path(path, 2.4f, Grain);
            }
        }

        void Rule(float step, float from, float wide, int rgb, bool down)
        {
            for (float v = from; v < (down ? Sheet.W : Sheet.H) - 1f; v += step)
                if (down) ink.Line(new Vector2(v, 0f), new Vector2(v, Sheet.H), wide, Ink.Of(rgb)); else ink.Line(new Vector2(0f, v), new Vector2(Sheet.W, v), wide, Ink.Of(rgb));
        }

        void Printed(Sheet s)
        {
            ink.Box(0f, 0f, Sheet.W, Sheet.H, s.Print == Print.Music ? Cream : Paper);
            if (s.Print == Print.Lined)
            {
                Rule(30f, 66f, 1.7f, 0xa9c8ec, false);
                ink.Line(new Vector2(130f, 0f), new Vector2(130f, Sheet.H), 2f, Ink.Of(0xee8d99));
                for (int i = 0; i < 3; i++) { var at = new Vector2(28f, 50f + 270f * i); ink.Dot(at, 11f, Under); ink.Dot(at + new Vector2(0.7f, 1.4f), 9.6f, Desk); }
            }
            else if (s.Print == Print.Graph)
            {
                Rule(20f, 20f, 1.2f, 0xcfe3dc, false); Rule(20f, 20f, 1.2f, 0xcfe3dc, true);
                Rule(100f, 100f, 1.8f, 0x9cc9bb, false); Rule(100f, 100f, 1.8f, 0x9cc9bb, true);
            }
            else for (int y = 60; y < 600; y += 130)
            {
                for (int i = 0; i < 5; i++) ink.Line(new Vector2(20f, y + i * 13f), new Vector2(980f, y + i * 13f), 1.5f, Ink.Of(0xb9ab8c));
                for (int i = 0; i < 9; i++)
                {
                    var at = new Vector2(90f + i * 102f + Wob(i, y) * 20f, y + 13f + Mathf.Abs(Wob(i, y + 3)) * 34f);
                    ink.Dot(at, 9f, 6.5f, Ink.Of(0xcfc2a4), -0.4f);
                    ink.Line(at + new Vector2(8f, -2f), at + new Vector2(8f, -36f), 2.2f, Ink.Of(0xcfc2a4));
                }
            }
            foreach (var w in s.Walls) ink.Felt(w, 8f, Black);
            ink.Ring(s.Start, 30f, 2.6f, Black, 12);

            // The folded corner to run to: the one thing on it that shines
            float side = s.Exit.y > 320f ? -1f : 1f, edge = side < 0f ? Sheet.H : 0f, f = 76f;
            Vector2 On(float x, float y) => new Vector2(Sheet.W + x, edge + y * side);
            ink.Tri(On(-f, 0f), On(0f, 0f), On(0f, f), Under);
            ink.Tri(On(-f - 7f, 5f), On(-f + 4f, f + 4f), On(-4f, f + 8f), Ink.Fade(Shade, 0f), Shade, Ink.Fade(Shade, 0f));
            ink.Tri(On(-f, 0f), On(-f + 7f, f - 7f), On(0f, f), Yellow, Orange, Yellow);
        }

        void Pencilled(Stroke k)
        {
            bool on = k.Counts;
            ink.Alpha = Mathf.Clamp01(k.Left / 2.5f) * (on ? 1f : 0.45f);
            void Shaky(float by, int seed, Vector2 off = default) { path.Clear(); for (int i = 0; i < k.Points.Count; i++) path.Add(k.Points[i] + off + new Vector2(Wob(i / 3, seed), Wob(i / 3, seed + 9)) * by); }
            if (k.Kind == Kind.Hole)
            {
                var middle = Vector2.zero;
                foreach (var p in k.Points) middle += p / k.Points.Count;
                if (on)
                {
                    float open = Mathf.Min(1f, (k.Age - Rules.HoleDry) * 5f);
                    void Pit(float size, Vector2 off, Vector4 c) { path.Clear(); foreach (var p in k.Points) path.Add(middle + (p - middle) * (size * open) + off); ink.Fill(path, middle + off, c); }
                    Pit(1f, Vector2.zero, Ink.Of(0x10151f)); Pit(0.84f, new Vector2(0f, 4f * open), Deep);
                }
                for (int i = 0; i < 2; i++) { Shaky(1.6f, i); ink.Path(path, 3f, Lead, true); }
            }
            else if (k.Kind == Kind.Mud) for (int i = 0; i < 3; i++) { Shaky(2.5f, i, new Vector2(i * 4f - 4f, i * 3f - 3f)); ink.Path(path, 2.6f, Lead); }
            else
            {
                ink.Path(k.Points, Mathf.Lerp(3f, 5.8f, k.Firm) * (on ? 1f : 0.6f), Lead); // how firm it is can be seen
                for (int i = 1; i < 3; i++) { Shaky(2f, i); ink.Path(path, 1.5f, Lead); }
            }
            ink.Alpha = 1f;
        }

        /// <summary>Drawn a little differently eight times a second, as if somebody kept on tracing it.</summary>
        void Runs(Game g, bool flips)
        {
            if (flips && g.Wait < Rules.Flip * 0.5f || g.Now == Stage.Done && g.Falling > 0f) return;
            float size = 1.15f, turn = 0f;
            if (g.Falling > 0f) { float f = g.Falling / Rules.Fall; size *= f; turn = (1f - f) * 7f; }
            ink.Place(Runner(g), turn, Mathf.Max(0.01f, size));
            float t = Mathf.Floor(clock * 8f) % 97f, step = g.Speed.sqrMagnitude > 25f ? Mathf.Sin(clock * (g.Muddy ? 7f : 16f)) : 0f, swing = g.Rubbing ? Mathf.Sin(clock * 34f) : 0f;
            float J(int i) => Wob(i, t) * 0.7f;
            if (g.Rubbing) ink.Dot(Vector2.zero, Rules.RubReach / size, Ink.Fade(Pink, 0.28f));
            Vector2 hip = new Vector2(-1f + J(1), -13f), neck = new Vector2(J(2), -27f), arm = new Vector2(0f, -24f), hand = g.Rubbing ? new Vector2(11f + swing * 8f, -8f) : new Vector2(9f + J(3), -16f + step * 5f);
            void Body(float wide, Vector4 c, Vector4 face)
            {
                void Limb(Vector2 a, Vector2 b) { ink.Line(a, b, wide, c); ink.Dot(a, wide / 2f - 0.45f, c); ink.Dot(b, wide / 2f - 0.45f, c); }
                Limb(hip, new Vector2(-step * 8f - 3f, 6f + Mathf.Min(0f, step * 4f))); Limb(hip, new Vector2(step * 8f + 3f, 6f - Mathf.Max(0f, step * 4f)));
                Limb(hip, neck); Limb(arm, hand); Limb(arm, new Vector2(-9f + J(4), -16f - step * 5f));
                var head = new Vector2(J(5), -35f);
                ink.Dot(head, 8.5f + wide / 2f, c);
                ink.Dot(head, 8.5f - wide / 2f, face);
            }
            Body(9f, White, White);
            var pen = Pens[g.Runner];
            Body(3.4f, pen, White);
            float look = g.Speed.x > 5f ? 2.5f : g.Speed.x < -5f ? -2.5f : 0f;
            for (int i = -1; i <= 1; i += 2) ink.Dot(new Vector2(i * 2.8f + look, -36f), 1.2f, pen);

            // The eraser is always in hand, and wears down
            if (g.Rubber > 1f && g.Falling <= 0f)
            {
                float w = 11f + g.Rubber * 0.13f, a = g.Rubbing ? 0.25f : -0.3f;
                Vector2 x = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), y = new Vector2(-x.y, x.x);
                void Block(float x0, float x1, float h, Vector4 c) => ink.Quad(hand + x * x0 - y * h, hand + x * x1 - y * h, hand + x * x1 + y * h, hand + x * x0 + y * h, c, c);
                Block(-4f, w - 2f, 7.4f, Black); Block(-2.6f, w - 3.4f, 6f, Pink); Block(-2.6f, w * 0.4f - 2f, 6f, Pens[1]);
            }
        }

        void Pencil(Game g, Vector2 shake)
        {
            if (g.Now == Stage.Done) return;
            const float turn = -0.95f;
            float length = 130f + g.Lead * 1.1f, up = g.Draft != null ? 0f : 9f;
            Vector2 tip = Tip(g), way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), d = Runner(g) - new Vector2(0f, 18f) - tip;
            float along = Vector2.Dot(d, way), beside = Mathf.Abs(d.x * way.y - d.y * way.x);
            bool covers = g.Falling <= 0f && along > 0f && along < length && beside < 28f; // it must never hide the runner

            ink.Place(shake + tip + new Vector2(8f + up, 6f + up), turn + 0.22f);
            var dark = Ink.Fade(Black, 0.15f);
            ink.Tri(Vector2.zero, new Vector2(28f, -10f), new Vector2(28f, 10f), dark); ink.Box(28f, -10f, length - 28f, 20f, dark);

            ink.Alpha = covers ? 0.3f : 1f;
            ink.Place(shake + tip + new Vector2(up * 0.4f, -up), turn);
            Vector4 wood = Ink.Of(0xf3d3a2);
            if (g.Snapped > 0f) ink.Quad(new Vector2(9f, -3f), new Vector2(9f, 3f), new Vector2(32f, 11f), new Vector2(32f, -11f), wood, wood);
            else { ink.Quad(new Vector2(10f, -3.5f), new Vector2(10f, 3.5f), new Vector2(32f, 11f), new Vector2(32f, -11f), wood, wood); ink.Tri(Vector2.zero, new Vector2(10f, -3.5f), new Vector2(10f, 3.5f), Lead); }
            ink.Box(32f, -11f, length - 64f, 7f, Yellow); ink.Box(32f, -4f, length - 64f, 8f, Ink.Of(0xffc21a)); ink.Box(32f, 4f, length - 64f, 7f, Ink.Of(0xdb9500));
            ink.Box(length - 32f, -11f, 15f, 16f, Ink.Of(0xc3cad2)); ink.Box(length - 32f, 5f, 15f, 6f, Ink.Of(0x8f99a5));
            // The rubber at its end says whose it is
            ink.Box(length - 17f, -11f, 14f, 22f, Pens[g.Drawer]); ink.Dot(new Vector2(length - 3f, 0f), 7f, 10.6f, Pens[g.Drawer]);
            ink.Alpha = 1f;
        }

        /// <summary>For the menu: only a runner, or only a pencil.</summary>
        public void Alone(Game g, bool pencil) { ink.Clear(); if (pencil) Pencil(g, Vector2.zero); else Runs(g, false); ink.Home(); }
        /// <summary>For the menu: everything but those two.</summary>
        public void Empty(Game g) { ink.Clear(); Table(); ink.Home(); ink.Haze(0f, 0f, Sheet.W, Sheet.H, 20f, Shade); Printed(g.Sheet); foreach (var k in g.Strokes) Pencilled(k); }
    }
}
