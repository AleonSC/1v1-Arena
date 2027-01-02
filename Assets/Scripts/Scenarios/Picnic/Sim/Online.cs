using System.Collections.Generic;
using UnityEngine;

namespace Picnic.Sim
{
    /// <summary>
    /// A game as numbers, for the joiner and whoever watches: everything that can be seen, and the last things that have happened. Whole
    /// numbers up to 24 bits go through a float as they are, so several small ones share one.
    /// </summary>
    public sealed partial class Game
    {
        /// <summary>So many of the last events go along each time, so that none is missed.</summary>
        const int Kept = 40;
        readonly Event[] log = new Event[Kept];
        int logged;
        long built = -1;

        /// <summary>Host: this has happened. It goes along from now on.</summary>
        public void Log(in Event e) => log[logged++ % Kept] = e;

        static float Spot(Vector2 v) => Mathf.RoundToInt(Mathf.Clamp01((v.x + 2f) / 16f) * 4095f) * 4096 + Mathf.RoundToInt(Mathf.Clamp01((v.y + 2f) / 16f) * 4095f);
        static Vector2 Spot(float f) { int i = Mathf.RoundToInt(f); return new Vector2((i >> 12) / 4095f * 16f - 2f, (i & 4095) / 4095f * 16f - 2f); }
        static int Part(float v, float most, int steps) => Mathf.RoundToInt(Mathf.Clamp01(v / most) * steps);

        public float[] Write()
        {
            var o = new List<float>(256) { Time, Pay, (Over ? 1 : 0) | Winner + 1 << 1 | Wave << 3 };
            foreach (var s in Sides)
            {
                o.Add(s.Sugar); o.Add(s.Income); o.Add(s.Squashed); o.Add(s.Stolen); o.Add(s.Tired);
                o.Add(s.Towers.Count | s.Bugs.Count << 8); o.Add(s.Food.Count | s.Slime.Count << 8);
                foreach (var t in s.Towers)
                {
                    o.Add((int)t.What | t.Level << 3 | Rules.Cell(t.C, t.R) << 5 | Part(t.Down, 5f, 255) << 12);
                    o.Add(t.Id); o.Add(t.Aim); o.Add(t.Paid | Part(t.Heat, 1f, 255) << 12);
                }
                foreach (var b in s.Bugs)
                {
                    o.Add(b.Id);
                    o.Add(Spot(b.At));
                    o.Add((int)b.What | b.From + 1 << 3 | (b.GoesHome ? 1 << 5 : 0) | Part(b.Health, b.Most, 255) << 6 | Part(b.Up, 1.25f, 63) << 14);
                    o.Add(Part(Mathf.Atan2(b.Way.y, b.Way.x) + Mathf.PI, 2f * Mathf.PI, 255) | Part(b.Hop + 0.5f, 1.5f, 255) << 8);
                }
                foreach (var f in s.Food) { o.Add((int)f.What | (int)f.At << 4 | f.Spot << 6 | f.Id << 11); o.Add(f.At == Lies.Ground ? Spot(f.Where) : f.At == Lies.Carried ? f.By : 0f); }
                foreach (var m in s.Slime) { o.Add(Spot(m.At)); o.Add(m.Till); }
            }
            o.Add(logged);
            for (int i = Mathf.Max(0, logged - Kept); i < logged; i++)
            {
                var e = log[i % Kept];
                o.Add((int)e.Kind | e.Side << 4 | e.What << 5 | e.N + 1 << 9); o.Add(e.Id); o.Add(Spot(e.At));
            }
            return o.ToArray();
        }

        /// <summary>When the host sent this.</summary>
        public static float When(float[] d) => d[0];

        /// <summary>Joiner: takes all of it over. What has happened since the last one is in Events.</summary>
        public bool Read(float[] d)
        {
            if (d == null || d.Length < 20) return false;
            int at = 0;
            float F() => d[at++];
            int I() => Mathf.RoundToInt(d[at++]);
            Time = F(); Pay = F();
            int all = I();
            Over = (all & 1) != 0; Winner = (all >> 1 & 3) - 1; Wave = all >> 3;
            foreach (var s in Sides)
            {
                s.Sugar = I(); s.Income = I(); s.Squashed = I(); s.Stolen = I(); s.Tired = F();
                int many = I(), more = I(), towers = many & 255, bugs = many >> 8, food = more & 255, slime = more >> 8;
                while (s.Towers.Count > towers) s.Towers.RemoveAt(s.Towers.Count - 1);
                System.Array.Clear(s.Full, 0, s.Full.Length);
                for (int i = 0; i < towers; i++)
                {
                    if (i == s.Towers.Count) s.Towers.Add(new Tower());
                    int a = I(), id = I();
                    // One that is taken away leaves no gap in the list, so each has to stay the same one.
                    if (s.Towers[i].Id != id) { int k = s.Towers.FindIndex(w => w.Id == id); if (k > i) { var w = s.Towers[k]; s.Towers[k] = s.Towers[i]; s.Towers[i] = w; } else s.Towers[i] = new Tower { Id = id }; }
                    var t = s.Towers[i];
                    t.What = (Tool)(a & 7); t.Level = a >> 3 & 3; t.C = (a >> 5 & 127) / Rules.Rows; t.R = (a >> 5 & 127) % Rules.Rows; t.Down = (a >> 12) / 255f * 5f;
                    t.Aim = I();
                    int p = I();
                    t.Paid = p & 4095; t.Heat = (p >> 12) / 255f;
                    s.Full[Rules.Cell(t.C, t.R)] = true;
                }
                s.Bugs.Clear();
                for (int i = 0; i < bugs; i++)
                {
                    var b = new Bug { Id = I(), At = Spot(F()) };
                    int a = I(), w = I();
                    b.What = (Pest)(a & 7); b.From = (a >> 3 & 3) - 1; b.GoesHome = (a >> 5 & 1) != 0;
                    b.Most = 1f; b.Health = (a >> 6 & 255) / 255f; b.Up = (a >> 14) / 63f * 1.25f;
                    float way = (w & 255) / 255f * 2f * Mathf.PI - Mathf.PI;
                    b.Way = new Vector2(Mathf.Cos(way), Mathf.Sin(way)); b.Hop = (w >> 8) / 255f * 1.5f - 0.5f;
                    s.Bugs.Add(b);
                }
                s.Food.Clear();
                for (int i = 0; i < food; i++)
                {
                    int a = I();
                    var f = new Food { What = (Snack)(a & 15), At = (Lies)(a >> 4 & 3), Spot = a >> 6 & 31, Id = a >> 11 };
                    if (f.At == Lies.Ground) f.Where = Spot(F()); else f.By = I();
                    if (f.At == Lies.Carried) s.Bug(f.By)?.Has.Add(f);
                    s.Food.Add(f);
                }
                s.Slime.Clear();
                for (int i = 0; i < slime; i++) s.Slime.Add(new Slime { At = Spot(F()), Till = F() });
            }
            // The ways only have to be found again once something else stands there.
            long now = 17;
            foreach (var s in Sides) foreach (bool b in s.Full) now = unchecked(now * 31 + (b ? 1 : 2));
            if (now != built) { built = now; foreach (var s in Sides) s.Plan(); }

            int count = I(), from = Mathf.Max(0, count - Kept);
            for (int i = from; i < count; i++)
            {
                int a = I(), id = I();
                var e = new Event { Kind = (Ev)(a & 15), Side = (byte)(a >> 4 & 1), What = (byte)(a >> 5 & 15), N = (a >> 9) - 1, Id = id, At = Spot(F()) };
                if (i >= logged) Events.Add(e);
            }
            logged = count;
            return true;
        }
    }

    /// <summary>
    /// Joiner: plays what the host sends a moment late, so that there's nearly always one on either side to glide between.
    /// </summary>
    public sealed class Stream
    {
        const float Delay = 0.06f, Lost = 0.4f;
        readonly Queue<float[]> waiting = new Queue<float[]>();
        float clock, newest = -1f, was, now;
        /// <summary>Right before the next one is taken over.</summary>
        public System.Action Before;
        /// <summary>How far it is from the one before to the latest, 0 to 1.</summary>
        public float Blend => now > was ? Mathf.Clamp01((clock - was) / (now - was)) : 1f;

        public void Add(float[] data)
        {
            if (data == null || data.Length < 20) return;
            float t = Game.When(data);
            if (t <= newest && t > newest - 1f) return; // nothing new: it's paused, or over
            waiting.Enqueue((float[])data.Clone());
            newest = t;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Run(Game g, float dt)
        {
            if (waiting.Count == 0 && newest < 0f) return false;
            float target = newest - Delay;
            clock += dt;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest);
            while (waiting.Count > 0 && (now <= 0f || clock > now))
            {
                var d = waiting.Dequeue();
                Before?.Invoke();
                was = now; now = Mathf.Max(Game.When(d), 1e-4f);
                g.Read(d);
            }
            return true;
        }
    }
}
