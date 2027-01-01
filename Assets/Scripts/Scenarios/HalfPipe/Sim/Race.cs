using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace HalfPipe.Sim
{
    /// <summary>What can happen: an arrow, a gate goes to pieces, somebody touches the light, breaks the sound barrier, is at the top, goes by the other, dashes, is knocked aside by a dash, is home.</summary>
    public enum Ev { Pad, Smash, Touch, Boom, Top, Pass, Dash, Knock, Finish }

    /// <summary>Something that has happened. N: which gate.</summary>
    public struct Moment : IMoment
    {
        public Ev Kind;
        public int Who, N;

        public void Sync(Tape t)
        {
            int all = (int)Kind | Who << 4 | N << 5;
            t.Do(ref all);
            Kind = (Ev)Mathf.Clamp(all & 15, 0, (int)Ev.Finish); Who = all >> 4 & 1; N = Mathf.Clamp(all >> 5, 0, 255);
        }
    }

    /// <summary>
    /// Two light cycles in a half pipe, first over the line, in steps of a sixtieth of a second. Nothing here knows about the screen, and
    /// there are no dice: the same two pairs of hands always give the same race.
    /// </summary>
    public sealed class Race : ITold<Moment>
    {
        public const int Kept = 12;
        /// <summary>The first is Player 1.</summary>
        public readonly Rider[] Riders = { new Rider(0), new Rider(1) };
        /// <summary>Which gates are in pieces.</summary>
        public readonly bool[] Broken = new bool[Track.Gates.Length];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Moment> Events = new List<Moment>();
        /// <summary>The same, for the line.</summary>
        public Moments<Moment> Moments { get; } = new Moments<Moment>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Dt;
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>Who was ahead last, or -1.</summary>
        int led = -1;
        /// <summary>This isn't the host's: who has won, only the host says.</summary>
        public bool Led;

        void Tell(Ev kind, int who, int n = 0)
        {
            var m = new Moment { Kind = kind, Who = who, N = n };
            Events.Add(m);
            Moments.Add(m);
        }

        /// <summary>Who is ahead, or -1.</summary>
        public int First => Riders[0].S == Riders[1].S ? -1 : Riders[0].S > Riders[1].S ? 0 : 1;

        public void Step(Stick a, Stick b)
        {
            Tick++;
            Rider p = Riders[0], q = Riders[1];
            float ps = p.S, qs = q.S;
            Go(p, a, qs); Go(q, b, ps);
            Apart(p, q);
            Knock(p, q);
            Meet(p, q, ps); Meet(q, p, qs);
            if (!Over)
            {
                // By more than a bike
                int now = Mathf.Abs(p.S - q.S) < 4f ? led : First;
                if (led >= 0 && now != led) Tell(Ev.Pass, now);
                led = now;
            }
            if (Over || Led || !p.Done && !q.Done) return;
            Over = true;
            Winner = First;
            Tell(Ev.Finish, Mathf.Max(0, Winner), Winner < 0 ? 1 : 0);
        }

        void Go(Rider b, Stick stick, float other)
        {
            const float dt = Rules.Dt;
            bool dash = stick.Dash && !b.Held.Dash;
            b.Held = stick;
            if (b.Done) { stick.Brake = 0f; stick.Steer *= 0.5f; }
            if (b.Knocked > 0f) stick.Steer *= Rules.KnockGrip;
            if (dash && b.Wait <= 0f && !b.Done)
            {
                b.Dash = Rules.DashLong; b.Wait = Rules.DashWait;
                b.V = Mathf.Min(Rules.Top, b.V + Rules.DashGain);
                b.W += stick.Steer * Rules.DashSide;
                Tell(Ev.Dash, b.Who);
            }
            b.Steer += (stick.Steer - b.Steer) * Mathf.Min(1f, dt * 14f);

            // Faster: a lot off the line, less and less towards the top. Whoever is far behind gets a little more
            float lost = Mathf.Clamp01((other - b.S - Rules.Behind) / Rules.Far), cruise = Mathf.Lerp(Rules.Cruise, Rules.Top, lost);
            float pull = (b.V < Rules.Second ? Rules.Pull : b.V < Rules.Third ? Rules.Pull2 : Rules.Pull3) * (1f + Rules.Catch * lost);
            if (stick.Brake > 0.05f) b.V -= (Rules.Coast + Rules.Brake * stick.Brake) * dt;
            else if (b.V < cruise) b.V = Mathf.Min(cruise, b.V + pull * dt);
            else if (!b.Draft) b.V = Mathf.Max(cruise, b.V - Rules.Eases * dt);
            if (b.Draft) b.V += Rules.Draft * dt;
            if (b.Done) b.V = Mathf.Max(240f, b.V - 260f * dt);
            b.V = Mathf.Clamp(b.V, 0f, Rules.Top);

            float s = b.S, a = b.A;
            b.S = Mathf.Min(b.S + b.Speed * Rules.Mph * dt, Track.Long + 700f);
            // Round the pipe: the handlebars, the ground where there is any, and out of every bend
            float grip = Mathf.Clamp(b.V / 160f, 0.15f, 1f), open = 1f - Track.Tunnel(b.S);
            b.W += (b.Steer * (Rules.Turn + b.V * Rules.TurnFast) * grip - b.W) * Mathf.Min(1f, dt * 9f);
            b.A += b.W * dt - Mathf.Sin(b.A * Mathf.Deg2Rad) * Rules.Falls * open * dt - Track.Bend(b.S) * b.V * Rules.Mph * 14.364f * Mathf.Cos(b.A * Mathf.Deg2Rad) * dt;
            float most = Track.Reach(b.S) - Rules.Lip;
            b.Lip = most < 175f && Mathf.Abs(b.A) > most;
            if (b.Lip) { b.A = Mathf.Sign(b.A) * most; b.W *= 0.5f; b.V = Mathf.Max(0f, b.V - Rules.LipCosts * dt); }
            b.A = Track.Wrap(b.A);
            b.Mark(s, a);
            b.Safe = Mathf.Max(0f, b.Safe - dt); b.Pad = Mathf.Max(0f, b.Pad - dt); b.Hurt = Mathf.Max(0f, b.Hurt - dt);
            b.Dash = Mathf.Max(-Rules.DashThrough, b.Dash - dt); b.Wait = Mathf.Max(0f, b.Wait - dt); b.Knocked = Mathf.Max(0f, b.Knocked - dt);
        }

        /// <summary>Shoulder to shoulder.</summary>
        static void Apart(Rider p, Rider q)
        {
            float side = Track.Wrap(p.A - q.A);
            if (Mathf.Abs(p.S - q.S) >= Rules.SideLong || Mathf.Abs(side) >= Rules.SideWide) return;
            float by = (side < 0f ? -1f : 1f) * (Rules.SideWide - Mathf.Abs(side)) * Rules.Dt;
            p.A = Track.Wrap(p.A + by * 9f); q.A = Track.Wrap(q.A - by * 9f);
            p.W += by * 40f; q.W -= by * 40f;
        }

        /// <summary>Whoever dashes into the other one throws them aside. If both do, both fly, and neither gets slower.</summary>
        void Knock(Rider p, Rider q)
        {
            float side = Track.Wrap(p.A - q.A);
            if (!p.Dashing && !q.Dashing || p.Done || q.Done || Mathf.Abs(p.S - q.S) >= Rules.KnockLong || Mathf.Abs(side) >= Rules.KnockWide) return;
            bool both = p.Dashing && q.Dashing, hit = p.Dashing, hurt = q.Dashing;
            // Right behind them: to the side whoever dashes steers to
            float way = Mathf.Abs(side) > 1f ? Mathf.Sign(side) : hit && Mathf.Abs(p.Steer) > 0.1f ? -Mathf.Sign(p.Steer) : hurt && Mathf.Abs(q.Steer) > 0.1f ? Mathf.Sign(q.Steer) : Mathf.Sign(p.Who - q.Who);
            if (hurt) Fly(p, way, both);
            if (hit) Fly(q, -way, both);
            // The one who did it stays where they are, and is done with it
            if (hit) { p.Dash = 0f; if (!both) p.W = 0f; }
            if (hurt) { q.Dash = 0f; if (!both) q.W = 0f; }
        }

        void Fly(Rider b, float way, bool both)
        {
            b.W = way * Rules.Knock;
            b.Knocked = Rules.KnockLasts; b.Hurt = 0.5f;
            if (!both) b.V *= Rules.KnockCosts;
            Tell(Ev.Knock, b.Who);
        }

        /// <summary>Everything it can run into or over, between where it was and where it is.</summary>
        void Meet(Rider b, Rider o, float was)
        {
            if (!b.Done && b.Pad <= 0f)
                foreach (var p in Track.Pads)
                    if (p.S > was - Rules.PadLong && p.S - Rules.PadLong <= b.S && Mathf.Abs(Track.Wrap(b.A - p.A)) < Rules.PadWide) { b.V = Mathf.Min(Rules.Top, b.V + Rules.Pad); b.Pad = Rules.PadWait; Tell(Ev.Pad, b.Who); break; }
            for (int i = 0; i < Broken.Length; i++)
            {
                var g = Track.Gates[i];
                if (g.S <= was || g.S > b.S || Broken[i] || !g.Hits(b.A, Time, Rules.Edge)) continue;
                Broken[i] = true;
                if (b.Safe <= 0f) { b.V *= Rules.Crash; b.Safe = Rules.CrashSafe; b.Hurt = 0.6f; }
                Tell(Ev.Smash, b.Who, i);
            }

            // The other one's light: close beside it it pulls you along, and to touch it costs
            b.Draft = false;
            bool there = o.Wall(b.S, out float wall);
            float d = there ? Track.Wrap(b.A - wall) : 0f;
            if (there && b.Safe <= 0f && !b.Done)
            {
                if (Mathf.Abs(d) < Rules.TouchNear || b.Beside && b.Near * d < 0f && Mathf.Abs(d - b.Near) < 20f)
                {
                    if (b.Dash <= -Rules.DashThrough) { b.V *= Rules.Touch; b.Safe = Rules.TouchSafe; b.Hurt = 0.5f; Tell(Ev.Touch, b.Who); }
                }
                else b.Draft = Mathf.Abs(d) < Rules.DraftNear;
            }
            b.Near = d; b.Beside = there;

            if (b.V < Rules.Sound - 90f) b.Boomed = false;
            if (!b.Boomed && b.V >= Rules.Sound) { b.Boomed = true; Tell(Ev.Boom, b.Who); }
            if (b.V < Rules.Top - 60f) b.Topped = false;
            if (!b.Topped && b.V >= Rules.Top) { b.Topped = true; Tell(Ev.Top, b.Who); }
            if (b.S >= Track.Long) b.Done = true;
        }

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | Winner + 1 << 1 | led + 1 << 3;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Over = (all & 1) != 0; Winner = Mathf.Clamp((all >> 1 & 3) - 1, -1, 1); led = Mathf.Clamp((all >> 3 & 3) - 1, -1, 1);
            foreach (var b in Riders) b.Sync(t);
            t.Do(Broken);
            Moments.Sync(t);
        }
    }
}
