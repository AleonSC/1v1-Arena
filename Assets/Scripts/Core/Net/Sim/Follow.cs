using UnityEngine;

// What most games that are played over a line need besides Foresight.cs: what a player presses in one number, the latest things
// that happened, and a Follower that also has the step before, for whoever draws it.
namespace Foresight
{
    /// <summary>
    /// What a player presses, in up to 48 bits. The same lines of code pack it and unpack it, like a Tape. Both machines have to
    /// play on with what comes out again, so what goes in is always unpacked before it is used.
    /// </summary>
    public struct Press
    {
        public long All;
        bool packing;
        int at;

        public static Press Packing() => new Press { packing = true };
        public static Press Unpacking(long all) => new Press { All = all };

        void Put(ref long v, int bits)
        {
            long most = (1L << bits) - 1;
            if (packing) All |= (v & most) << at; else v = All >> at & most;
            at += bits;
            if (at > 48) throw new System.InvalidOperationException("more than fits: " + at);
        }

        public void Do(ref bool v) { long b = v ? 1 : 0; Put(ref b, 1); v = b != 0; }

        /// <summary>From 0 up.</summary>
        public void Do(ref int v, int bits) { long b = Mathf.Clamp(v, 0, (1 << bits) - 1); Put(ref b, bits); v = (int)b; }

        /// <summary>Something between these two. Both of them, and the middle, come out exactly.</summary>
        public void Do(ref float v, float low, float high, int bits)
        {
            int most = (1 << bits) - 2;
            long b = float.IsNaN(v) ? most / 2 : Mathf.RoundToInt(Mathf.Clamp01((v - low) / (high - low)) * most);
            Put(ref b, bits);
            v = b * 2 == most ? (low + high) * 0.5f : Mathf.Lerp(low, high, b / (float)most);
        }

        /// <summary>A stick: each way from -1 to 1.</summary>
        public void Do(ref Vector2 v, int bits) { Do(ref v.x, -1f, 1f, bits); Do(ref v.y, -1f, 1f, bits); }

        /// <summary>Degrees, all the way round. They come out between -180 and 180.</summary>
        public void Turn(ref float degrees, int bits)
        {
            int round = 1 << bits;
            long b = float.IsNaN(degrees) ? 0 : Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / 360f * round) & round - 1;
            Put(ref b, bits);
            degrees = (b * 2 >= round ? b - round : b) * 360f / round;
        }
    }

    /// <summary>Something that happens in a game.</summary>
    public interface IMoment
    {
        void Sync(Tape t);
    }

    /// <summary>The latest of all that has ever happened. They go over the line with the game, several times each, in case a word gets lost.</summary>
    public sealed class Moments<T> where T : struct, IMoment
    {
        readonly T[] all;
        /// <summary>How many there have been.</summary>
        public int Count;
        public int Kept => all.Length;

        public Moments(int kept) { all = new T[kept]; }

        /// <summary>From the first one on: only the latest are still there.</summary>
        public T this[int n] => all[n % all.Length];
        public void Add(in T e) => all[Count++ % all.Length] = e;

        public void Sync(Tape t)
        {
            t.Do(ref Count);
            Count = Mathf.Max(0, Count);
            for (int i = 0; i < all.Length; i++) all[i].Sync(t);
        }
    }

    /// <summary>A game that remembers what happened in it.</summary>
    public interface ITold<T> : IGame where T : struct, IMoment
    {
        Moments<T> Moments { get; }
    }

    /// <summary>
    /// Whoever draws the game on the joiner's machine. It shows something between two steps: blend is how far from `before` to `now`.
    /// When the host's word puts something elsewhere, it shouldn't jump there. So before that comes Mark: remember what is on screen.
    /// After it, Settle: how far is that from where it should be now? And with every frame Fade: this much of it is left.
    /// </summary>
    public interface IPicture<in G>
    {
        void Mark(G before, G now, float blend);
        void Settle(G before, G now, float blend);
        void Fade(float left);
    }

    /// <summary>For a picture: how far something on screen still is from where the host's word has put it. Mark and Settle are told where it would be without that.</summary>
    public struct Slip
    {
        public Vector3 By;
        Vector3 shown;

        public void Mark(Vector3 at) => shown = at + By;
        /// <param name="far">From this far on it does jump: it is something else then, or somewhere else altogether.</param>
        public void Settle(Vector3 at, float far) { By = shown - at; if (By.sqrMagnitude > far * far) By = Vector3.zero; }
        public void Fade(float left) => By *= left;
    }

    /// <summary>The same for the way it is turned. By goes before that: By * turn.</summary>
    public struct Spin
    {
        Quaternion by, shown;
        bool on;
        public Quaternion By => on ? by : Quaternion.identity;

        public void Mark(Quaternion turn) => shown = By * turn;
        public void Settle(Quaternion turn) { on = Mathf.Abs(shown.x * turn.x + shown.y * turn.y + shown.z * turn.z + shown.w * turn.w) < 0.999999f; if (on) by = shown * Quaternion.Inverse(turn); }
        public void Fade(float left) { if (on) by = Quaternion.Slerp(Quaternion.identity, by, left); }
    }

    /// <summary>A Follower for a game that everything there is to draw can be read from.</summary>
    public abstract class Follower<G, T> : Follower<T> where G : class, ITold<T> where T : struct, IMoment
    {
        readonly Tape last = new Tape();
        G before;
        bool stale;

        public G Sim { get; private set; }
        /// <summary>How it was a step before.</summary>
        public G Before
        {
            get
            {
                if (stale) { stale = false; before.Sync(last.Start(false)); }
                return before;
            }
        }
        public IPicture<G> Picture;
        protected readonly bool Watching;

        protected Follower(float dt, long taps, int kept, bool wide, bool watching) : base(dt, taps, kept, wide, watching) { Watching = watching; }

        /// <summary>The same game as the host's, except that it knows it isn't the host's.</summary>
        protected abstract G New(int id, int about);
        /// <summary>One step. See Follower.Step.</summary>
        protected abstract void Step(G sim, long mine);

        protected sealed override IGame Game => Sim;
        protected sealed override int Count => Sim.Moments.Count;
        protected sealed override T Happened(int n) => Sim.Moments[n];
        protected sealed override void Begin(int id, int about) { Sim = New(id, about); before = New(id, about); }

        void Remember() { Sim.Sync(last.Start(true)); stale = true; }

        protected sealed override void Step(long mine)
        {
            Remember();
            Step(Sim, mine);
        }

        protected sealed override void Mark() => Picture?.Mark(Before, Sim, Blend);

        protected sealed override void Settle(bool another)
        {
            if (Lead == 0) Remember();
            if (another) Picture?.Fade(0f); else Picture?.Settle(Before, Sim, Blend);
        }

        protected sealed override void Fade(float left) => Picture?.Fade(left);
    }
}
