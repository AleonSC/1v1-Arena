using System;
using Foresight;
using UnityEngine;

namespace Tapes.Sim
{
    /// <summary>What somebody looks like in one step.</summary>
    public struct Frame
    {
        public Vector3 At, Vel;
        /// <summary>Radians.</summary>
        public float Yaw, Stride;
        public Mode Mode;
        public float Since, Flip;
        public int Side;
        public Kind FlipKind;
        /// <summary>Of a vault or a climb: how long it takes, and how high it is.</summary>
        public float Long, High;

        public float Speed => Mathf.Sqrt(Vel.x * Vel.x + Vel.z * Vel.z);

        /// <summary>Between two steps.</summary>
        public static Frame Between(in Frame a, in Frame b, float t)
        {
            var f = b;
            if ((a.At - b.At).sqrMagnitude > 1f) return f; // a cut
            f.At = Vector3.Lerp(a.At, b.At, t); f.Vel = Vector3.Lerp(a.Vel, b.Vel, t);
            f.Yaw = a.Yaw + Runner.Turned(b.Yaw - a.Yaw) * t; f.Stride = a.Stride + Runner.Turned(b.Stride - a.Stride) * t;
            if (a.Mode == b.Mode && b.Since >= a.Since) f.Since = Mathf.Lerp(a.Since, b.Since, t);
            if (a.Flip >= 0f && b.Flip >= a.Flip) f.Flip = Mathf.Lerp(a.Flip, b.Flip, t);
            return f;
        }
    }

    public enum Grade { None, Perfect, Good, Sloppy, Missed }

    /// <summary>A move on a tape.</summary>
    public struct Move
    {
        public Kind Kind;
        public int Step;
        public Vector3 At;
        /// <summary>It was in the picture: then it says so on a worn tape.</summary>
        public bool Filmed;
        /// <summary>How well it was copied.</summary>
        public Grade Grade;
        public float T => Step * Rules.Frame;
    }

    /// <summary>
    /// A recording: one frame a step, and the moves in it. Everything on it fits into a few whole numbers, and is only ever read from
    /// those, so both machines have the same tape. Both write it down themselves; what one of them had to guess is put right bit by bit (Sync).
    /// </summary>
    public sealed class Reel
    {
        /// <summary>The longest a tape can get, in steps: it goes on until they are back on their feet.</summary>
        public const int Longest = 60 * 18, Most = 24;
        /// <summary>How many of the frames go over the line with every word.</summary>
        const int Some = 8, Each = 4;

        readonly int[] film = new int[Longest * Each];
        public int Length;
        public readonly Move[] Moves = new Move[Most];
        public int Count;
        public bool Bailed;
        int next;

        public void Clear() { Length = Count = next = 0; Bailed = false; Array.Clear(Moves, 0, Most); }
        public float Seconds => Length * Rules.Frame;
        public bool Good => !Bailed && Count >= Rules.Fewest;

        static int Whole(float v, float low, float high, int bits) => Mathf.RoundToInt(Mathf.Clamp01((v - low) / (high - low)) * ((1 << bits) - 1));
        static float Real(int v, float low, float high, int bits) => low + (high - low) * (v & (1 << bits) - 1) / ((1 << bits) - 1);
        static int Round(float a, int bits) => Mathf.RoundToInt(Mathf.Repeat(a, Mathf.PI * 2f) / (Mathf.PI * 2f) * (1 << bits)) & (1 << bits) - 1;
        const float X = 24f, Y = 10.23f;

        public void Write(int i, in Frame f)
        {
            if (i < 0 || i >= Longest) return;
            int k = i * Each;
            film[k] = Whole(f.At.x, -X, X, 14) | Whole(f.At.y, 0f, Y, 10) << 14;
            film[k + 1] = Whole(f.At.z, -X, X, 14) | Round(f.Yaw, 8) << 14 | f.Side + 1 << 22;
            film[k + 2] = (int)f.Mode | Mathf.Min(127, Mathf.RoundToInt(f.Since / Rules.Frame)) << 4 | Round(f.Stride, 6) << 11
                | (f.Flip < 0f ? 0 : 1 + Whole(f.Flip, 0f, 1f, 4)) << 17 | (f.FlipKind < Kind.FrontFlip ? 0 : f.FlipKind - Kind.FrontFlip) << 22;
            film[k + 3] = Mathf.Clamp(Mathf.RoundToInt(f.Long / Rules.Frame), 0, 127) | Whole(f.High, 0f, 6.3f, 6) << 7;
        }

        Vector3 Spot(int i) { int k = Mathf.Clamp(i, 0, Mathf.Max(0, Length - 1)) * Each; return new Vector3(Real(film[k], -X, X, 14), Real(film[k] >> 14, 0f, Y, 10), Real(film[k + 1], -X, X, 14)); }

        public Frame At(int i)
        {
            i = Mathf.Clamp(i, 0, Mathf.Max(0, Length - 1));
            int k = i * Each, b = film[k + 1], c = film[k + 2], d = film[k + 3], flip = c >> 17 & 31;
            int from = Mathf.Max(0, i - 2), to = Mathf.Min(Length - 1, i + 2);
            return new Frame
            {
                At = Spot(i), Vel = to > from ? (Spot(to) - Spot(from)) / ((to - from) * Rules.Frame) : Vector3.zero,
                Yaw = Runner.Turned((b >> 14 & 255) * Mathf.PI * 2f / 256f), Side = (b >> 22 & 3) - 1,
                Mode = (Mode)Mathf.Min(c & 15, (int)Mode.Bail), Since = (c >> 4 & 127) * Rules.Frame, Stride = (c >> 11 & 63) * Mathf.PI * 2f / 64f,
                Flip = flip == 0 ? -1f : Mathf.Min(1f, (flip - 1) / 15f), FlipKind = Kind.FrontFlip + Mathf.Min(2, c >> 22 & 3), Long = (d & 127) * Rules.Frame, High = Real(d >> 7, 0f, 6.3f, 6),
            };
        }

        /// <summary>At so many seconds, between two frames.</summary>
        public Frame Play(float t)
        {
            float at = Mathf.Clamp(t / Rules.Frame, 0f, Mathf.Max(0, Length - 1));
            int i = (int)at;
            return Frame.Between(At(i), At(i + 1), at - i);
        }

        /// <summary>One more frame, and what they did in it. The number of the first new move, or -1.</summary>
        public int Add(Runner r)
        {
            int first = -1;
            foreach (var e in r.Events)
            {
                // Over and over the same on one spot is one move
                bool again = Count >= Most;
                for (int i = 0; i < Count && !again; i++)
                {
                    float x = Moves[i].At.x - e.At.x, z = Moves[i].At.z - e.At.z;
                    again = Moves[i].Kind == e.Kind && (e.Step - Moves[i].Step) * Rules.Frame < 1.6f && x * x + z * z < 9f;
                }
                if (again) continue;
                int at = Count++;
                for (; at > 0 && Moves[at - 1].Step > e.Step; at--) Moves[at] = Moves[at - 1]; // a gap began a while ago
                Moves[at] = new Move { Kind = e.Kind, Step = e.Step, At = Neat(e.At) };
                if (first < 0) first = at;
            }
            Bailed |= r.Bailed;
            if (Length < Longest) Write(Length++, r.Frame);
            return first;
        }

        static Vector3 Neat(Vector3 v) => new Vector3(Real(Whole(v.x, -X, X, 12), -X, X, 12), Real(Whole(v.y, 0f, 9.45f, 6), 0f, 9.45f, 6), Real(Whole(v.z, -X, X, 12), -X, X, 12));

        /// <summary>
        /// Where to join in again after move i: on their feet, and in time for the move that comes with it. All moves before that one are gone.
        /// </summary>
        public (int Move, int Step) After(int i)
        {
            for (int n = i + 1; n <= Count; n++)
            {
                int to = n < Count ? Moves[n].Step - 12 : Length - 1;
                for (int f = Moves[n - 1].Step + 1; f <= to && f < Length; f++) if ((film[f * Each + 2] & 15) == (int)Mode.Run && (film[f * Each + 2] >> 4 & 127) > 3) return (n, f);
            }
            return (Count, Mathf.Max(0, Length - 1));
        }

        public void Sync(Tape t)
        {
            int what = Length | Count << 11 | (Bailed ? 1 << 17 : 0);
            t.Do(ref what); t.Do(ref next);
            Length = Mathf.Clamp(what & 2047, 0, Longest); Count = Mathf.Clamp(what >> 11 & 63, 0, Most); Bailed = (what >> 17 & 1) != 0;
            for (int i = 0; i < Most; i++)
            {
                if (i >= Count) { Moves[i] = default; continue; }
                var m = Moves[i];
                int a = Whole(m.At.x, -X, X, 12) | Whole(m.At.z, -X, X, 12) << 12, b = (int)m.Kind | m.Step << 4 | (m.Filmed ? 1 << 15 : 0) | (int)m.Grade << 16;
                float y = m.At.y;
                t.Do(ref a); t.Do(ref b); t.Do(ref y);
                m.At = new Vector3(Real(a, -X, X, 12), y, Real(a >> 12, -X, X, 12));
                m.Kind = (Kind)Mathf.Min(b & 15, (int)Kind.WallFlip); m.Step = b >> 4 & 2047; m.Filmed = (b >> 15 & 1) != 0; m.Grade = (Grade)Mathf.Min(b >> 16 & 7, (int)Grade.Missed);
                Moves[i] = m;
            }
            // The next few frames, round and round
            if (next >= Length || next < 0) next = 0;
            for (int i = 0; i < Some; i++)
                for (int k = 0; k < Each; k++) t.Do(ref film[(next + i) * Each % film.Length + k]);
            next += Some;
        }
    }

    /// <summary>How close somebody comes to a tape.</summary>
    public sealed class Copy
    {
        const float Dt = Rules.Frame, Behind0 = Rules.Lead * 0.5f;
        readonly Reel reel;
        /// <summary>How long they've been at it, how far behind the tape they are, and how close to its line they stayed.</summary>
        public int Step, Watched;
        public float Behind, Line;
        /// <summary>Which moves were graded in the last step, one bit each.</summary>
        public int News;

        public Copy(Reel reel) { this.reel = reel; }

        public void Clear() { Step = Watched = News = 0; Behind = Line = 0f; for (int i = 0; i < reel.Count; i++) reel.Moves[i].Grade = Grade.None; }

        public int Next { get { int i = 0; while (i < reel.Count && reel.Moves[i].Grade != Grade.None) i++; return i; } }
        /// <summary>Where on the tape they should be.</summary>
        public float Now => Step * Dt - Behind;

        public void Give(int i, Grade g) { reel.Moves[i].Grade = g; News |= 1 << i; }

        void Hit(in Made e)
        {
            var m = reel.Moves;
            int next = Next, best = -1; float near = Rules.NearAny;
            for (int i = next; i < reel.Count && i < next + 4; i++)
            {
                float x = m[i].At.x - e.At.x, z = m[i].At.z - e.At.z, d = Mathf.Sqrt(x * x + z * z) + Mathf.Abs(m[i].At.y - e.At.y) * 0.6f;
                if (m[i].Grade == Grade.None && m[i].Kind == e.Kind && d < near && Mathf.Abs(Now - Rules.Lead - m[i].T) < 5f) { near = d; best = i; }
            }
            if (best < 0) return;
            // A gap only counts once they've landed, so what they do over it comes in first
            for (int i = next; i < best; i++) if (m[i].Grade == Grade.None && !(m[i].Kind == Kind.Gap && m[best].T - m[i].T < 1.2f)) Give(i, Grade.Missed);
            float late = e.Step * Dt - Behind - Behind0 - m[best].T, off = Mathf.Abs(late);
            Give(best, near <= Rules.NearPerfect && off <= Rules.TimePerfect ? Grade.Perfect : near <= Rules.NearGood && off <= Rules.TimeGood ? Grade.Good : Grade.Sloppy);
            if (late > 0.25f) Behind += late; // being late is paid for once
        }

        public void Go(Runner r)
        {
            Step = r.Step; Watched++;
            foreach (var e in r.Events) Hit(e);
            float d = 81f;
            int mid = Mathf.RoundToInt((Now - Behind0) / Dt);
            for (int k = -60; k <= 60; k += 6)
            {
                if (mid + k < 0 || mid + k >= reel.Length) continue;
                var f = reel.At(mid + k).At;
                float x = f.x - r.At.x, z = f.z - r.At.z, y = (f.y - r.At.y) * 0.6f;
                d = Mathf.Min(d, x * x + z * z + y * y);
            }
            Line += Mathf.Clamp01(1f - (Mathf.Sqrt(d) - 1f) / 3.5f);
            // Long gone: missed, and the tape waits for them at the next one
            int n = Next;
            if (n >= reel.Count || Now - reel.Moves[n].T <= 3.6f) return;
            Give(n, Grade.Missed);
            if (n + 1 < reel.Count) Behind += Mathf.Max(0f, Now - (reel.Moves[n + 1].T - 0.8f));
        }

        /// <summary>They give up on the next move, and join in again after it.</summary>
        public void Skip(Runner r)
        {
            if (reel.Count == 0) return;
            var (move, step) = reel.After(Mathf.Min(Next, reel.Count - 1));
            for (int i = 0; i < move; i++) if (reel.Moves[i].Grade == Grade.None) Give(i, Grade.Missed);
            var f = reel.At(step);
            r.Reset(f.At, f.Yaw, f.Vel);
            r.At.y = Yard.Floor(f.At.x, f.At.z, f.At.y + 0.1f);
            Behind = Step * Dt - step * Dt - Behind0;
        }

        public bool Done => Now > reel.Seconds + 1.2f || Next >= reel.Count && Now > reel.Seconds - 0.2f;

        /// <summary>In percent.</summary>
        public int Score
        {
            get
            {
                float all = 0f;
                for (int i = 0; i < reel.Count; i++) all += Rules.Points[(int)reel.Moves[i].Grade];
                return Mathf.RoundToInt(all / Mathf.Max(1, reel.Count) * Rules.Moves + (Watched > 0 ? Line / Watched : 0f) * 100f * (1f - Rules.Moves));
            }
        }

        public void Sync(Tape t) { t.Do(ref Step); t.Do(ref Watched); t.Do(ref Behind); t.Do(ref Line); }
    }
}
