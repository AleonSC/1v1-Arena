using System.Collections.Generic;
using Hockey.Sim;
using UnityEngine;

namespace Strip.Sim
{
    /// <summary>
    /// Runs a Meet in real time and says where to draw the cars. The view can't tell a Host (also against a bot)
    /// from a Guest.
    ///
    /// The cars never touch each other. So online each player's machine drives its own car, to music
    /// that both have, and tells the other how it is doing. Nobody ever waits for the network, and a run is decided by each car's
    /// own clock from green to the line.
    /// </summary>
    public abstract class Runner
    {
        public readonly Meet Meet;
        /// <summary>What happened since the last frame. The view empties it.</summary>
        public readonly List<Moment> Happened = new List<Moment>();
        protected readonly Watcher Watch = new Watcher();
        /// <summary>Where a car that is driven elsewhere is drawn, next to where it was when it last said so.</summary>
        readonly float[] shown = { Rules.RollFrom, Rules.RollFrom };
        readonly float[] before = { Rules.RollFrom, Rules.RollFrom };
        protected float Leftover;
        /// <summary>This machine's own steps into the run.</summary>
        protected int Steps;

        protected Runner() { Meet = new Meet(); }

        /// <summary>Seconds into this run, as this machine sees it.</summary>
        public float Clock => Steps * Rules.Dt + Leftover;
        /// <summary>Seconds after green. Below 0: not yet.</summary>
        public float Now => Clock - Meet.Green;
        /// <summary>The lights are still a while off. Until then the joiner's clock is brought level with the host's; from there on it keeps time by itself.</summary>
        public bool Calm => Now < -Rules.Ambers * Meet.Chart.Beat - 0.15f;
        /// <summary>0 to 3 ambers, 4 for green.</summary>
        public int Lights => Watcher.Lights(Meet, Clock);
        /// <summary>The runs are on: engines may be heard.</summary>
        public abstract bool Running { get; }

        /// <summary>A car that somebody else's machine drives.</summary>
        public abstract bool Away(int car);

        /// <summary>How far from the line a car is to be drawn.</summary>
        public float At(int car) => Away(car) ? shown[car] : Mathf.Lerp(before[car], Meet.Cars[car].S, Mathf.Abs(Meet.Cars[car].S - before[car]) > 4f ? 1f : Leftover / Rules.Dt);

        protected void Remember() { before[0] = Meet.Cars[0].S; before[1] = Meet.Cars[1].S; }

        /// <summary>Glides the other machine's car along between its messages.</summary>
        protected void Follow(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!Away(i)) { shown[i] = Meet.Cars[i].S; continue; }
                ref var c = ref Meet.Cars[i];
                float behind = Mathf.Clamp(Clock - c.Clock, 0f, 0.4f), to = c.S + (c.Moving ? c.V * behind : 0f);
                if (!c.Moving) to = Mathf.Min(to, 0f);
                float next = shown[i] + (c.Moving ? c.V * dt : 0f);
                shown[i] = Mathf.Abs(to - next) > 25f ? to : to + (next - to) * Mathf.Exp(-9f * dt);
            }
        }

        protected void Look()
        {
            Watch.Look(Meet, Clock, Happened);
            for (int i = 0; i < 2; i++) Watch.Look(Meet, i, Happened);
        }
    }

    /// <summary>The machine that keeps the score.</summary>
    public sealed class Host : Runner
    {
        /// <summary>The first few numbers of a message: whether it's running, which match this is, and how late the joiner's word gets here.</summary>
        public const int Head = 3;
        public const int StateSize = Head + Meet.Size + 2 * Car.Size;

        readonly Brain brain;
        readonly bool online;
        readonly float id;
        bool running;
        /// <summary>Seconds between the joiner's clock and this one when their last message arrived.</summary>
        float lag;

        /// <summary>id: tells this match from others, and picks its places (Tour).</summary>
        public Host(int id, Brain brain = null, bool online = false) { this.brain = brain; this.online = online; this.id = id; Meet.Seed = id; }

        public override bool Running => running;
        public override bool Away(int car) => online && car == 1;

        /// <summary>on: the round is being played. True if it made a step, which is when presses in the pads have been used.</summary>
        public bool Run(float dt, Pad one, Pad two, bool on)
        {
            running = on;
            if (!on) return false;
            bool stepped = false;
            for (Leftover += dt; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
            {
                stepped = true;
                Remember();
                var chart = Meet.Chart;
                Meet.Cars[0].Step(one, chart);
                if (!online) Meet.Cars[1].Step(brain != null ? brain.Think(Meet.Cars[1], chart) : two, chart);
                Steps++;
                if (Meet.Judge(online)) { Steps = 0; Remember(); }
                Look();
            }
            Follow(dt);
            return stepped;
        }

        /// <summary>A message from the joiner.</summary>
        public void Receive(float[] d)
        {
            if (!online || d.Length != Guest.SentSize || d[0] != id || (int)d[1] != Meet.Run) return;
            var car = default(Car);
            car.Sync(new Tape(d).Start(false, 2));
            if (car.Tick < Meet.Cars[1].Tick) return;
            Meet.Cars[1] = car;
            lag = Clock - car.Clock;
        }

        public float[] Write(float[] d)
        {
            if (d == null || d.Length != StateSize) d = new float[StateSize];
            var t = new Tape(d).Start(true);
            float on = running ? 1f : 0f, which = id;
            t.Do(ref on); t.Do(ref which); t.Do(ref lag);
            Meet.Sync(t);
            Meet.Cars[0].Sync(t); Meet.Cars[1].Sync(t);
            return d;
        }
    }

    /// <summary>The joiner's side, which drives Player 2's car. Also a spectator's, who drives nothing.</summary>
    public sealed class Guest : Runner
    {
        public const int SentSize = 2 + Car.Size;
        const int IdAt = 1;

        readonly bool watch;
        readonly Meet word; // the host's, as of the last message
        float[] news;
        bool fresh, running;
        float id, lag, delay = 0.03f;

        public Guest(bool watch = false) { this.watch = watch; word = new Meet(); }

        /// <summary>The host has said something at all.</summary>
        public bool Ready { get; private set; }
        public override bool Running => running;
        public override bool Away(int car) => watch || car == 0;

        /// <summary>The host has begun another match: this Guest won't do for it.</summary>
        public bool IsForAnother(float[] d) => d.Length == Host.StateSize && id != 0f && d[IdAt] != id;

        public void Receive(float[] d)
        {
            if (d.Length != Host.StateSize || IsForAnother(d)) return;
            if (news == null) news = new float[d.Length];
            System.Array.Copy(d, news, d.Length);
            fresh = true;
        }

        /// <summary>What to send the host, or null before it has said anything.</summary>
        public float[] Write(float[] d)
        {
            if (!Ready || watch) return null;
            if (d == null) d = new float[SentSize];
            d[0] = id; d[1] = Meet.Run;
            Meet.Cars[1].Sync(new Tape(d).Start(true, 2));
            return d;
        }

        public bool Run(float dt, Pad mine)
        {
            if (fresh) Take();
            bool stepped = false;
            if (running)
            {
                // Until the lights start, a touch faster or slower than real time brings this clock level with the host's.
                bool calm = Calm || watch;
                float off = watch ? word.Clock + heard - Clock : (lag - (Clock - word.Clock - heard)) * 0.5f;
                Leftover += dt * (calm ? 1f + Mathf.Clamp(off * 0.8f, -0.1f, 0.1f) : 1f);
                heard += dt;
                for (; Leftover >= Rules.Dt; Leftover -= Rules.Dt)
                {
                    stepped = true;
                    Remember();
                    if (!watch) Meet.Cars[1].Step(mine, Meet.Chart);
                    Steps++;
                }
            }
            Look();
            Follow(dt);
            return stepped;
        }
        float heard; // seconds since the host's last message

        void Take()
        {
            fresh = false; heard = 0f;
            var t = new Tape(news).Start(false);
            float on = 0f;
            t.Do(ref on); t.Do(ref id); t.Do(ref lag);
            word.Sync(t);
            Car one = default, two = default;
            one.Sync(t); two.Sync(t);

            bool first = !Ready, next = word.Run != Meet.Run;
            Ready = true; running = on > 0.5f;
            Meet.Run = word.Run; Meet.Seed = word.Seed; Meet.Tick = word.Tick; Meet.Since = word.Since; Meet.Shown = word.Shown;
            Meet.Winner = word.Winner; Meet.Champion = word.Champion;
            for (int i = 0; i < 2; i++) { Meet.Wins[i] = word.Wins[i]; Meet.Slips[i] = word.Slips[i]; }
            // This car's own story ends here, whatever the host still has to hear about it.
            if (!watch && !first && !next && word.Shown >= 0f && Meet.Cars[1].Done) Meet.Slips[1] = Slip.Of(Meet.Cars[1]);
            Meet.Cars[0] = one;
            if (first || next || watch)
            {
                Meet.Cars[1] = two;
                if (first) delay = 0.03f;
                else if (next && !watch) delay = Mathf.Clamp(delay, 0f, 0.3f);
            }
            if (first || next || !running)
            {
                Steps = word.Tick + (running && !watch ? Mathf.RoundToInt(delay / Rules.Dt) : 0);
                // The song and the notes go by Steps, the car by its own count: apart, every beat would be judged early or late.
                // Back after a lost line, the clock goes on from where the car was. Otherwise the car rolls along to where the clock is.
                if (!watch && first && Meet.Cars[1].Tick > 0) Steps = Meet.Cars[1].Tick;
                while (!watch && Meet.Cars[1].Tick < Steps) Meet.Cars[1].Step(default, Meet.Chart);
                Leftover = 0f; Remember();
            }
            // Half of there and back again.
            else if (!watch) delay = Mathf.Lerp(delay, Mathf.Max(0f, (lag + (Clock - word.Clock)) * 0.5f), 0.1f);
        }
    }
}
