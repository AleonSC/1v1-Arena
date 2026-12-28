using System.Collections.Generic;
using UnityEngine;

namespace Belt.Sim
{
    public enum Ev { Grab, Drop, Turn, Unwrap, File, Bin, Throw, Arrive, NotYet, Missed, Tool, Swap, Wrap, Reverse, Soon, Change, Stop, Box, Total, Count }

    /// <summary>N: which way out, which tool or which word, as fits. At: on that player's own station.</summary>
    public struct Event { public Ev Kind; public int Who, N; public float X, Z; }

    public enum Tool { None, Swap, Wrap, Reverse, Count }

    /// <summary>What a player's hand does: where it is, and what is held down.</summary>
    public struct Stick
    {
        public const int Take = 1, Turn = 2, Throw = 4, Use = 8;
        public float X, Z;
        public int Held;
    }

    /// <summary>What an item is up to. Over: on its way to the other belt. Away: on its way out on a side belt.</summary>
    public enum Is { None, Belt, Held, Drop, Away, Over, Fall }

    public struct Item
    {
        public Is State;
        public int Kind, To, Id;
        public bool Wrapped, Back, Shaky, Sent;
        /// <summary>T: since it started what it's doing. Turned: since it was last turned over.</summary>
        public float X, Y, Z, T, FromX, FromY, FromZ, Turned;
    }

    /// <summary>One player's station.</summary>
    public sealed class Side
    {
        public const int Most = 18, Shows = 6;
        public readonly Item[] Items = new Item[Most];
        public Stick Hand;
        public int Was, Holding = -1;
        /// <summary>How far the belt has run, and when the next thing comes.</summary>
        public float Run, Next, Speed;
        public int Came;
        public readonly int[] Words = new int[Place.Signs];
        /// <summary>Since each sign last turned over.</summary>
        public readonly float[] Flipped = new float[Place.Signs];
        public float Wait, Reverse;
        public int Wraps, Streak, Earned;
        public readonly int[] Tools = new int[Rules.Holds];

        // Nobody is told any of this before the end
        public readonly int[] Good = new int[Place.Outs], Bad = new int[Place.Outs];
        /// <summary>The last few wrong ones in each: what, and under which word.</summary>
        public readonly int[] Wrong = new int[Place.Outs * Shows], Under = new int[Place.Outs * Shows];
        /// <summary>Trash of theirs that the other one took for something good.</summary>
        public int Fooled, Missed;

        public int Right => Good[0] + Good[1] + Good[2] + Good[3];
        public int Off => Bad[0] + Bad[1] + Bad[2] + Bad[3];
        public int Score => Right - Off + Fooled;
    }

    /// <summary>
    /// The whole game: two stations, each with its own belt. Things come along, hands put them somewhere, and it is judged as it is let
    /// go. Nobody hears how until the boxes are opened. Runs 60 steps a second, and the same steps always give the same game.
    /// </summary>
    public sealed class Sorting
    {
        public readonly int Seed;
        public readonly Side[] S = { new Side(), new Side() };
        public readonly List<Event> Events = new List<Event>();
        public int Tick;
        /// <summary>The three words that hang there, whichever way round, and how often one has changed.</summary>
        readonly int[] words = new int[Place.Signs];
        public int Changes { get; private set; }

        public Sorting(int seed)
        {
            Seed = seed;
            for (int k = 0; k < Place.Signs; k++) words[k] = Pick(k, 100 + k, Things.Plainly);
            foreach (var s in S)
            {
                for (int k = 0; k < Place.Signs; k++) { s.Words[k] = words[k]; s.Flipped[k] = 9f; }
                s.Next = -1.2f; s.Hand.Z = 0.3f;
                // Something is under way already
                while (s.Next < 0f) { Put(s, Place.Mouth + s.Next + 0.7f); s.Next += Rules.Apart; }
            }
        }

        public float Time => Tick * Rules.Frame;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        public bool Over => Tick >= (int)(Rules.Seconds / Rules.Frame);
        /// <summary>Since the belts stopped.</summary>
        public float After => Mathf.Max(0f, Time - Rules.Seconds);
        /// <summary>Which box is being opened: -1 before the first, 4 when it is about the total.</summary>
        public int Box => After < Rules.StopTakes ? -1 : Mathf.Min(Place.Outs, (int)((After - Rules.StopTakes) / Rules.BoxTakes));
        public float InBox => After - Rules.StopTakes - Mathf.Max(0, Box) * Rules.BoxTakes;
        public bool Done => After >= Rules.StopTakes + Place.Outs * Rules.BoxTakes + Rules.TotalTakes;
        /// <summary>Seconds until a sign changes, or something big.</summary>
        public float ToChange { get { float at = (Changes + 1) * Rules.SignEvery; return at < Rules.Seconds - 10f ? at - Time : 99f; } }

        public int Winner => S[0].Score != S[1].Score ? (S[0].Score > S[1].Score ? 0 : 1) : S[0].Right != S[1].Right ? (S[0].Right > S[1].Right ? 0 : 1) : -1;

        // ---------------------------------------------------------------- chance: always the same for the same question

        float Chance(int a, int b)
        {
            unchecked
            {
                uint h = (uint)Seed * 2654435761u + (uint)a * 2246822519u + (uint)b * 3266489917u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        /// <summary>A word that doesn't hang yet, for the kth place.</summary>
        int Pick(int k, int ask, int from, int before = -1)
        {
            int w = (int)(Chance(ask, 1) * from);
            while (true)
            {
                bool there = w == before;
                for (int i = 0; i < Place.Signs; i++) if (i != k && (Tick > 0 || i < k) && Same(words[i], w)) there = true;
                if (!there) return w;
                w = (w + 1) % from;
            }
        }

        /// <summary>Kitchen and food together would make half the answers a matter of taste.</summary>
        static bool Same(int a, int b) => a == b || a + b == 5 && a * b == 0;

        /// <summary>The words after the next change: which one goes, and what comes.</summary>
        void NextWord(out int place, out int word)
        {
            place = (int)(Chance(200 + Changes, 2) * Place.Signs);
            word = Pick(place, 300 + Changes, Things.Words, words[place]);
        }

        // ---------------------------------------------------------------- what comes

        /// <summary>Both get the same things in the same order, as long as their signs say the same.</summary>
        int Deal(int n, out bool back, out bool shaky)
        {
            float what = Chance(n, 11), which = Chance(n, 12);
            back = false; shaky = false;
            Sign now = Sign.None, then = Sign.None;
            int place = -1, word = -1;
            bool soon = ToChange < 6f;
            if (soon) NextWord(out place, out word);
            for (int k = 0; k < Place.Signs; k++) { now |= Things.Of(words[k]); then |= Things.Of(k == place ? word : words[k]); }
            if (n > 1 && what < Rules.Plain) return Things.Good + (int)(which * Things.Plain);
            if (n > 3 && what < Rules.Plain + Rules.Sly)
            {
                int from = Things.Good + Things.Plain;
                shaky = true; back = Chance(n, 13) < Rules.Honest;
                // One that could pass for something wanted
                int many = Things.All.Length - from, at = (int)(which * many);
                for (int i = 0; i < many; i++) { int k = from + (at + i) % many; if ((Things.All[Things.All[k].LooksLike].Fits & then) != 0) return k; }
                return from + at;
            }
            shaky = Chance(n, 14) < Rules.Decoys;
            // Every sign gets its share, then any thing that fits it. What comes just before a change has to fit after it too
            int sign = (int)(Chance(n, 15) * Place.Signs);
            Sign want = Things.Of(sign == place ? word : words[sign]);
            int first = (int)(which * Things.Good), poor = 0;
            for (int i = 0; i < Things.Good; i++)
            {
                int k = (first + i * 7) % Things.Good; // 26 and 7 have nothing in common: it gets to all of them
                if ((Things.All[k].Fits & want) == 0) continue;
                if (!soon || (Things.All[k].Fits & now) != 0) return k;
                poor = k;
            }
            return poor;
        }

        bool Put(Side s, float z)
        {
            for (int i = 0; i < Side.Most; i++)
            {
                if (s.Items[i].State != Is.None) continue;
                int kind = Deal(s.Came, out bool back, out bool shaky);
                s.Items[i] = new Item { State = Is.Belt, Kind = kind, Id = s.Came, Back = back, Shaky = shaky, Wrapped = s.Wraps > 0, X = (Chance(s.Came, 16) - 0.5f) * 0.24f, Y = Place.Top, Z = z, Turned = 9f };
                if (s.Wraps > 0) s.Wraps--;
                s.Came++;
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- a step

        void Say(Ev kind, int who, int n = 0, float x = 0f, float z = 0f) => Events.Add(new Event { Kind = kind, Who = who, N = n, X = x, Z = z });

        public void Step(Stick a, Stick b)
        {
            bool over = Over;
            int box = Box;
            Tick++;
            if (over)
            {
                if (Box != box) Say(Box == Place.Outs ? Ev.Total : Ev.Box, 0, Box);
                foreach (var s in S) Empty(s);
                S[0].Hand = Clamped(a); S[1].Hand = Clamped(b);
                return;
            }
            if (Over)
            {
                Say(Ev.Stop, 0);
                // Whatever is still in somebody's hand goes back
                foreach (var s in S) if (s.Holding >= 0) Release(s, -1);
                return;
            }
            Change();
            for (int p = 0; p < 2; p++) Roll(p);
            Hands(0, Clamped(a));
            Hands(1, Clamped(b));
        }

        /// <summary>Time is up: the belt runs off with whatever is still on it. That counts for nothing.</summary>
        void Empty(Side s)
        {
            s.Speed = Mathf.MoveTowards(s.Speed, Box < 0 ? 3.6f : 0f, Rules.Frame * 9f);
            s.Run += s.Speed * Rules.Frame;
            for (int i = 0; i < Side.Most; i++)
            {
                ref var it = ref s.Items[i];
                if (it.State == Is.Over || Box >= 0) it = default;
                if (it.State != Is.Belt) continue;
                it.Z -= s.Speed * Rules.Frame;
                if (it.Z < Place.End) { it.State = Is.Fall; it.T = 0f; }
            }
            Settle(s);
        }

        static Stick Clamped(Stick s)
        {
            s.X = Mathf.Clamp(s.X, -2.1f, 2.1f); s.Z = Mathf.Clamp(s.Z, -1.7f, 2.2f);
            return s;
        }

        void Change()
        {
            float before = ToChange;
            foreach (var s in S) for (int k = 0; k < Place.Signs; k++) s.Flipped[k] += Rules.Frame;
            if (before < Rules.SignWarns && before + Rules.Frame >= Rules.SignWarns) { NextWord(out int going, out _); Say(Ev.Soon, 0, words[going]); }
            if (before > 0f) return;
            NextWord(out int place, out int word);
            int old = words[place];
            words[place] = word;
            Changes++;
            foreach (var s in S) for (int k = 0; k < Place.Signs; k++) if (s.Words[k] == old) { s.Words[k] = word; s.Flipped[k] = 0f; }
            Say(Ev.Change, 0, old * 100 + word);
        }

        void Roll(int p)
        {
            var s = S[p];
            const float dt = Rules.Frame;
            s.Wait = Mathf.Max(0f, s.Wait - dt);
            s.Reverse = Mathf.Max(0f, s.Reverse - dt);
            float want = s.Reverse > 0f ? -Rules.ReverseSpeed : Mathf.Lerp(Rules.Slow, Rules.Fast, Time / Rules.Seconds);
            s.Speed = Mathf.MoveTowards(s.Speed, want, dt * 1.6f);
            s.Run += s.Speed * dt;
            if (s.Run >= s.Next && Put(s, Place.Mouth + 0.6f)) s.Next += Rules.Apart;
            for (int i = 0; i < Side.Most; i++)
            {
                ref var it = ref s.Items[i];
                if (it.State != Is.Belt) continue;
                it.Z -= s.Speed * dt;
                if (it.Z < Place.End) { it.State = Is.Fall; it.T = 0f; s.Missed++; Say(Ev.Missed, p, it.Kind, it.X, it.Z); }
            }
            Settle(s);
            for (int i = 0; i < Side.Most; i++)
            {
                // They make room for each other
                if (s.Items[i].State != Is.Belt) continue;
                for (int j = i + 1; j < Side.Most; j++)
                {
                    if (s.Items[j].State != Is.Belt) continue;
                    float off = s.Items[i].Z - s.Items[j].Z;
                    if (Mathf.Abs(off) >= Rules.Tight) continue;
                    float push = (off >= 0f ? 1f : -1f) * Mathf.Min(0.9f * dt, (Rules.Tight - Mathf.Abs(off)) * 0.5f);
                    s.Items[i].Z += push; s.Items[j].Z -= push;
                }
            }
            for (int i = 0; i < Side.Most; i++)
            {
                ref var it = ref s.Items[i];
                if (it.State != Is.Over || it.T < Rules.ThrowTakes) continue;
                // It lands on the other one's belt
                var o = S[1 - p];
                int free = -1;
                for (int k = 0; k < Side.Most; k++) if (o.Items[k].State == Is.None) { free = k; break; }
                if (free < 0) continue; // it hangs in the air for a moment until there's room
                it.State = Is.Belt; it.Sent = true; it.X = 0f; it.Y = Place.Top; it.Z = LandsAt; it.T = 0f;
                o.Items[free] = it;
                it = default;
                Say(Ev.Arrive, 1 - p, o.Items[free].Kind, 0f, LandsAt);
            }
        }

        public const float LandsAt = 1.55f;

        /// <summary>Whatever is on its way somewhere gets on with it.</summary>
        void Settle(Side s)
        {
            const float dt = Rules.Frame;
            for (int i = 0; i < Side.Most; i++)
            {
                ref var it = ref s.Items[i];
                if (it.State == Is.None) continue;
                it.T += dt; it.Turned += dt;
                float u = Mathf.Clamp01(it.T / Rules.DropTakes);
                switch (it.State)
                {
                    case Is.Drop:
                        float x = Place.OutX(it.To), z = Place.OutZ(it.To);
                        it.X = Mathf.Lerp(it.FromX, x, u); it.Z = Mathf.Lerp(it.FromZ, z, u);
                        it.Y = Mathf.Lerp(it.FromY, it.To == Place.Trash ? 0.25f : Place.Top, u * u);
                        if (u >= 1f) { it.State = it.To == Place.Trash ? Is.Fall : Is.Away; it.T = 0f; }
                        break;
                    case Is.Away:
                        it.X += (it.X < 0f ? -1f : 1f) * dt * 0.75f;
                        if (Mathf.Abs(it.X) > Place.Gone + 0.35f) it = default;
                        break;
                    case Is.Fall:
                        it.Y -= dt * (0.4f + it.T * 6f);
                        if (it.To != Place.Trash || it.Z < Place.End) it.Z -= dt * 0.35f;
                        if (it.T > 0.6f) it = default;
                        break;
                }
            }
        }

        // ---------------------------------------------------------------- hands

        /// <summary>What the hand would get hold of here, or -1.</summary>
        public static int Nearest(Side s, float x, float z)
        {
            int best = -1; float least = Rules.Reach * Rules.Reach;
            for (int i = 0; i < Side.Most; i++)
            {
                ref var it = ref s.Items[i];
                if (it.State != Is.Belt || it.Z > Place.Mouth) continue;
                float dx = it.X - x, dz = it.Z - z, far = dx * dx + dz * dz;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        void Hands(int p, Stick now)
        {
            var s = S[p];
            int fresh = now.Held & ~s.Was;
            s.Hand = now; s.Was = now.Held;

            if (s.Holding < 0 && (fresh & Stick.Take) != 0)
            {
                int i = Nearest(s, now.X, now.Z);
                if (i >= 0)
                {
                    ref var it = ref s.Items[i];
                    it.State = Is.Held; it.T = 0f; it.FromX = it.X; it.FromY = it.Y; it.FromZ = it.Z;
                    s.Holding = i;
                    Say(Ev.Grab, p, it.Kind, it.X, it.Z);
                }
            }
            if (s.Holding >= 0)
            {
                ref var it = ref s.Items[s.Holding];
                float u = 1f - Mathf.Exp(-Rules.Frame * 26f);
                it.X = Mathf.Lerp(it.X, now.X, u); it.Z = Mathf.Lerp(it.Z, now.Z, u); it.Y = Mathf.Lerp(it.Y, 0.42f, u * 0.6f);
            }
            if ((fresh & Stick.Turn) != 0)
            {
                int i = s.Holding >= 0 ? s.Holding : Nearest(s, now.X, now.Z);
                if (i >= 0)
                {
                    ref var it = ref s.Items[i];
                    if (it.Wrapped) { it.Wrapped = false; Say(Ev.Unwrap, p, it.Kind, it.X, it.Z); }
                    else { it.Back = !it.Back; it.Turned = 0f; Say(Ev.Turn, p, it.Kind, it.X, it.Z); }
                }
            }
            if ((fresh & Stick.Throw) != 0)
            {
                int i = s.Holding >= 0 ? s.Holding : Nearest(s, now.X, now.Z);
                if (i < 0) { }
                else if (s.Wait > 0f) Say(Ev.NotYet, p, 0, now.X, now.Z);
                else
                {
                    ref var it = ref s.Items[i];
                    it.State = Is.Over; it.T = 0f; it.FromX = it.X; it.FromY = it.Y; it.FromZ = it.Z;
                    it.Back = false; // it arrives with its best side up
                    s.Holding = -1; s.Wait = Rules.ThrowEvery;
                    Say(Ev.Throw, p, it.Kind, it.X, it.Z);
                }
            }
            if (s.Holding >= 0 && (now.Held & Stick.Take) == 0) Release(s, Place.At(now.X, now.Z));
            if ((fresh & Stick.Use) != 0) Use(p);
        }

        void Release(Side s, int to)
        {
            int p = s == S[0] ? 0 : 1;
            ref var it = ref s.Items[s.Holding];
            s.Holding = -1;
            it.T = 0f;
            if (to < 0)
            {
                it.State = Is.Belt; it.Y = Place.Top; it.X = Mathf.Clamp(it.X, -0.22f, 0.22f);
                it.Z = Mathf.Clamp(it.Z, Place.End + 0.2f, Place.Mouth);
                Say(Ev.Drop, p, it.Kind, it.X, it.Z);
                return;
            }
            it.State = Is.Drop; it.To = to; it.FromX = it.X; it.FromY = it.Y; it.FromZ = it.Z;
            Say(to == Place.Trash ? Ev.Bin : Ev.File, p, to, it.X, it.Z);
            Judge(s, S[1 - p], p, it, to);
        }

        void Judge(Side s, Side other, int p, Item it, int to)
        {
            int word = to == Place.Trash ? 0 : s.Words[to];
            if (Things.Right(it.Kind, to, word))
            {
                s.Good[to]++;
                if (++s.Streak < Rules.Row) return;
                s.Streak = 0;
                for (int k = 0; k < Rules.Holds; k++)
                {
                    if (s.Tools[k] != 0) continue;
                    // The same ones in the same order for both, each of the three once in three
                    int round = s.Earned / 3, at = (s.Earned % 3 + (int)(Chance(400 + round, 3) * 3)) % 3;
                    s.Tools[k] = 1 + (Chance(400 + round, 4) < 0.5f ? at : 2 - at);
                    s.Earned++;
                    Say(Ev.Tool, p, s.Tools[k]);
                    break;
                }
                return;
            }
            s.Streak = 0;
            int n = s.Bad[to]++ % Side.Shows + to * Side.Shows;
            s.Wrong[n] = it.Kind; s.Under[n] = word;
            if (it.Sent && Things.All[it.Kind].Trash) other.Fooled++;
        }

        void Use(int p)
        {
            var s = S[p]; var o = S[1 - p];
            int tool = s.Tools[0];
            if (tool == 0) { Say(Ev.NotYet, p, 1); return; }
            for (int k = 0; k + 1 < Rules.Holds; k++) s.Tools[k] = s.Tools[k + 1];
            s.Tools[Rules.Holds - 1] = 0;
            switch ((Tool)tool)
            {
                case Tool.Swap:
                    int a = (int)(Chance(Tick, 5) * 3), b = (a + 1) % 3;
                    int w = o.Words[a]; o.Words[a] = o.Words[b]; o.Words[b] = w;
                    o.Flipped[a] = o.Flipped[b] = 0f;
                    Say(Ev.Swap, p, a * 10 + b);
                    break;
                case Tool.Wrap: o.Wraps += Rules.Wraps; Say(Ev.Wrap, p); break;
                case Tool.Reverse: o.Reverse = Rules.ReverseFor; Say(Ev.Reverse, p); break;
            }
        }

        // ---------------------------------------------------------------- over the line

        const int PerItem = 13, PerSide = 20 + Rules.Holds + 2 * Place.Signs + 2 * Place.Outs + 2 * Place.Outs * Side.Shows + Side.Most * PerItem, Head = 3 + Place.Signs;
        public const int Size = Head + 2 * PerSide;

        public static int SeedOf(float[] d, int at) => (int)d[at];

        public void Save(float[] d, int at)
        {
            d[at++] = Seed; d[at++] = Tick; d[at++] = Changes;
            foreach (int w in words) d[at++] = w;
            foreach (var s in S)
            {
                int from = at;
                d[at++] = s.Hand.X; d[at++] = s.Hand.Z; d[at++] = s.Hand.Held; d[at++] = s.Was; d[at++] = s.Holding;
                d[at++] = s.Run; d[at++] = s.Next; d[at++] = s.Speed; d[at++] = s.Came; d[at++] = s.Wait; d[at++] = s.Reverse;
                d[at++] = s.Wraps; d[at++] = s.Streak; d[at++] = s.Earned; d[at++] = s.Fooled; d[at++] = s.Missed;
                foreach (int v in s.Tools) d[at++] = v;
                foreach (int v in s.Words) d[at++] = v;
                foreach (float v in s.Flipped) d[at++] = v;
                foreach (int v in s.Good) d[at++] = v;
                foreach (int v in s.Bad) d[at++] = v;
                foreach (int v in s.Wrong) d[at++] = v;
                foreach (int v in s.Under) d[at++] = v;
                foreach (var it in s.Items)
                {
                    d[at++] = (int)it.State; d[at++] = it.Kind; d[at++] = it.To; d[at++] = it.Id;
                    d[at++] = (it.Wrapped ? 1 : 0) + (it.Back ? 2 : 0) + (it.Shaky ? 4 : 0) + (it.Sent ? 8 : 0);
                    d[at++] = it.X; d[at++] = it.Y; d[at++] = it.Z; d[at++] = it.T; d[at++] = it.FromX; d[at++] = it.FromY; d[at++] = it.FromZ; d[at++] = it.Turned;
                }
                at = from + PerSide;
            }
        }

        /// <summary>False if it's from another game, or makes no sense.</summary>
        public bool Load(float[] d, int at)
        {
            if (d.Length < at + Size || (int)d[at] != Seed) return false;
            for (int i = at; i < at + Size; i++) if (float.IsNaN(d[i]) || float.IsInfinity(d[i])) return false;
            at++; Tick = (int)d[at++]; Changes = (int)d[at++];
            for (int k = 0; k < words.Length; k++) words[k] = In(d[at++], Things.Words);
            foreach (var s in S)
            {
                int from = at;
                s.Hand.X = d[at++]; s.Hand.Z = d[at++]; s.Hand.Held = (int)d[at++]; s.Was = (int)d[at++]; s.Holding = In(d[at++] + 1f, Side.Most + 1) - 1;
                s.Run = d[at++]; s.Next = d[at++]; s.Speed = d[at++]; s.Came = (int)d[at++]; s.Wait = d[at++]; s.Reverse = d[at++];
                s.Wraps = (int)d[at++]; s.Streak = (int)d[at++]; s.Earned = (int)d[at++]; s.Fooled = (int)d[at++]; s.Missed = (int)d[at++];
                for (int k = 0; k < s.Tools.Length; k++) s.Tools[k] = In(d[at++], (int)Tool.Count);
                for (int k = 0; k < s.Words.Length; k++) s.Words[k] = In(d[at++], Things.Words);
                for (int k = 0; k < s.Flipped.Length; k++) s.Flipped[k] = d[at++];
                for (int k = 0; k < s.Good.Length; k++) s.Good[k] = (int)d[at++];
                for (int k = 0; k < s.Bad.Length; k++) s.Bad[k] = (int)d[at++];
                for (int k = 0; k < s.Wrong.Length; k++) s.Wrong[k] = In(d[at++], Things.All.Length);
                for (int k = 0; k < s.Under.Length; k++) s.Under[k] = In(d[at++], Things.Words);
                for (int k = 0; k < Side.Most; k++)
                {
                    var it = new Item { State = (Is)In(d[at++], 7), Kind = In(d[at++], Things.All.Length), To = In(d[at++], Place.Outs), Id = (int)d[at++] };
                    int f = (int)d[at++];
                    it.Wrapped = (f & 1) != 0; it.Back = (f & 2) != 0; it.Shaky = (f & 4) != 0; it.Sent = (f & 8) != 0;
                    it.X = d[at++]; it.Y = d[at++]; it.Z = d[at++]; it.T = d[at++]; it.FromX = d[at++]; it.FromY = d[at++]; it.FromZ = d[at++]; it.Turned = d[at++];
                    s.Items[k] = it;
                }
                at = from + PerSide;
            }
            return true;
        }

        static int In(float v, int many) => Mathf.Clamp((int)v, 0, many - 1);
    }
}
