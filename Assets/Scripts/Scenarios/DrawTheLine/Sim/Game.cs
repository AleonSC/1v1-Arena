using System.Collections.Generic;
using UnityEngine;

namespace Doodle.Sim
{
    public enum Kind { Wall, Hole, Mud }
    public enum Stage { Run, Flip, Swap, Done }
    /// <summary>What there is to see and hear. The first three are drawings, in the order of Kind.</summary>
    public enum Ev { Wall, Hole, Mud, Snap, Fall, Rub, Flip, Swap, Over }

    public struct Event { public Ev Kind; public Vector2 At; }

    /// <summary>What one player wants. Whoever runs uses Move (y is up) and Act for the eraser, whoever draws At and Act for the pencil.</summary>
    public struct Stick { public Vector2 Move, At; public bool Act; }

    /// <summary>Something in pencil.</summary>
    public sealed class Stroke
    {
        public Kind Kind;
        public float Age;
        /// <summary>How long a line it was when it was drawn, 0 to 1: the longer, the harder it is to rub out. What's left of it stays as firm.</summary>
        public float Firm;
        public List<Vector2> Points;
        public bool Counts => Age >= Rules.Dry(Kind);
        public float Left => Rules.Life(Kind) - Age;
    }

    /// <summary>
    /// Two players and one sheet of paper. One runs from the start to the folded corner, sheet after sheet, and the other draws walls, holes
    /// and tangles in the way. After a minute they swap. Red runs first, and Blue knows what there is to beat.
    /// </summary>
    public sealed class Game
    {
        /// <summary>How many strokes and points there can be: it all has to fit in a message.</summary>
        public const int MostStrokes = 40, MostPoints = 700;
        /// <summary>How far apart the points of a stroke are.</summary>
        const float Apart = 5f;

        public readonly int Seed;
        readonly int[] pile;

        /// <summary>Who runs: 0 is Red. The other one draws.</summary>
        public int Runner;
        public int Drawer => 1 - Runner;
        public Stage Now;
        public float Wait, Left = Rules.Turn;
        public int Tick;
        /// <summary>Sheets done in this turn, and how far along this one: 0 to 1.</summary>
        public int Page;
        public float Best;
        /// <summary>What Red's turn was worth.</summary>
        public float First;

        public Vector2 Pos, Speed;
        public float Falling, Rubber = 100f;
        /// <summary>Seconds of rubbing that the next bit of pencil has already had.</summary>
        public float Worked;
        public bool Rubbing, Muddy, /* up against pencil that the eraser would get through */ Held;

        public Vector2 Pen = new Vector2(700f, 200f);
        public float Lead = 100f, Snapped;
        /// <summary>The pencil has to come off the paper before it can draw again.</summary>
        public bool Lock;
        public List<Vector2> Draft;
        float drafted;

        public List<Stroke> Strokes = new List<Stroke>();
        public readonly List<Event> Events = new List<Event>();
        /// <summary>Which hands the game last heard of: the joiner plays on with them.</summary>
        public readonly Stick[] Hands = new Stick[2];

        public Game(int seed) { Seed = seed; pile = Sheet.Pile(seed); Lay(); }

        public Sheet Sheet => Sheet.All[pile[Page % pile.Length]];
        public Sheet Next => Sheet.All[pile[(Page + 1) % pile.Length]];
        /// <summary>Sheets, to one decimal: what counts is what's on the screen.</summary>
        public float Score => Mathf.Floor((Page + Best) * 10f + 0.001f) / 10f;
        public float ScoreOf(int player) => player == Runner ? Score : player == 0 ? First : 0f;
        public bool Over => Now == Stage.Done;
        public int Winner => Mathf.Abs(ScoreOf(0) - ScoreOf(1)) < 0.05f ? -1 : ScoreOf(0) > ScoreOf(1) ? 0 : 1;

        void Say(Ev e, Vector2 at) => Events.Add(new Event { Kind = e, At = at });

        /// <summary>A fresh sheet.</summary>
        void Lay()
        {
            Strokes.Clear();
            Draft = null;
            Lock = true;
            Best = 0f;
            Pos = Sheet.Start; Speed = Vector2.zero;
            Falling = Worked = 0f; Rubbing = Muddy = Held = false;
        }

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            Hands[0] = a; Hands[1] = b;
            if (Over) return;
            Tick++;
            Stick run = Runner == 0 ? a : b, draw = Runner == 0 ? b : a;
            if (Now == Stage.Flip)
            {
                if ((Wait -= dt) > 0f) return;
                Page++; Now = Stage.Run;
                Lay();
                return;
            }
            if (Now == Stage.Swap)
            {
                if ((Wait -= dt) <= 0f) { Now = Stage.Run; Wait = 0f; }
                return;
            }

            Left -= dt;
            if (Left <= 0f) { EndTurn(); return; }
            MovePencil(draw, dt);

            for (int i = Strokes.Count - 1; i >= 0; i--) if ((Strokes[i].Age += dt) >= Rules.Life(Strokes[i].Kind)) Strokes.RemoveAt(i);
            MoveRunner(run, dt);
            if (Runner == 1 && Score > First + 0.05f) End(); // nothing left to beat
        }

        void EndTurn()
        {
            Left = 0f;
            if (Runner == 1) { End(); return; }
            First = Score;
            Runner = 1; Page = 0; Now = Stage.Swap; Wait = Rules.Swap; Left = Rules.Turn;
            Rubber = Lead = 100f; Snapped = 0f; Pen = new Vector2(700f, 200f);
            Lay();
            Say(Ev.Swap, Pos);
        }

        void End() { Now = Stage.Done; Draft = null; Speed = Vector2.zero; Say(Ev.Over, Pos); }

        // ---------------------------------------------------------------- the pencil

        void MovePencil(Stick s, float dt)
        {
            Pen = Vector2.MoveTowards(Pen, new Vector2(Mathf.Clamp(s.At.x, 0f, Sheet.W), Mathf.Clamp(s.At.y, 0f, Sheet.H)), Rules.PenSpeed * dt);
            Snapped = Mathf.Max(0f, Snapped - dt);
            if (!s.Act) { Lock = false; Finish(); }
            if (Draft == null) Lead = Mathf.Min(100f, Lead + Rules.LeadBack * dt);
            bool banned = Vector2.Distance(Pen, Sheet.Exit) < Rules.Clear || Vector2.Distance(Pen, Sheet.Start) < Rules.Clear;
            if (!s.Act || Lock || Snapped > 0f) return;
            if (Draft == null)
            {
                if (banned || Lead <= Rules.LeadTouch) return;
                Lead -= Rules.LeadTouch;
                Draft = new List<Vector2> { Pen };
                drafted = 0f;
            }
            Vector2 last = Draft[Draft.Count - 1];
            float l = Vector2.Distance(Pen, last);
            if (l >= Apart)
            {
                // A quick hand moves further than that in a sixtieth of a second
                int n = Mathf.Max(1, Mathf.RoundToInt(l / Apart));
                for (int i = 1; i <= n; i++) Draft.Add(Vector2.Lerp(last, Pen, i / (float)n));
                drafted += l;
                Lead = Mathf.Max(0f, Lead - l * Rules.Lead);
            }
            if (Falling <= 0f && Vector2.Distance(Pen, Pos) < Rules.SnapReach)
            {
                Draft = null; Snapped = Rules.Sharpen; Lock = true;
                Say(Ev.Snap, Pen);
            }
            else if (banned || Lead <= 0f || drafted > Rules.Longest) { Finish(); Lock = true; }
        }

        /// <summary>The pencil comes off the paper: what has it drawn?</summary>
        void Finish()
        {
            var d = Draft;
            Draft = null;
            if (d == null) return;
            float length = Shape.Length(d);
            if (length < 16f) { Lead = Mathf.Min(100f, Lead + Rules.LeadTouch); return; } // that was nothing
            var kind = Shape.Read(d);
            if (kind == Kind.Hole && Shape.Inside(Sheet.Start, d)) kind = Kind.Wall;
            if (kind == Kind.Hole)
            {
                int open = 0;
                for (int i = Strokes.Count - 1; i >= 0; i--) // the oldest one closes
                    if (Strokes[i].Kind == Kind.Hole && ++open >= Rules.Holes) Strokes[i].Age = Mathf.Max(Strokes[i].Age, Rules.HoleLife - 0.4f);
            }
            Strokes.Add(new Stroke { Kind = kind, Firm = Rules.Firm(length), Points = d });
            int all = 0;
            foreach (var s in Strokes) all += s.Points.Count;
            while (Strokes.Count > 1 && (Strokes.Count > MostStrokes - 6 || all > MostPoints - 80)) { all -= Strokes[0].Points.Count; Strokes.RemoveAt(0); }
            Say((Ev)kind, d[d.Count / 2]);
        }

        // ---------------------------------------------------------------- the runner

        void MoveRunner(Stick s, float dt)
        {
            if (!s.Act) Rubber = Mathf.Min(100f, Rubber + Rules.RubBack * dt);
            if (Falling > 0f)
            {
                Speed = Vector2.zero; Rubbing = Held = false;
                if ((Falling -= dt) <= 0f) { Falling = 0f; Pos = Sheet.Start; }
                return;
            }
            Rubbing = s.Act && Rubber > 0f;
            if (Rubbing) Rub(dt);

            Muddy = false;
            foreach (var k in Strokes)
                if (k.Kind == Kind.Mud) foreach (var p in k.Points) if ((p - Pos).sqrMagnitude < Rules.MudReach * Rules.MudReach) { Muddy = true; break; }

            Speed = Vector2.ClampMagnitude(new Vector2(s.Move.x, -s.Move.y), 1f) * (Rules.Speed * (Rubbing ? Rules.RubSlow : 1f) * (Muddy ? Rules.Mud : 1f));
            Pos += Speed * dt;
            Held = false;
            for (int n = 0; n < 2; n++)
            {
                foreach (var w in Sheet.Walls) for (int i = 1; i < w.Length; i++) Push(w[i - 1], w[i], 4f);
                foreach (var k in Strokes)
                    if (k.Kind == Kind.Wall && k.Counts) for (int i = 1; i < k.Points.Count; i++) if (Push(k.Points[i - 1], k.Points[i], 2f)) Held = true;
                Pos = new Vector2(Mathf.Clamp(Pos.x, Rules.Body, Sheet.W - Rules.Body), Mathf.Clamp(Pos.y, Rules.Body, Sheet.H - Rules.Body));
            }

            foreach (var k in Strokes)
                if (k.Kind == Kind.Hole && k.Counts && Shape.Inside(Pos, k.Points)) { Falling = Rules.Fall; Rubbing = false; Say(Ev.Fall, Pos); return; }

            float whole = Sheet.Bare.At(Sheet.Start);
            Best = Mathf.Min(0.99f, Mathf.Max(Best, 1f - Sheet.Bare.At(Pos) / whole));
            if (Vector2.Distance(Pos, Sheet.Exit) >= Rules.Exit) return;
            Draft = null; Best = 1f;
            Now = Stage.Flip; Wait = Rules.Flip;
            Say(Ev.Flip, Pos);
        }

        /// <summary>Nobody gets through a line.</summary>
        bool Push(Vector2 a, Vector2 b, float half)
        {
            Vector2 n = Shape.Near(Pos, a, b), d = Pos - n;
            float far = d.magnitude, least = Rules.Body + half;
            if (far >= least || far < 1e-5f) return false;
            Pos = n + d * (least / far);
            return true;
        }

        /// <summary>
        /// The closest bit of pencil goes first. It takes time, more for a firm line, and the eraser pays for every moment of it: one that's worn
        /// down only does what has come back, however often the button is pressed.
        /// </summary>
        void Rub(float dt)
        {
            if (!Closest(out int s, out int p)) { Worked = 0f; return; }
            float paid = Mathf.Min(Rubber, Rules.RubWear * dt);
            Rubber -= paid;
            Worked += paid / Rules.RubWear;
            bool gone = false;
            do
            {
                var k = Strokes[s];
                float takes = Rules.Rub(k.Kind, k.Firm);
                if (Worked < takes) break;
                Worked -= takes;
                gone = true;
                Strokes.RemoveAt(s);
                if (k.Kind == Kind.Hole) continue; // its rim is gone, so it closes
                void Keep(int from, int n) { if (n > 1 && Strokes.Count < MostStrokes) Strokes.Insert(s, new Stroke { Kind = k.Kind, Age = k.Age, Firm = k.Firm, Points = k.Points.GetRange(from, n) }); }
                Keep(p + 1, k.Points.Count - p - 1); Keep(0, p);
            }
            while (Closest(out s, out p));
            if (gone) Say(Ev.Rub, Pos);
        }

        /// <summary>What the eraser gets to first.</summary>
        bool Closest(out int stroke, out int point)
        {
            stroke = point = -1;
            float best = Rules.RubReach * Rules.RubReach;
            for (int s = 0; s < Strokes.Count; s++)
                for (int p = 0; p < Strokes[s].Points.Count; p++)
                {
                    float d = (Strokes[s].Points[p] - Pos).sqrMagnitude;
                    if (d < best) { best = d; stroke = s; point = p; }
                }
            return stroke >= 0;
        }

        // ---------------------------------------------------------------- for the other machine

        const int Header = 32, Each = 4;
        public const int Size = Header + MostStrokes * Each + MostPoints;

        // Two places in one number: quarters of a unit, which is still exact in a float
        static float Pack(Vector2 p) => Mathf.RoundToInt(Mathf.Clamp(p.x, 0f, 1000f) * 4f) + 4096 * Mathf.RoundToInt(Mathf.Clamp(p.y, 0f, 640f) * 4f);
        static Vector2 Unpack(float f) { int i = (int)f; return new Vector2((i & 4095) / 4f, (i >> 12) / 4f); }

        public static int SeedOf(float[] d, int at) => (int)d[at];

        public void Save(float[] d, int at)
        {
            int i = at;
            d[i++] = Seed; d[i++] = Runner; d[i++] = (int)Now; d[i++] = Wait; d[i++] = Left; d[i++] = Tick; d[i++] = Page; d[i++] = Best; d[i++] = First;
            d[i++] = Pos.x; d[i++] = Pos.y; d[i++] = Speed.x; d[i++] = Speed.y; d[i++] = Falling; d[i++] = Rubber; d[i++] = Worked;
            d[i++] = (Rubbing ? 1 : 0) + (Muddy ? 2 : 0) + (Held ? 4 : 0) + (Lock ? 8 : 0);
            d[i++] = Pen.x; d[i++] = Pen.y; d[i++] = Lead; d[i++] = Snapped; d[i++] = drafted;
            for (int p = 0; p < 2; p++) { d[i++] = Hands[p].Move.x; d[i++] = Hands[p].Move.y; d[i++] = Pack(Hands[p].At); d[i++] = Hands[p].Act ? 1f : 0f; }
            d[i++] = Strokes.Count; d[i] = Draft?.Count ?? 0;
            int head = at + Header, point = head + MostStrokes * Each, end = at + Size;
            for (i = head; i < end; i++) d[i] = 0f;
            void Put(List<Vector2> all) { foreach (var p in all) if (point < end) d[point++] = Pack(p); }
            if (Draft != null) Put(Draft);
            foreach (var s in Strokes) { d[head++] = (int)s.Kind; d[head++] = s.Age; d[head++] = s.Firm; d[head++] = s.Points.Count; Put(s.Points); }
        }

        /// <summary>False, and nothing has changed, if that isn't a game with this seed.</summary>
        public bool Load(float[] d, int at)
        {
            if (d.Length < at + Size || SeedOf(d, at) != Seed) return false;
            for (int k = at; k < at + Size; k++) if (float.IsNaN(d[k]) || float.IsInfinity(d[k])) return false;
            int strokes = (int)d[at + Header - 2], draft = (int)d[at + Header - 1], head = at + Header, point = head + MostStrokes * Each, end = at + Size, all = draft;
            if (strokes < 0 || strokes > MostStrokes || draft < 0) return false;
            for (int k = 0; k < strokes; k++) { int n = (int)d[head + k * Each + 3]; if (n < 0 || n > MostPoints) return false; all += n; }
            if (all > MostPoints) return false;

            int i = at + 1;
            Runner = Mathf.Clamp((int)d[i++], 0, 1); Now = (Stage)Mathf.Clamp((int)d[i++], 0, 3); Wait = d[i++]; Left = d[i++]; Tick = (int)d[i++]; Page = Mathf.Max(0, (int)d[i++]); Best = d[i++]; First = d[i++];
            Pos = new Vector2(d[i++], d[i++]); Speed = new Vector2(d[i++], d[i++]); Falling = d[i++]; Rubber = d[i++]; Worked = d[i++];
            int flags = (int)d[i++];
            Rubbing = (flags & 1) != 0; Muddy = (flags & 2) != 0; Held = (flags & 4) != 0; Lock = (flags & 8) != 0;
            Pen = new Vector2(d[i++], d[i++]); Lead = d[i++]; Snapped = d[i++]; drafted = d[i++];
            for (int p = 0; p < 2; p++) Hands[p] = new Stick { Move = new Vector2(d[i++], d[i++]), At = Unpack(d[i++]), Act = d[i++] != 0f };
            List<Vector2> Take(int n) { var l = new List<Vector2>(n); while (n-- > 0 && point < end) l.Add(Unpack(d[point++])); return l; }
            Draft = draft > 0 ? Take(draft) : null;
            Strokes = new List<Stroke>(strokes);
            for (int k = 0; k < strokes; k++, head += Each) Strokes.Add(new Stroke { Kind = (Kind)Mathf.Clamp((int)d[head], 0, 2), Age = d[head + 1], Firm = d[head + 2], Points = Take((int)d[head + 3]) });
            return true;
        }
    }
}
