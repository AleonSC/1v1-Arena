using System.Collections.Generic;

namespace Split.Sim
{
    /// <summary>
    /// The host's side of the line. Every snapshot brings what has happened in the last moments, each event many times over, so that it
    /// doesn't matter if one is lost; and now and then, or when something changes, the whole game as it is now.
    /// </summary>
    public sealed class Teller
    {
        /// <summary>For how long an event is told, and how often everything is if nothing happens. Seconds.</summary>
        const double Told = 1.5, Every = 0.5;
        readonly List<double> when = new List<double>();
        readonly List<float> all = new List<float>(2048);
        double whole = -9;
        float[] last;

        public float[] Write(Match m, double now)
        {
            all.Clear();
            all.Add((int)m.Phase); all.Add(m.Picks[0]); all.Add(m.Picks[1]); all.Add((m.Ready[0] ? 1 : 0) + (m.Ready[1] ? 2 : 0)); all.Add(m.Clock);
            var g = m.Game;
            if (g != null)
            {
                while (when.Count < g.Log.Count) when.Add(now);
                int first = when.Count;
                while (first > 0 && now - when[first - 1] < Told) first--;
                bool full = first < when.Count || now - whole >= Every;
                all.Add(when.Count); all.Add(first); all.Add(full ? 1 : 0);
                for (int i = first; i < when.Count; i++) Put(g.Log[i]);
                if (full) { whole = now; g.Write(all); }
            }
            if (last == null || last.Length != all.Count) last = new float[all.Count];
            all.CopyTo(last);
            return last;
        }

        void Put(Event e)
        {
            all.Add((int)e.What); all.Add(e.Id); all.Add(e.To); all.Add(e.A); all.Add(e.B); all.Add(e.C); all.Add(e.D); all.Add(e.E); all.Add(e.F);
            all.Add(e.More?.Length ?? 0);
            if (e.More != null) all.AddRange(e.More);
        }
    }

    /// <summary>The joiner's side, and that of whoever looks on.</summary>
    public sealed class Listener
    {
        public const int Head = 5;
        int have;

        public void Read(float[] d, Match m)
        {
            if (d == null || d.Length < Head) return;
            m.Phase = (Phase)(int)d[0];
            for (int s = 0; s < 2; s++) { m.Picks[s] = (int)d[1 + s]; m.Ready[s] = ((int)d[3] & 1 << s) != 0; }
            m.Clock = d[4];
            if (d.Length < Head + 3) return;
            int at = Head, many = (int)d[at++], first = (int)d[at++];
            bool full = d[at++] > 0.5f;
            var news = new List<Event>();
            for (int i = first; i < many; i++)
            {
                var e = new Event { What = (Ev)(int)d[at], Id = (int)d[at + 1], To = (int)d[at + 2], A = d[at + 3], B = d[at + 4], C = d[at + 5], D = d[at + 6], E = d[at + 7], F = d[at + 8] };
                int more = (int)d[at + 9];
                at += 10;
                if (more > 0) { e.More = new float[more]; System.Array.Copy(d, at, e.More, 0, more); at += more; }
                if (i >= have) news.Add(e);
            }
            bool gap = m.Game == null || first > have;
            if (gap && !full) return; // the next one that has everything
            if (m.Game == null) m.Game = new Game();
            if (gap && !(first == 0 && have == 0)) { m.Game.Log.Clear(); m.Gaps++; }
            else m.Game.Log.AddRange(news);
            have = many;
            if (full) m.Game.Read(d, at);
        }
    }
}
