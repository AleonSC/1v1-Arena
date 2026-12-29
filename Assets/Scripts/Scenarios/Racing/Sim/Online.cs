using System.Collections.Generic;
using UnityEngine;

namespace Racing.Sim
{
    /// <summary>
    /// Playing over a line. The host's race is the one that counts, but whoever joins can't wait for it: at 400 km/h a car that
    /// turns a tenth of a second after the wheel can't be driven. So their machine runs the same race (Follower), as far ahead of the host's as
    /// it takes for what they press to arrive in time, and the host drives their car with what they pressed in that very
    /// step (Hands). Both cars do the same then. Every word from the host replaces the joiner's race, which is
    /// run on from there to where it was. What the rival does and what comes out of a box can't be foreseen: that is put right then.
    /// </summary>
    public static class Presses
    {
        /// <summary>From the joiner: which race this is about, the last step they have driven, how far they have shifted their clock, and that clock. Then what they pressed in the last few steps.</summary>
        public const int Head = 4, Kept = 24;

        /// <summary>What is pressed in one number. A float holds 24 bits exactly.</summary>
        public static float Pack(in CarInput input)
        {
            int steer = Mathf.RoundToInt(Mathf.Clamp(input.steer, -1f, 1f) * 127f) + 127;
            int gas = Mathf.RoundToInt(Mathf.Clamp01(input.throttle) * 31f), brake = Mathf.RoundToInt(Mathf.Clamp01(input.brake) * 31f);
            int buttons = (input.drift ? 1 : 0) + (input.boost ? 2 : 0) + (input.use ? 4 : 0) + (input.phase ? 8 : 0) + (input.scroll > 0 ? 16 : input.scroll < 0 ? 32 : 0);
            return steer | gas << 8 | brake << 13 | buttons << 18;
        }

        public static CarInput Unpack(float packed)
        {
            int bits = (int)packed, buttons = bits >> 18;
            return new CarInput
            {
                steer = Mathf.Clamp(((bits & 255) - 127) / 127f, -1f, 1f), throttle = (bits >> 8 & 31) / 31f, brake = (bits >> 13 & 31) / 31f,
                drift = (buttons & 1) != 0, boost = (buttons & 2) != 0, use = (buttons & 4) != 0, phase = (buttons & 8) != 0,
                scroll = (buttons & 16) != 0 ? 1 : (buttons & 32) != 0 ? -1 : 0,
            };
        }
    }

    /// <summary>What goes before the race in every word from the host.</summary>
    public struct Word
    {
        /// <summary>Which race this is.</summary>
        public int Race;
        /// <summary>How fast the host's clock is running: 1 normally, 0 on the grid, less in slow motion.</summary>
        public float Pace;
        /// <summary>Seconds that the host is past the latest step, and how many steps it takes at a time.</summary>
        public float Over;
        public int Stride;
        /// <summary>The start of the latest that the host has heard from the joiner (see Presses.Head).</summary>
        public int Step;
        public float Shift, Clock;

        public void Sync(Tape t)
        {
            t.Do(ref Race); t.Do(ref Pace); t.Do(ref Over); t.Do(ref Stride); t.Do(ref Step); t.Do(ref Shift); t.Do(ref Clock);
        }
    }

    /// <summary>The host's side: what the joiner presses, kept for the step they pressed it in on their own screen.</summary>
    public sealed class Hands
    {
        const int Size = 256;
        readonly int id;
        readonly CarInput[] inputs = new CarInput[Size];
        readonly int[] steps = new int[Size];
        readonly Tape tape = new Tape();
        CarInput missed;
        int newest;
        float shift, clock;

        /// <summary>Steps that had to do without, because the line was slower than thought.</summary>
        public int Late { get; private set; }

        /// <param name="id">Another one for every race.</param>
        public Hands(int id) { this.id = id; }

        /// <param name="now">The latest step of the host's race.</param>
        public void Hear(float[] d, int now)
        {
            if (d == null || d.Length != Presses.Head + Presses.Kept || (int)d[0] != id) return;
            foreach (float f in d) if (float.IsNaN(f) || float.IsInfinity(f)) return;
            int latest = (int)d[1];
            clock = d[3];
            if (latest < newest || latest > now + Size - Presses.Kept) return;
            shift = d[2];
            for (int i = Presses.Kept - 1; i >= 0; i--)
            {
                int step = latest - i;
                if (step <= newest) continue;
                CarInput input = Presses.Unpack(d[Presses.Head + i]);
                if (step > now)
                {
                    inputs[step % Size] = input;
                    steps[step % Size] = step;
                    continue;
                }
                // Too late for that. But a tap still counts.
                missed.use |= input.use;
                missed.phase |= input.phase;
                if (input.scroll != 0) missed.scroll = input.scroll;
            }
            newest = latest;
        }

        /// <summary>What they press in this step.</summary>
        /// <param name="otherwise">The latest there is, in case that isn't known yet.</param>
        public CarInput For(int step, CarInput otherwise)
        {
            bool known = steps[step % Size] == step;
            CarInput input = known ? inputs[step % Size] : otherwise;
            if (!known) Late++;
            input.use |= missed.use;
            input.phase |= missed.phase;
            if (input.scroll == 0) input.scroll = missed.scroll;
            missed = default;
            return input;
        }

        /// <param name="over">Seconds since the latest step.</param>
        /// <param name="stride">How many steps are taken at a time.</param>
        public float[] Write(Race race, float pace, float over, int stride)
        {
            tape.Start(true);
            new Word { Race = id, Pace = pace, Over = over, Stride = stride, Step = newest, Shift = shift, Clock = clock }.Sync(tape);
            race.Sync(tape);
            if (tape.Data.Length != tape.At) System.Array.Resize(ref tape.Data, tape.At);
            return tape.Data;
        }
    }

    /// <summary>The joiner's side: the same race, a little ahead of the host's.</summary>
    public sealed class Follower
    {
        /// <summary>How far it may run ahead of the host's last word before it waits, and how many steps early what is pressed should arrive.</summary>
        const int MostAhead = 60, Early = 2;
        const int Size = 256;

        public readonly Race Race;
        /// <summary>The host has said something.</summary>
        public bool Ready { get; private set; }
        /// <summary>See Word.</summary>
        public float Pace { get; private set; }
        /// <summary>How far it is from the step before to the latest, 0 to 1.</summary>
        public float Blend => leftover / Race.Dt;
        /// <summary>What there is to see and hear, each thing once, however often the race was run over it. Number n is at [n % Items.Kept].</summary>
        public readonly Moment[] Events = new Moment[Items.Kept];
        public int EventCount { get; private set; }
        /// <summary>By how many steps it is ahead of the host's last word.</summary>
        public int Lead => Race.Tick - heard;

        struct Told
        {
            public Moment what;
            public int step;
            public bool again;
        }

        readonly CarInput[] mine = new CarInput[Size], inputs = new CarInput[Race.Players];
        readonly CarPose[] before = new CarPose[Race.CarCount], slip = new CarPose[Race.CarCount];
        readonly bool[] inside = new bool[Race.CarCount];
        readonly List<Told> told = new List<Told>(); // shown already, but not by the host's word
        readonly Tape tape = new Tape();
        float[] news;
        bool fresh, going;
        int id, heard, sure;
        /// <summary>Seconds since the start, steps that the race has been moved on beyond that, and how many more it should be.</summary>
        float clock, shift, behind;
        float leftover;

        public Follower(Track track) { Race = new Race(track); }

        public void Receive(float[] d)
        {
            if (d == null || d.Length < 100) return;
            if (news == null || news.Length != d.Length) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>For the host: see Presses.</summary>
        public float[] Send()
        {
            if (!Ready) return null;
            var d = new float[Presses.Head + Presses.Kept];
            d[0] = id;
            d[1] = Race.Tick;
            d[2] = shift;
            d[3] = clock;
            for (int i = 0; i < Presses.Kept && i < Race.Tick; i++) d[Presses.Head + i] = Presses.Pack(mine[(Race.Tick - i) % Size]);
            return d;
        }

        /// <summary>One frame.</summary>
        public void Run(float dt, CarInput input)
        {
            clock += dt;
            input = Presses.Unpack(Presses.Pack(input)); // exactly what the host will get
            if (fresh) Take(input);
            if (!Ready) return;
            float keep = Mathf.Exp(-9f * dt);
            for (int i = 0; i < slip.Length; i++) { slip[i].progress *= keep; slip[i].x *= keep; slip[i].y *= keep; slip[i].yaw *= keep; }
            if (Pace <= 0) return;

            // A touch faster or slower than real time, until what is pressed gets to the host when it should.
            float was = Race.Tick + Blend, time = dt * Pace;
            leftover += time * (1 + Mathf.Clamp(behind * 0.03f, behind < -12f ? -0.25f : -0.05f, 0.1f));
            for (; leftover >= Race.Dt; leftover -= Race.Dt)
            {
                if (Lead >= MostAhead) { leftover = 0; break; } // the host has gone quiet
                mine[(Race.Tick + 1) % Size] = input;
                Step();
            }
            Shifted(Race.Tick + Blend - was - time / Race.Dt);
        }

        void Shifted(float by)
        {
            shift += by;
            behind -= by;
        }

        void Step()
        {
            inputs[0] = Race.Pressed(0); // as far as anyone knows
            inputs[1] = mine[(Race.Tick + 1) % Size];
            int count = Race.Items.EventCount;
            Race.Step(inputs);
            Hear(count, false);
        }

        /// <summary>The host's word: how it was a moment ago. From there on it is played again, with what has been pressed since.</summary>
        void Take(CarInput input)
        {
            fresh = false;
            tape.Data = news;
            tape.Start(false);
            var word = new Word();
            word.Sync(tape);
            bool first = !Ready || word.Race != id;
            if (first)
            {
                going = false;
                leftover = 0;
                told.Clear();
                System.Array.Clear(slip, 0, slip.Length);
            }
            int was = first ? 0 : Race.Tick;
            for (int i = 0; i < before.Length; i++)
            {
                Car car = Race.Cars[i];
                before[i] = Shown(i, CarPose.Lerp(car.previous, car.pose, Blend));
                inside[i] = car.Inside;
            }

            Race.Sync(tape);
            id = word.Race;
            Pace = word.Pace;
            Ready = true;
            heard = Race.Tick;
            for (int i = told.Count - 1; i >= 0; i--)
            {
                Told t = told[i];
                t.again = false;
                told[i] = t;
                if (t.step < was - 120) told.RemoveAt(i); // it never happened
            }
            if (!first) Hear(sure, true);
            sure = Race.Items.EventCount;

            int until = Mathf.Max(was, heard);
            if (Pace > 0 && !going)
            {
                // Off the grid: straight to where it has to be. Nobody has moved yet.
                going = true;
                float there = word.Clock > 0 ? Mathf.Clamp(clock - word.Clock, 0f, 0.4f) : 0.1f;
                until = heard + Mathf.RoundToInt((there + word.Over) / Race.Dt) + word.Stride + Early;
                shift = behind = 0;
            }
            else if (Pace > 0 && word.Step > 0)
            {
                // Did what they pressed arrive in time? That was a moment ago: count what has been done about it since.
                float need = word.Stride + Early - (word.Step - heard) - (shift - word.Shift);
                behind += (need - behind) * (need > behind ? 0.25f : 0.02f);
                if (behind > 12f) until = Mathf.Max(until, was + (int)behind);
                Shifted(until - was);
            }
            until = Mathf.Min(until, heard + MostAhead);
            for (int step = was + 1; step <= until; step++) mine[step % Size] = input;
            while (Race.Tick < until) Step();
            if (first) return;

            // Whatever is somewhere else than it was thought to be gets there in a moment, not at once.
            for (int i = 0; i < before.Length; i++)
            {
                Car car = Race.Cars[i];
                CarPose now = CarPose.Lerp(car.previous, car.pose, Blend), old = before[i];
                slip[i] = default;
                if (inside[i] != car.Inside) continue;
                Race.Track.Shift(ref old, now.lane);
                float on = old.progress - now.progress, across = old.x - now.x;
                if (Mathf.Abs(on) > 12f || Mathf.Abs(across) > 4f) continue;
                slip[i] = new CarPose { progress = on, x = across, y = old.y - now.y, yaw = Mathf.Repeat(old.yaw - now.yaw + Mathf.PI, Mathf.PI * 2) - Mathf.PI };
            }
        }

        /// <summary>Where to draw a car.</summary>
        public CarPose Shown(int i, CarPose pose)
        {
            pose.progress += slip[i].progress;
            pose.x += slip[i].x;
            pose.y = Mathf.Max(0, pose.y + slip[i].y);
            pose.yaw += slip[i].yaw;
            return pose;
        }

        /// <summary>Goes through what has happened since number `from`. The host's word is sure; what is foreseen may turn out otherwise.</summary>
        void Hear(int from, bool known)
        {
            Items items = Race.Items;
            for (int n = Mathf.Max(from, items.EventCount - Items.Kept); n < items.EventCount; n++) Tell(items.Events[n % Items.Kept], known);
        }

        void Tell(in Moment e, bool known)
        {
            for (int i = 0; i < told.Count; i++)
            {
                Told t = told[i];
                if (t.again || t.what.what != e.what || Mathf.Abs(Race.Track.Gap(t.what.s, e.s)) > 40f) continue;
                t.again = true;
                if (known) told.RemoveAt(i); else told[i] = t;
                return;
            }
            Events[EventCount++ % Items.Kept] = e;
            if (!known) told.Add(new Told { what = e, step = Race.Tick, again = true });
        }
    }
}
