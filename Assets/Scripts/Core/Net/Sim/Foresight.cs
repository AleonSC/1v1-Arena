using System.Collections.Generic;
using UnityEngine;

// Playing over a line. The host's game is the one that counts, but whoever joins can't wait for it: a car that turns a tenth of
// a second after the wheel can't be driven. So their machine runs the same game (Follower), as far ahead of the host's as it
// takes for what they press to arrive in time, and the host uses what they pressed in that very step (Hands). Both do the same
// then. Every word from the host replaces the joiner's game, which is run on from there to where it was. What the other player
// does can't be foreseen: that is put right then.
//
// What a game needs for it: steps of the same length, a Sync that everything in it goes through (Tape), Dice instead of
// System.Random, and what a player presses in one number (Press). Follow.cs has the rest of what most games need.
namespace Foresight
{
    /// <summary>A game that can go over the line.</summary>
    public interface IGame
    {
        /// <summary>How many steps it has taken. One more after every step, whatever happens.</summary>
        int Tick { get; }
        void Sync(Tape t);
    }

    /// <summary>What goes before the game in every word from the host.</summary>
    public struct Word
    {
        /// <summary>Which game this is, and whatever else has to be known before it can be read.</summary>
        public int Id, About;
        /// <summary>How fast the host's clock is running: 1 normally, 0 before the start, less in slow motion.</summary>
        public float Pace;
        /// <summary>Seconds that the host is past the latest step, and how many steps it takes at a time.</summary>
        public float Over;
        public int Stride;
        /// <summary>The start of the latest that the host has heard from the joiner (see Hands.Head).</summary>
        public int Step;
        public float Shift, Clock;

        public void Sync(Tape t)
        {
            t.Do(ref Id); t.Do(ref About); t.Do(ref Pace); t.Do(ref Over); t.Do(ref Stride); t.Do(ref Step); t.Do(ref Shift); t.Do(ref Clock);
        }

        /// <summary>The start of what the host sent, for a game that has to be built before the rest can be read.</summary>
        public static Word Of(float[] sent)
        {
            var tape = new Tape { Data = sent };
            tape.Start(false);
            var word = new Word();
            word.Sync(tape);
            return word;
        }
    }

    /// <summary>The host's side: what the joiner presses, kept for the step they pressed it in on their own screen.</summary>
    public sealed class Hands
    {
        /// <summary>From the joiner: which game this is about, the last step they have taken, how far they have shifted their clock, and that clock. Then what they pressed in the last few steps.</summary>
        public const int Head = 4, Kept = 24;
        const int Size = 256;

        readonly int id, about;
        readonly long taps;
        readonly bool wide;
        readonly long[] inputs = new long[Size];
        readonly int[] steps = new int[Size];
        readonly Tape tape = new Tape();
        long missed;
        int newest;
        float shift, clock;

        /// <summary>Steps that had to do without, because the line was slower than thought.</summary>
        public int Late { get; private set; }

        /// <param name="id">Another one for every game.</param>
        /// <param name="taps">The bits of what counts even if it was only pressed for a moment.</param>
        /// <param name="about">See Word.</param>
        /// <param name="wide">What is pressed takes more than 24 bits: up to 48.</param>
        public Hands(int id, long taps, int about = 0, bool wide = false) { this.id = id; this.taps = taps; this.about = about; this.wide = wide; }

        /// <summary>How long what the joiner sends is.</summary>
        public static int Long(bool wide) => Head + Kept * (wide ? 2 : 1);
        public static long Read(float[] d, int i, bool wide) => wide ? (long)d[Head + 2 * i] | (long)d[Head + 2 * i + 1] << 24 : (long)d[Head + i];
        public static void Write(float[] d, int i, bool wide, long input)
        {
            if (!wide) { d[Head + i] = input; return; }
            d[Head + 2 * i] = input & 0xFFFFFF;
            d[Head + 2 * i + 1] = input >> 24;
        }

        /// <param name="now">The latest step of the host's game.</param>
        public void Hear(float[] d, int now)
        {
            if (d == null || d.Length != Long(wide) || (int)d[0] != id) return;
            foreach (float f in d) if (float.IsNaN(f) || float.IsInfinity(f)) return;
            int latest = (int)d[1];
            clock = d[3];
            if (latest < newest || latest > now + Size - Kept) return;
            shift = d[2];
            for (int i = Kept - 1; i >= 0; i--)
            {
                int step = latest - i;
                if (step <= newest) continue;
                long input = Read(d, i, wide);
                if (step <= now) { missed |= input & taps; continue; } // Too late for that. But a tap still counts.
                inputs[step % Size] = input;
                steps[step % Size] = step;
            }
            newest = latest;
        }

        /// <summary>What they press in this step.</summary>
        /// <param name="otherwise">The latest there is, in case that isn't known yet.</param>
        public long For(int step, long otherwise)
        {
            bool known = steps[step % Size] == step;
            long input = (known ? inputs[step % Size] : otherwise) | missed;
            if (!known) Late++;
            missed = 0;
            return input;
        }

        /// <param name="over">Seconds since the latest step.</param>
        /// <param name="stride">How many steps are taken at a time.</param>
        public float[] Write(IGame game, float pace, float over, int stride)
        {
            tape.Start(true);
            new Word { Id = id, About = about, Pace = pace, Over = over, Stride = stride, Step = newest, Shift = shift, Clock = clock }.Sync(tape);
            game.Sync(tape);
            if (tape.Data.Length != tape.At) System.Array.Resize(ref tape.Data, tape.At);
            return tape.Data;
        }
    }

    /// <summary>The joiner's side: the same game, a little ahead of the host's. T: what the game calls something that happens.</summary>
    public abstract class Follower<T>
    {
        const int Size = 256;

        readonly float dt;
        readonly long taps;
        readonly bool wide, watching;
        /// <summary>In steps: how far it may run ahead of the host's last word before it waits, how early what is pressed should arrive, how far off it is put right at once, and how long something foreseen can still happen.</summary>
        readonly int mostAhead, early, far, patience;

        /// <summary>The host has said something.</summary>
        public bool Ready { get; private set; }
        /// <summary>See Word.</summary>
        public float Pace { get; private set; }
        public int About { get; private set; }
        /// <summary>How far it is from the step before to the latest, 0 to 1.</summary>
        public float Blend => leftover / dt;
        /// <summary>What there is to see and hear, each thing once, however often the game was run over it. Number n is at [n % length].</summary>
        public readonly T[] Events;
        public int EventCount { get; private set; }
        /// <summary>By how many steps it is ahead of the host's last word.</summary>
        public int Lead => Game.Tick - heard;

        struct Told
        {
            public T what;
            public int step;
            public bool again;
        }

        readonly long[] mine = new long[Size];
        readonly List<Told> told = new List<Told>(); // shown already, but not by the host's word
        readonly Tape tape = new Tape();
        float[] news;
        bool fresh, going;
        int id, heard, sure;
        long tapped;
        /// <summary>Seconds since the start, steps that the game has been moved on beyond that, and how many more it should be.</summary>
        float clock, shift, behind;
        float leftover;

        /// <param name="dt">Seconds a step.</param>
        /// <param name="taps">See Hands.</param>
        /// <param name="kept">How many of the latest events the game remembers.</param>
        /// <param name="wide">See Hands.</param>
        /// <param name="watching">Nobody here plays. Then it shows the host's game as it comes, and only makes up what is between two words.</param>
        protected Follower(float dt, long taps, int kept, bool wide = false, bool watching = false)
        {
            this.dt = dt; this.taps = taps; this.wide = wide; this.watching = watching;
            Events = new T[kept];
            mostAhead = Mathf.RoundToInt((watching ? 0.084f : 0.5f) / dt); early = Mathf.Max(1, Mathf.RoundToInt(0.016f / dt)); far = Mathf.RoundToInt(0.1f / dt); patience = Mathf.RoundToInt(1f / dt);
        }

        // ---- What each game does in its own way.

        protected abstract IGame Game { get; }
        /// <summary>The word is about another game: make that one, if it can't be read into the old.</summary>
        protected virtual void Begin(int id, int about) { }
        /// <summary>One step, with this pressed by the player here, and by the other one what they pressed last. Watching: by both.</summary>
        protected abstract void Step(long mine);
        /// <summary>The game is about to be replaced. Remember where everything is on screen.</summary>
        protected abstract void Mark();
        /// <summary>It has been. Whatever is somewhere else now should get there in a moment, not at once. another: it's a new game, so it does.</summary>
        protected abstract void Settle(bool another);
        /// <summary>A moment has gone by: this much is left of what Settle found.</summary>
        protected abstract void Fade(float left);
        /// <summary>How many things have happened in the game, and the latest of them.</summary>
        protected abstract int Count { get; }
        protected abstract T Happened(int n);
        /// <summary>Are these one and the same, once foreseen and once from the host?</summary>
        protected abstract bool Same(in T a, in T b);
        /// <summary>What is pressed in the next step, given what Run was told. For hands that take their clicks one by one.</summary>
        protected virtual long Press(long input) => input;
        /// <summary>Can this be shown before the host has said so?</summary>
        protected virtual bool Foreseen(in T what) => true;

        // ---- The same for all.

        public void Receive(float[] d)
        {
            if (d == null || d.Length < 40) return;
            foreach (float f in d) if (float.IsNaN(f) || float.IsInfinity(f)) return;
            if (news == null || news.Length != d.Length) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>For the host: see Hands. Nothing from whoever watches.</summary>
        public float[] Send()
        {
            if (!Ready || watching) return null;
            var d = new float[Hands.Long(wide)];
            int tick = Game.Tick;
            d[0] = id;
            d[1] = tick;
            d[2] = shift;
            d[3] = clock;
            for (int i = 0; i < Hands.Kept && i < tick; i++) Hands.Write(d, i, wide, mine[(tick - i) % Size]);
            return d;
        }

        /// <summary>One frame.</summary>
        /// <param name="input">What is pressed: exactly what the host will get.</param>
        public void Run(float time, long input)
        {
            clock += time;
            input |= tapped; // and what was tapped in a frame without a step
            tapped = input & taps;
            if (fresh) Take(input);
            if (!Ready) return;
            Fade(Mathf.Exp(-9f * time));
            if (Pace <= 0f) { tapped = 0; return; }

            // A touch faster or slower than real time, until what is pressed gets to the host when it should.
            time *= Pace;
            float was = Game.Tick + Blend;
            leftover += time * (1f + Mathf.Clamp(behind * 3.6f * dt, behind < -far ? -0.25f : -0.05f, 0.1f));
            for (; leftover >= dt; leftover -= dt)
            {
                if (Lead >= mostAhead) { leftover = 0f; break; } // the host has gone quiet
                mine[(Game.Tick + 1) % Size] = Press(input);
                tapped = 0;
                OneStep();
            }
            if (!watching) Shifted(Game.Tick + Blend - was - time / dt);
        }

        void Shifted(float by)
        {
            shift += by;
            behind -= by;
        }

        void OneStep()
        {
            int count = Count;
            Step(mine[(Game.Tick + 1) % Size]);
            Hear(count, false);
        }

        /// <summary>The host's word: how it was a moment ago. From there on it is played again, with what has been pressed since.</summary>
        void Take(long input)
        {
            fresh = false;
            tape.Data = news;
            tape.Start(false);
            var word = new Word();
            word.Sync(tape);
            bool another = !Ready || word.Id != id;
            if (another)
            {
                going = false;
                leftover = 0f;
                told.Clear();
                Begin(word.Id, word.About);
            }
            int was = another ? 0 : Game.Tick;
            if (!another) Mark();

            Game.Sync(tape);
            id = word.Id;
            About = word.About;
            Pace = word.Pace;
            Ready = true;
            heard = Game.Tick;
            for (int i = told.Count - 1; i >= 0; i--)
            {
                Told t = told[i];
                t.again = false;
                told[i] = t;
                if (t.step < was - patience) told.RemoveAt(i); // it never happened
            }
            if (!another) Hear(sure, true);
            sure = Count;

            int until = Mathf.Max(was, heard);
            if (watching) { }
            else if (Pace > 0f && !going)
            {
                // The start: straight to where it has to be. Nobody has moved yet.
                going = true;
                float there = word.Clock > 0f ? Mathf.Clamp(clock - word.Clock, 0f, 0.4f) : 0.1f;
                until = heard + Mathf.RoundToInt((there + word.Over) / dt) + word.Stride + early;
                shift = behind = 0f;
            }
            else if (Pace > 0f && word.Step > 0)
            {
                // Did what they pressed arrive in time? That was a moment ago: count what has been done about it since.
                float need = word.Stride + early - (word.Step - heard) - (shift - word.Shift);
                behind += (need - behind) * (need > behind ? 0.25f : 0.02f);
                if (behind > far) until = Mathf.Max(until, was + (int)behind);
                Shifted(until - was);
            }
            until = Mathf.Min(until, heard + mostAhead);
            for (int step = was + 1; step <= until; step++) mine[step % Size] = input;
            while (Game.Tick < until) OneStep();
            Settle(another);
        }

        /// <summary>Goes through what has happened since number `from`. The host's word is sure; what is foreseen may turn out otherwise.</summary>
        void Hear(int from, bool known)
        {
            for (int n = Mathf.Max(from, Count - Events.Length); n < Count; n++)
            {
                T e = Happened(n);
                if (known || !watching && Foreseen(e)) Tell(e, known);
            }
        }

        void Tell(in T e, bool known)
        {
            for (int i = 0; i < told.Count; i++)
            {
                Told t = told[i];
                if (t.again || !Same(t.what, e)) continue;
                t.again = true;
                if (known) told.RemoveAt(i); else told[i] = t;
                return;
            }
            Events[EventCount++ % Events.Length] = e;
            if (!known) told.Add(new Told { what = e, step = Game.Tick, again = true });
        }
    }
}
