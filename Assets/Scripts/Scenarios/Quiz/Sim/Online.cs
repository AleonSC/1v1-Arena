using System.Collections.Generic;
using UnityEngine;

namespace Quiz.Sim
{
    /// <summary>
    /// Everything it takes to draw and hear the show at one moment. The host copies it out of QuizSim; online, the joiner gets it as
    /// numbers, words and all.
    /// </summary>
    public sealed class QuizState
    {
        /// <summary>Total: since the round was built. Pace: how fast that goes by. Time: since the phase began. Clock: of the question.</summary>
        public float Total, Pace, Time, Clock;
        public int Seed, Round, Buzzer = -1, Turn = -1, Winner = -1;
        public Phase Phase;
        public Question Q = new Question();
        public readonly int[] Bolts = { Rules.Bolts, Rules.Bolts }, Dares = { Rules.Dares, Rules.Dares }, Verdict = new int[2];
        public readonly Way[] Picks = new Way[2];
        public readonly float[] Dials = new float[2];
        /// <summary>The latest things that happened: number n is at [n % QuizSim.Kept].</summary>
        public readonly Moment[] Moments = new Moment[QuizSim.Kept];
        public int MomentCount;

        /// <summary>Whether they can see what somebody has picked: not while the other still has to.</summary>
        public bool Open => Phase == Phase.Drums && Turn >= 0 || Phase >= Phase.Reveal;
        public bool Asking => Phase >= Phase.Ask && Phase <= Phase.Drums;
        /// <summary>How long is left to do something, 0 to 1. Below 0: nobody is waiting.</summary>
        public float Left => QuizSim.Limit(Phase) > 0f ? Mathf.Clamp01(1f - Time / QuizSim.Limit(Phase)) : -1f;

        public void Take(QuizSim s, int seed, float total, float pace)
        {
            Seed = seed; Total = total; Pace = pace; Time = s.Time; Clock = s.Clock; Round = s.Round; Buzzer = s.Buzzer; Turn = s.Turn; Winner = s.Winner; Phase = s.Phase; Q = s.Q;
            for (int i = 0; i < 2; i++) { Bolts[i] = s.Bolts[i]; Dares[i] = s.Dares[i]; Verdict[i] = s.Verdict[i]; Picks[i] = s.Picks[i]; Dials[i] = s.Dials[i]; }
            s.Moments.CopyTo(Moments, 0);
            MomentCount = s.MomentCount;
        }

        public void Blend(QuizState a, QuizState b, float t)
        {
            if (t >= 1f || a == b) a = b;
            Seed = b.Seed; Pace = b.Pace; Round = a.Round; Buzzer = a.Buzzer; Turn = a.Turn; Winner = a.Winner; Phase = a.Phase; Q = a.Q;
            Total = Mathf.Lerp(a.Total, b.Total, t);
            bool same = a.Phase == b.Phase && a.Round == b.Round;
            Time = same ? Mathf.Lerp(a.Time, b.Time, t) : a.Time + (b.Total - a.Total) * t;
            Clock = same ? Mathf.Lerp(a.Clock, b.Clock, t) : a.Clock;
            for (int i = 0; i < 2; i++)
            {
                Bolts[i] = a.Bolts[i]; Dares[i] = a.Dares[i]; Verdict[i] = a.Verdict[i]; Picks[i] = a.Picks[i];
                Dials[i] = same ? Mathf.Lerp(a.Dials[i], b.Dials[i], t) : a.Dials[i];
            }
            b.Moments.CopyTo(Moments, 0);
            MomentCount = b.MomentCount;
        }

        // ---------------------------------------------------------------- on the line

        readonly List<float> line = new List<float>(256);

        public float[] Write(float[] into)
        {
            line.Clear();
            line.Add(0f);
            line.Add(Total); line.Add(Pace); line.Add(Time); line.Add(Clock); line.Add(Seed); line.Add(Round);
            line.Add((int)Phase | Buzzer + 1 << 4 | Turn + 1 << 6 | Winner + 1 << 8);
            for (int i = 0; i < 2; i++) { line.Add(Bolts[i] | Dares[i] << 3 | Verdict[i] << 6 | (int)Picks[i] << 8); line.Add(Dials[i]); }
            line.Add(MomentCount);
            foreach (var m in Moments) line.Add((int)m.Kind | m.Who + 1 << 5 | m.What << 7);
            line.Add((int)Q.Sort | Q.Level << 2 | (int)Q.Right << 4 | (Q.Quick ? 1 : 0) << 7);
            line.Add(Q.Exact); line.Add(Q.Low); line.Add(Q.High);
            Packed.Write(Q.Topic, line); Packed.Write(Q.Ask, line);
            foreach (string s in Q.Answers) Packed.Write(s, line);
            line[0] = line.Count;
            if (into == null || into.Length != line.Count) into = new float[line.Count];
            line.CopyTo(into);
            return into;
        }

        static readonly int Fixed = 8 + 4 + 1 + QuizSim.Kept + 4;

        /// <summary>last: the update before this one. Most of the time it's the same question.</summary>
        public bool Read(float[] d, QuizState last)
        {
            if (d == null || d.Length < Fixed + 6 || d[0] != d.Length) return false;
            foreach (float f in d) if (float.IsNaN(f) || Mathf.Abs(f) > 16777216f) return false;
            int at = 1;
            Total = d[at++]; Pace = d[at++]; Time = d[at++]; Clock = d[at++]; Seed = (int)d[at++]; Round = (int)d[at++];
            int all = (int)d[at++];
            Phase = (Phase)Mathf.Min(all & 15, (int)Phase.Done); Buzzer = (all >> 4 & 3) - 1; Turn = (all >> 6 & 3) - 1; Winner = (all >> 8 & 3) - 1;
            if (Buzzer > 1 || Turn > 1 || Winner > 1) return false;
            for (int i = 0; i < 2; i++)
            {
                all = (int)d[at++];
                Bolts[i] = all & 7; Dares[i] = all >> 3 & 7; Verdict[i] = all >> 6 & 3; Picks[i] = (Way)Mathf.Min(all >> 8 & 7, 4); Dials[i] = d[at++];
            }
            MomentCount = (int)d[at++];
            for (int i = 0; i < Moments.Length; i++)
            {
                all = (int)d[at++];
                Moments[i] = new Moment { Kind = (Happening)Mathf.Min(all & 31, (int)Happening.Count - 1), Who = (all >> 5 & 3) - 1, What = all >> 7 };
            }
            if (last != null && last.Round == Round && last.Seed == Seed && last.Phase != Phase.Ready) { Q = last.Q; return true; }
            all = (int)d[at++];
            var q = new Question { Sort = (Sort)Mathf.Min(all & 3, 2), Level = Mathf.Clamp(all >> 2 & 3, 1, 3), Right = (Way)Mathf.Min(all >> 4 & 7, 4), Quick = (all >> 7 & 1) != 0, Exact = (int)d[at++], Low = (int)d[at++], High = (int)d[at++] };
            q.Topic = Packed.Read(d, ref at); q.Ask = Packed.Read(d, ref at);
            if (q.Topic == null || q.Ask == null) return false;
            for (int i = 0; i < 4; i++) if ((q.Answers[i] = Packed.Read(d, ref at)) == null) return false;
            Q = q;
            return true;
        }
    }

    /// <summary>Joiner: plays the host's updates back a moment late, so there is nearly always one on either side to glide between.</summary>
    public sealed class QuizStream
    {
        const float Delay = 0.05f, Lost = 0.3f;

        readonly QuizState[] ring = new QuizState[8];
        int count; // updates received; the newest is Back(0)
        float clock, since;

        public QuizStream() { for (int i = 0; i < ring.Length; i++) ring[i] = new QuizState(); }

        QuizState Back(int n) => ring[(count - 1 - n) % ring.Length];

        public void Add(float[] data)
        {
            var next = ring[count % ring.Length];
            if (!next.Read(data, count > 0 ? Back(0) : null)) return;
            if (count > 0 && next.Seed == Back(0).Seed && next.Total < Back(0).Total && next.Total > Back(0).Total - 1f) return; // it was overtaken
            count++;
            if (count > 1 && (next.Seed != Back(1).Seed || next.Total < Back(1).Total))
            {
                // A new round: forget the old one.
                ring[(count - 1) % ring.Length] = ring[0];
                ring[0] = next;
                count = 1;
            }
            if (count == 1) clock = next.Total;
            since = 0f;
        }

        /// <summary>False until something has arrived.</summary>
        public bool Sample(QuizState into, float dt)
        {
            if (count == 0) return false;
            var newest = Back(0);
            since += dt;
            float target = newest.Total + (since - Delay) * newest.Pace;
            clock += dt * newest.Pace;
            if (Mathf.Abs(target - clock) > Lost) clock = target;
            clock = Mathf.Min(Mathf.Lerp(clock, target, 1f - Mathf.Exp(-4f * dt)), newest.Total);
            int older = 1, most = Mathf.Min(count, ring.Length) - 1;
            while (older < most && Back(older).Total > clock) older++;
            if (most == 0) { into.Blend(newest, newest, 1f); return true; }
            QuizState a = Back(older), b = Back(older - 1);
            into.Blend(a, b, b.Total > a.Total ? Mathf.Clamp01((clock - a.Total) / (b.Total - a.Total)) : 1f);
            return true;
        }
    }
}
