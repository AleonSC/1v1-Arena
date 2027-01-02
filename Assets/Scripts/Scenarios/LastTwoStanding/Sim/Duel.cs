using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Standing.Sim
{
    public enum Phase { Kit, Count, Live, Over }

    /// <summary>What did the harm.</summary>
    public enum How { Gun, Fist, Frag, Bolt }

    public enum Ev
    {
        /// <summary>Who is done choosing, or (N 0) isn't any more.</summary>
        Ready,
        /// <summary>Both stand on the street, and may go in a moment. Then they may.</summary>
        Count, Go,
        /// <summary>From here on they both see each other. The time is up and nobody is ahead: the next hit wins.</summary>
        Flare, Last,
        /// <summary>N: who has won, or 2.</summary>
        End,
        /// <summary>From At to To. N: see Duel.Shot. F: how wide it goes.</summary>
        Shot,
        /// <summary>A bullet went past Who, this closely (F), at To.</summary>
        Crack,
        /// <summary>Who was hurt, from where (At), where it hit (To), how much (F), and N: How, 4 for the head.</summary>
        Hurt,
        /// <summary>Who went down. N as with Hurt.</summary>
        Down,
        Jump, Slide, Dive, Climb, Vault,
        /// <summary>F: how fast they came down.</summary>
        Land,
        Swap, Dry, Load, Swing,
        /// <summary>Who hit with a fist, and with which of the three (N).</summary>
        Punch,
        Throw, Clink,
        /// <summary>One went off at At, and was thrown by Who.</summary>
        Frag, Flash, Smoke,
        /// <summary>Who was blinded, and for how long (F).</summary>
        Dazed,
        /// <summary>A hook went from At to To. Or it found nothing.</summary>
        Hook, NoHook,
        /// <summary>A clone set off, or burst (N 1: by itself).</summary>
        Decoy, Pop,
        /// <summary>N 1: up.</summary>
        Shield, Block, Broke,
        /// <summary>A bolt struck something (N 1: a body) at At. Or somebody took one back.</summary>
        Thunk, Pick,
        /// <summary>Somebody takes out a medkit, has finished with it, or was stopped (N 1: by a hit). Or doesn't need one.</summary>
        Bandage, Healed, Stopped, Healthy,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At, To;
        public float F;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 6 | N << 7;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 63, 0, (int)Ev.Healthy); Who = what >> 6 & 1; N = what >> 7;
            t.Open(); t.Rare(ref At); t.Rare(ref To); t.Rare(ref F); t.Close();
        }
    }

    /// <summary>A grenade on its way.</summary>
    public struct Lob
    {
        public Vector3 At, Speed;
        public int Kind, Who;
        public float Age;
        public GadgetId Id => (GadgetId)Kind;

        public void Sync(Tape t)
        {
            int what = Kind | Who << 3;
            t.Do(ref what); t.Do(ref At); t.Do(ref Speed); t.Do(ref Age);
            Kind = Mathf.Min(what & 7, 6); Who = what >> 3 & 1;
        }
    }

    /// <summary>A bolt from the crossbow, on its way or stuck in something.</summary>
    public struct Bolt
    {
        public Vector3 At, Speed;
        public int Who;
        public float Age;
        public bool Stuck, Near;

        public void Sync(Tape t)
        {
            int what = Who | (Stuck ? 2 : 0) | (Near ? 4 : 0);
            t.Do(ref what); t.Do(ref At); t.Do(ref Speed); t.Do(ref Age);
            Who = what & 1; Stuck = (what & 2) != 0; Near = (what & 4) != 0;
        }
    }

    public struct Smoke
    {
        public Vector3 At;
        public float Age;
        public void Sync(Tape t) { t.Do(ref At); t.Do(ref Age); }
    }

    /// <summary>
    /// One round of Last Two Standing, in steps of a sixtieth of a second: first both choose a kit (and before the first round there is time for
    /// the intro), then they fight until one is down.
    /// Nothing here knows about the screen. The same sticks always give the same round. How they move is in Moves.cs, and what their
    /// hands do in Arms.cs.
    /// </summary>
    public sealed partial class Duel : ITold<Event>
    {
        public readonly Soldier[] P = { new Soldier { Who = 0 }, new Soldier { Who = 1 } };
        public readonly List<Soldier> Decoys = new List<Soldier>();
        public readonly List<Lob> Lobs = new List<Lob>();
        public readonly List<Bolt> Bolts = new List<Bolt>();
        public readonly List<Smoke> Smokes = new List<Smoke>();

        public const int Kept = 32;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();

        int tick;
        public int Tick => tick;
        public Phase Phase;
        /// <summary>Until the next phase. While they fight: since they began.</summary>
        public float Left = Rules.Film + Rules.KitFirst, Time;
        /// <summary>How far the intro has got. It is over from Rules.Film on, and there is none before a later round.</summary>
        public float Filmed => Phase == Phase.Kit ? Rules.Film + Rules.KitFirst - Left : Rules.Film;
        public readonly bool[] Ready = new bool[2];
        /// <summary>The time was up and they were level.</summary>
        public bool Last;
        /// <summary>-1: a draw, or not known yet.</summary>
        public int Winner = -1;
        /// <summary>This isn't the host's round: who is hurt, and who has won, it leaves to that one.</summary>
        public bool Led;
        /// <summary>Player 1 joined over a line. What they hit on their own screen counts: see Stick.Sure.</summary>
        public bool Trust;
        Dice dice;

        public Duel(int seed)
        {
            dice = new Dice(seed);
            int spawn = dice.Next(3); // opposite each other, so it's fair
            for (int i = 0; i < 2; i++) { P[i].Kit = Kit.First; Place(i, spawn); }
        }

        /// <summary>The next round starts with the kits of the one before, and leaves less time to change them.</summary>
        public void Again(Duel before)
        {
            for (int i = 0; i < 2; i++) P[i].Kit = before.P[i].Kit;
            Left = Rules.KitNext;
        }

        void Say(Ev kind, int who, Vector3 at = default, Vector3 to = default, int n = 0, float f = 0f)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at, To = to, F = f };
            Events.Add(e); Moments.Add(e);
        }

        void Place(int who, int spawn)
        {
            var s = P[who]; var at = Street.Spawns[who][spawn];
            s.At = new Vector3(at.x, 0f, at.y); s.Yaw = who == 0 ? 0f : 180f; s.Pitch = 0f;
            Pack(s);
        }

        /// <summary>Everything in the kit, full.</summary>
        static void Pack(Soldier s)
        {
            for (int i = 0; i < 2; i++)
            {
                var g = Rules.Guns[(int)s.InSlot(i)];
                s.Mag[i] = g.Mag; s.Spare[i] = g.Spare;
                int kind = i == 0 ? s.Kit.A : s.Kit.B;
                s.Pouch[i] = new Pouch { Kind = kind, Left = Rules.Gadgets[kind].Uses, Hp = kind == (int)GadgetId.Shield ? Rules.ShieldHp : 0f };
            }
        }

        public Soldier Foe(Soldier p) => P[1 - p.Who];

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            tick++;
            var s = Two(a, b);
            if (Phase == Phase.Kit) { Choose(s, dt); return; }
            if (a.Choosing) s[0] = Stick.Idle(P[0]);
            if (b.Choosing) s[1] = Stick.Idle(P[1]);
            if (Phase == Phase.Count)
            {
                for (int i = 0; i < 2; i++) { P[i].Yaw = s[i].Yaw; P[i].Pitch = s[i].Pitch; P[i].Held = s[i]; }
                if ((Left -= dt) > 0f) return;
                Phase = Phase.Live;
                Say(Ev.Go, 0);
                return;
            }
            if (Phase == Phase.Over) Left -= dt;
            else
            {
                float was = Time;
                Time += dt;
                if (was < Rules.Flare && Time >= Rules.Flare) Say(Ev.Flare, 0);
                if (Time >= Rules.Flare) foreach (var p in P) p.Mark = 0.5f;
            }
            for (int i = 0; i < 2; i++) if (P[i].Dead) Fallen(P[i], dt); else Do(P[i], s[i], dt);
            Fly(dt);
            Clones(dt);
            if (Phase == Phase.Live) Judge();
        }

        readonly Stick[] two = new Stick[2];
        Stick[] Two(in Stick a, in Stick b) { two[0] = a; two[1] = b; return two; }

        void Choose(Stick[] s, float dt)
        {
            Left -= dt;
            for (int i = 0; i < 2; i++)
            {
                if (!s[i].Choosing) continue;
                P[i].Kit = s[i].Kit.Fair();
                if (Ready[i] != s[i].Ready) { Ready[i] = s[i].Ready; Say(Ev.Ready, i, n: Ready[i] ? 1 : 0); }
            }
            if (Led || !(Ready[0] && Ready[1]) && Left > 0f) return;
            foreach (var p in P) Pack(p);
            Phase = Phase.Count;
            Left = Rules.Count;
            Say(Ev.Count, 0);
        }

        void Judge()
        {
            if (Led) return;
            bool a = P[0].Dead, b = P[1].Dead;
            if (!a && !b)
            {
                if (Time < Rules.Seconds) return;
                if (P[0].Hp == P[1].Hp) { if (!Last) { Last = true; Say(Ev.Last, 0); } return; }
                a = P[0].Hp < P[1].Hp; b = !a;
            }
            Winner = a && b ? -1 : a ? 1 : 0;
            Phase = Phase.Over;
            Left = Rules.OverFor;
            Say(Ev.End, 0, n: Winner < 0 ? 2 : Winner);
        }

        // ---------------------------------------------------------------- harm

        /// <summary>True when it did some.</summary>
        bool Wound(Soldier q, float harm, Soldier by, Vector3 from, bool head, Vector3 way, Vector3 at, How how)
        {
            if (q.Dead || Phase != Phase.Live) return false;
            if (q.Decoy)
            {
                q.Life = -1f;
                if (by.Who != q.Who) by.Mark = 3f;
                Say(Ev.Pop, q.Who, q.At);
                return false;
            }
            var f = Soldier.Look(q.Yaw, 0f);
            float facing = -(way.x * f.x + way.z * f.z), flat = new Vector2(way.x, way.z).magnitude;
            if (q.Shield && (how == How.Gun || how == How.Bolt) && facing > 0.3f * flat)
            {
                int k = q.Pouch[0].Id == GadgetId.Shield ? 0 : 1;
                q.Pouch[k].Hp -= harm;
                Say(Ev.Block, q.Who, at);
                if (q.Pouch[k].Hp <= 0f) { q.Pouch[k].Hp = 0f; q.Pouch[k].Left = 0; q.Shield = false; Say(Ev.Broke, q.Who, q.Chest); }
                return false;
            }
            if (how == How.Fist && q.Slot == 2 && q.Aim && facing > 0.2f) harm *= 0.25f; // with their arms up
            if (Led && q.Who == 1) return false; // only the host knows
            if (by.Who == q.Who && how != How.Frag) return false;
            int n = (int)how | (head ? 4 : 0);
            q.Hp -= harm;
            if (Led) q.Hp = Mathf.Max(1f, q.Hp);
            Stop(q, 1);
            Say(Ev.Hurt, q.Who, from, at, n, harm);
            if (q.Hp > 0f) return true;
            q.Hp = 0f; q.Dead = true; q.Shield = false; q.Act = Act.None; q.Holding = 0; q.Way = new Vector2(way.x, way.z);
            q.Speed += new Vector3(way.x, 0f, way.z) * 3f;
            Say(Ev.Down, q.Who, q.At, n: n);
            return true;
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            t.Do(ref tick);
            int what = (int)Phase | (Ready[0] ? 4 : 0) | (Ready[1] ? 8 : 0) | (Last ? 16 : 0) | Winner + 1 << 5 | Decoys.Count << 7 | Lobs.Count << 10 | Bolts.Count << 14 | Smokes.Count << 18;
            t.Do(ref what); t.Do(ref Left); t.Do(ref Time);
            Phase = (Phase)(what & 3); Ready[0] = (what & 4) != 0; Ready[1] = (what & 8) != 0; Last = (what & 16) != 0; Winner = Mathf.Min(what >> 5 & 3, 2) - 1;
            dice.Sync(t);
            foreach (var p in P) p.Sync(t);
            if (!t.Writing) { Fit(Decoys, what >> 7 & 7); Fit(Lobs, what >> 10 & 15); Fit(Bolts, what >> 14 & 15); Fit(Smokes, what >> 18 & 15); }
            foreach (var d in Decoys) d.Sync(t);
            for (int i = 0; i < Lobs.Count; i++) { var l = Lobs[i]; l.Sync(t); Lobs[i] = l; }
            for (int i = 0; i < Bolts.Count; i++) { var b = Bolts[i]; b.Sync(t); Bolts[i] = b; }
            for (int i = 0; i < Smokes.Count; i++) { var s = Smokes[i]; s.Sync(t); Smokes[i] = s; }
            Moments.Sync(t);
        }

        static void Fit<T>(List<T> l, int n) where T : new()
        {
            while (l.Count > n) l.RemoveAt(l.Count - 1);
            while (l.Count < n) l.Add(new T());
        }
    }
}
