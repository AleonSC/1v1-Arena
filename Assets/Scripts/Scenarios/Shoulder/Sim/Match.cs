using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Shoulder.Sim
{
    public enum Phase { Drive, Stopping, Stand, Over }

    /// <summary>How it ended.</summary>
    public enum End { None, Driver, Assassin, Emp, Time }

    public enum Ev
    {
        /// <summary>From At to To. N: the Arm, and 8 if it stopped at metal.</summary>
        Shot,
        /// <summary>A gun is empty. Something else is in their hand (N: the slot). They start to load (F: how long it takes).</summary>
        Dry, Swap, Load,
        /// <summary>A blow starts (N: the Arm) and lands on somebody (F: how much).</summary>
        Swing, Land,
        /// <summary>Who was hurt, from where (At), where (To), how much (F), and N: How, 8 for the head.</summary>
        Hurt,
        /// <summary>Something struck Who's clipboard or arms. At the very last moment: the other one is thrown back. It broke.</summary>
        Block, Counter, Broke,
        /// <summary>Window N broke, or was wound down (F 1).</summary>
        Glass,
        /// <summary>The truck struck something (N: its number, F: which way it lies). It scrapes along a barrier (N: -1 left, 1 right).</summary>
        Crash, Scrape,
        /// <summary>A low sign comes. It swept somebody back.</summary>
        Sign, Swept,
        Heal, Healed, Stopped,
        Gas, Charge, Boom,
        /// <summary>Too slow: the EMP is about to go off. N 0: fast enough again.</summary>
        Slow,
        /// <summary>The battery is flat. The truck stands.</summary>
        Flat, Stands,
        /// <summary>Who got out or let go.</summary>
        Off, Roll,
        /// <summary>N: who has won, or 2. F: the End.</summary>
        End,
    }

    /// <summary>What did the harm.</summary>
    public enum How { Gun, Blade, Fist, Truck, Gas, Blast }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At, To;
        public float F;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 6 | N + 1 << 7;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 63, 0, (int)Ev.End); Who = what >> 6 & 1; N = (what >> 7) - 1;
            t.Open(); t.Rare(ref At); t.Rare(ref To); t.Rare(ref F); t.Close();
        }
    }

    /// <summary>
    /// One game of Hard Shoulder, in steps of a sixtieth of a second: a truck with an EMP in it, one of them at the wheel and the other one
    /// outside. Nothing here knows about the screen. The same sticks always give the same game. Everything is seen from the truck: it
    /// stays where it is, and the road comes to it. How they move is in Moves.cs, and what their hands do in Arms.cs.
    /// </summary>
    public sealed partial class Match : ITold<Event>
    {
        public readonly Fighter[] P = { new Fighter { Who = 0 }, new Fighter { Who = 1 } };
        /// <summary>Which player drives.</summary>
        public readonly int Driver;
        public Fighter Hero => P[Driver];
        public Fighter Killer => P[1 - Driver];
        public readonly Road Road;
        /// <summary>Which film it is: neon in the rain, or a summer evening. As likely as each other, and the same on both machines.</summary>
        public readonly bool Rain;

        public const int Kept = 32;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        public Phase Phase;
        public End Why;
        /// <summary>-1: a draw, or not known yet.</summary>
        public int Winner = -1;
        /// <summary>Seconds of the EMP's battery that are left. Then, until the truck stands, and until time is up.</summary>
        public float Battery = Rules.Battery, Left;
        /// <summary>The truck: how fast, how far it has come, where across the road, how fast it moves over, and how long it has been too slow.</summary>
        public float Speed = Rules.Start, Dist, X = Road.At(1), Over_, Slow;
        /// <summary>Seconds that there's still gas in the cab, and until a charge on the hatch goes off (0: there is none).</summary>
        public float Gas, Fuse;
        /// <summary>Left, right, windshield, hatch: open.</summary>
        public readonly bool[] Open = new bool[4];
        /// <summary>The latest things that were driven into.</summary>
        readonly int[] struck = { -1, -1, -1, -1, -1, -1 };
        int next;
        /// <summary>Seconds that the truck has been along a barrier, and which one.</summary>
        public int Scraping;
        /// <summary>This isn't the host's game: who is hurt, and who has won, it leaves to that one.</summary>
        public bool Led;
        /// <summary>Player 1 joined over a line. What they hit on their own screen counts: see Stick.Sure.</summary>
        public bool Trust;

        public Match(int seed, int driver)
        {
            Driver = driver;
            Road = new Road(seed);
            Rain = new Foresight.Dice(seed * 17 + 5).Next(2) == 1;
            var h = Hero; var k = Killer;
            h.Drives = true;
            k.Place = Place.Truck; k.Z = Truck.Tail; k.S = seed % 2 == 0 ? -0.4f : 0.4f; k.Gas = 1; k.Charges = 1;
            for (int i = 0; i < 2; i++) { h.Mag[i] = Rules.Guns[i].Mag; h.Spare[i] = Rules.Guns[i].Spare; }
            k.Mag[0] = Rules.Guns[(int)Arm.Silenced].Mag; k.Spare[0] = Rules.Guns[(int)Arm.Silenced].Spare;
        }

        public Fighter Foe(Fighter p) => P[1 - p.Who];
        /// <summary>How strong the wind is, 0 to 1.</summary>
        public float Wind => Mathf.Pow(Mathf.Clamp01(Speed / Rules.Top), 1.6f);
        public bool Moving => Phase == Phase.Drive || Phase == Phase.Stopping;
        public bool Struck(int id) { foreach (int s in struck) if (s == id) return true; return false; }

        void Say(Ev kind, int who, Vector3 at = default, Vector3 to = default, int n = 0, float f = 0f)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, To = to, F = f };
            Events.Add(e); Moments.Add(e);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            tick++;
            Roll(dt);
            for (int i = 0; i < 2; i++)
            {
                var p = P[i]; var s = i == 0 ? a : b;
                p.Held = s;
                if (p.Dead) { Fallen(p, dt); continue; }
                if (Phase == Phase.Over) { p.Yaw = s.Yaw; p.Pitch = s.Pitch; s = Stick.Idle(p); }
                Do(p, s, dt);
            }
            Gadgets(dt);
            if (Phase != Phase.Over) Judge(dt);
        }

        // ---------------------------------------------------------------- the truck

        void Roll(float dt)
        {
            var h = Hero; var k = Killer;
            if (Phase == Phase.Over)
            {
                Left = Mathf.Max(0f, Left - dt);
                float to = Why == End.Driver || Why == End.Emp ? 0f : Why == End.Assassin && Battery > 0f ? Rules.Top : 0f;
                Speed = Mathf.MoveTowards(Speed, to, dt * (to > 0f ? 2f : 9f));
                Over_ = Mathf.MoveTowards(Over_, 0f, dt * 6f);
                Dist += Speed * dt;
                X = Mathf.Clamp(X + Over_ * dt, -Rules.Edge, Rules.Edge);
                return;
            }
            if (Phase == Phase.Stopping)
            {
                Speed = Mathf.Max(0f, Speed - dt * Rules.Top / Rules.Stopping);
                Over_ = 0f;
                X = Mathf.MoveTowards(X, StopX, dt * 3.4f);
                Dist += Speed * dt;
                return;
            }
            if (Phase == Phase.Stand) { Speed = 0f; return; }

            // Hands on the wheel, unless they are leaning or busy with a bandage
            var s = h.Held;
            float steer = h.Dead || s.Dodge || h.Healing > 0f || h.Stun > 0f ? 0f : s.Move.x;
            Over_ = Mathf.MoveTowards(Over_, steer * Rules.Side, dt * Rules.Turn);
            X += Over_ * dt;
            Scraping = 0;
            if (Mathf.Abs(X) >= Rules.Edge)
            {
                Scraping = X < 0f ? -1 : 1;
                X = Mathf.Clamp(X, -Rules.Edge, Rules.Edge); Over_ = 0f;
                Speed -= Rules.ScrapeSlow * dt;
                if (tick % 15 == 0) Say(Ev.Scrape, Driver, new Vector3(Scraping * 1.3f, 1f, -3f), default, Scraping);
                if (k.Place == Place.Truck && !k.OnRoof && k.S * Scraping > 0f)
                {
                    if (tick % 12 == 0) Wound(k, Rules.ScrapeHarm * 0.2f, h, k.Chest + new Vector3(Scraping, 0f, 0f), false, k.Chest, How.Truck);
                    k.S -= Scraping * dt * 2.4f; // up, away from it
                }
            }
            Speed = Mathf.Min(Rules.Top, Speed + Rules.Pull * dt);
            float was = Dist;
            Dist += Speed * dt;

            for (int r = Road.Next(Dist, 26f); r < Road.Rows && Road.Row(r) < Dist + 14f; r++)
                foreach (var b in Road.In(r))
                {
                    float z = Road.Ahead(b, Dist), before = Road.Ahead(b, was);
                    if (b.Kind == Thing.Sign)
                    {
                        if (k.Place == Place.Truck && k.OnRoof && !k.Flat && before > k.Z && z <= k.Z && k.Z < Truck.CabBack + 0.3f && !Struck(b.Id))
                        {
                            Mark(b.Id);
                            k.Z = Mathf.Max(Truck.Tail, k.Z - Rules.SignBack); Stop(k); k.Stun = Rules.SignStun;
                            Say(Ev.Swept, k.Who, k.Chest);
                            Wound(k, Rules.SignHarm, h, k.Chest + Vector3.forward, false, k.Chest, How.Truck);
                        }
                        continue;
                    }
                    float side = b.X - X;
                    if (Mathf.Abs(side) > 1.25f + b.Wide || z - b.Long > Truck.Nose || z + b.Long < Truck.Back || Struck(b.Id)) continue;
                    Mark(b.Id);
                    Speed = Mathf.Max(3f, Speed - (b.Kind == Thing.Car ? 9.6f : b.Kind == Thing.Works ? 6.2f : 2.4f));
                    Say(Ev.Crash, Driver, new Vector3(Mathf.Clamp(side, -1.3f, 1.3f), 0.7f, Mathf.Clamp(z, Truck.Back, Truck.Nose)), default, b.Id, side);
                    if (k.Place != Place.Truck) continue;
                    if (b.Kind != Thing.Cones && !k.OnRoof && k.S * side > 0f && Mathf.Abs(side) > 0.9f) Wound(k, Rules.SideHarm, h, new Vector3(side, 1f, z), false, k.Chest, How.Truck);
                    k.Stun = Mathf.Max(k.Stun, b.Kind == Thing.Cones ? 0.1f : 0.3f);
                }

            float sign = Road.Sign(Dist), late = Rules.Warn * Speed;
            if (sign < late && Road.Sign(was) >= late) Say(Ev.Sign, k.Who);
        }

        void Mark(int id) { struck[next] = id; next = (next + 1) % struck.Length; }

        // ---------------------------------------------------------------- where it stops

        public const float StopX = 1.85f;
        /// <summary>Cars that stand where the truck stops, seen from it: x, z, and how they're turned.</summary>
        public static readonly Vector3[] Parked = { new Vector3(-7.2f, 5.6f, 8f), new Vector3(-6.4f, -5.2f, -24f), new Vector3(4.4f, -9.5f, 12f), new Vector3(4.3f, 9.6f, -14f), new Vector3(-3.1f, 12.2f, 31f) };
        public const float CarHalf = 0.92f, CarLong = 2.25f, CarHigh = 1.35f;
        public static readonly Vector2 Low = new Vector2(-9.9f, -18f), Far = new Vector2(6.2f, 16f);

        // ---------------------------------------------------------------- who wins

        void Judge(float dt)
        {
            if (Phase == Phase.Drive)
            {
                float before = Battery, slow = Slow;
                Battery = Mathf.Max(0f, Battery - dt);
                Slow = Mathf.Clamp(Slow + (Speed < Rules.Limit ? dt : -2f * dt), 0f, Rules.Fuse);
                if (slow <= 0f && Slow > 0f) Say(Ev.Slow, Driver, default, default, 1);
                if (slow > 0f && Slow <= 0f) Say(Ev.Slow, Driver);
                if (before > 0f && Battery <= 0f) { Phase = Phase.Stopping; Left = Rules.Stopping; Slow = 0f; Say(Ev.Flat, Driver); }
            }
            else if (Phase == Phase.Stopping)
            {
                if ((Left -= dt) <= 0f) { Phase = Phase.Stand; Left = Rules.Stand; Speed = 0f; Say(Ev.Stands, Driver); }
            }
            else Left = Mathf.Max(0f, Left - dt);
            if (Led) return;
            bool a = Hero.Dead, b = Killer.Dead;
            if (a || b) Finish(a && b ? -1 : a ? Killer.Who : Driver, a ? End.Driver : End.Assassin);
            else if (Phase == Phase.Drive && Slow >= Rules.Fuse) Finish(Killer.Who, End.Emp);
            else if (Phase == Phase.Stand && Left <= 0f) Finish(Mathf.Abs(P[0].Hp - P[1].Hp) < 0.01f ? -1 : P[0].Hp > P[1].Hp ? 0 : 1, End.Time);
        }

        void Finish(int who, End why)
        {
            // With nobody at the wheel it stops too early, and that sets it off
            Winner = who; Why = why; Phase = Phase.Over; Left = Rules.Over;
            Say(Ev.End, who < 0 ? 0 : who, default, default, who < 0 ? 2 : who, (int)why);
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            t.Do(ref tick);
            int what = (int)Phase | (int)Why << 2 | Winner + 1 << 5 | (Open[0] ? 128 : 0) | (Open[1] ? 256 : 0) | (Open[2] ? 512 : 0) | (Open[3] ? 1024 : 0) | next << 11 | Scraping + 1 << 14;
            t.Do(ref what);
            Phase = (Phase)(what & 3); Why = (End)Mathf.Min(what >> 2 & 7, 4); Winner = Mathf.Min(what >> 5 & 3, 2) - 1;
            for (int i = 0; i < 4; i++) Open[i] = (what & 128 << i) != 0;
            next = Mathf.Min(what >> 11 & 7, struck.Length - 1); Scraping = Mathf.Min(what >> 14 & 3, 2) - 1;
            t.Do(ref Battery); t.Do(ref Left); t.Do(ref Speed); t.Do(ref Dist); t.Do(ref X); t.Do(ref Over_);
            t.Open(); t.Rare(ref Slow); t.Rare(ref Gas); t.Rare(ref Fuse); t.Close();
            for (int i = 0; i < struck.Length; i++) t.Do(ref struck[i]);
            foreach (var p in P) p.Sync(t);
            Moments.Sync(t);
        }
    }
}
