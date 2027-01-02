using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Robbers.Sim
{
    /// <summary>What has just happened. Who is one of the two, unless it says otherwise; N is a piece of loot, a guard or a room.</summary>
    public enum Ev
    {
        /// <summary>N, a piece, is in the sack or the arms.</summary>
        Take,
        /// <summary>It is in the car. That one counts.</summary>
        Bank,
        /// <summary>N fell out of their sack.</summary>
        Drop,
        /// <summary>There's no room left for it.</summary>
        Full,
        Throw, Crash,
        /// <summary>They have shoved the other one.</summary>
        Shove,
        /// <summary>They tried, but nobody was there.</summary>
        Miss,
        /// <summary>They went into N, a suit of armour.</summary>
        Clang,
        /// <summary>They took N out of the other one's sack.</summary>
        Pocket,
        /// <summary>A click of the vault's dial.</summary>
        Click, Open,
        /// <summary>They walked into a beam.</summary>
        Alarm,
        Chime,
        /// <summary>They had the telephone ring in room N; and there it rings.</summary>
        Phone, Ring,
        /// <summary>They put on the light in room N; and there it goes out (Who doesn't matter).</summary>
        Light, Dark,
        /// <summary>They told the guards about the other one, who is in room N.</summary>
        Tip,
        /// <summary>They can't do that trick now. N: see Game.Refused.</summary>
        No,
        /// <summary>Guard N heard or saw something, is sure of who it is, has lost them, has got them.</summary>
        Hm, Spot, Lost, Caught,
        /// <summary>Out they go, and there they land.</summary>
        Out, Land,
        Wake,
        Hurry, Home,
    }

    /// <summary>Why a trick can't be done. Used up: none left. Outside: the other one isn't in the house. NoPhone: they are in the vault.
    /// Already: it still rings there, or the light is still on. Caught: the guards have them as it is.</summary>
    public enum Why { UsedUp, Outside, NoPhone, Already, Caught }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N << 6;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.Home); Who = what >> 5 & 1; N = what >> 6 & 63;
            t.Do(ref At);
        }
    }

    /// <summary>
    /// Two burglars in one mansion, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two sticks
    /// always give the same game: the only dice are thrown before it begins.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Thief[] P = { new Thief(0), new Thief(1) };
        public readonly Guard[] G = new Guard[Rules.Guards];
        public readonly Loot[] Loot = new Loot[House.Pieces.Length];
        /// <summary>What each piece is worth tonight.</summary>
        public readonly int[] Worth = new int[House.Pieces.Length];
        /// <summary>How long the light stays on in each room, and how long its telephone still rings.</summary>
        public readonly float[] Lit = new float[House.Rooms], Rings = new float[House.Rooms];
        /// <summary>Who put on that light, or let it ring.</summary>
        readonly int[] byWhom = new int[House.Rooms];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 20;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        public float Left => Mathf.Max(0f, Rules.Seconds - Time);
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>How far the vault's lock has come, 0 to 1, and how long the bell still rings.</summary>
        public float Crack, Bell;
        public bool Open { get; private set; }
        /// <summary>The suits of armour that have come down, a bit each.</summary>
        public int Fallen { get; private set; }
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. Who has won, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        public Game(int seed)
        {
            var dice = new Dice(seed);
            for (int i = 0; i < Rules.Guards; i++) G[i] = new Guard(i);
            for (int i = 0; i < Loot.Length; i++)
            {
                Loot[i].By = -1;
                Loot[i].Pos = House.Pieces[i].At;
                float some = i == House.Prize ? 1f : 0.8f + 0.4f * (float)dice.NextDouble();
                Worth[i] = Mathf.RoundToInt(House.Pieces[i].Worth * some / 50f) * 50;
            }
        }

        void Tell(Ev kind, int who, int n, Vector2 at)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- what they carry

        public int Load(int p) { int all = 0; for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == p) all += House.Pieces[i].Weight; return all; }
        public int Carried(int p) { int all = 0; for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == p) all += Worth[i]; return all; }
        /// <summary>What they carry in both arms, or -1.</summary>
        public int Arms(int p) { for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == p && House.Pieces[i].Big) return i; return -1; }
        public bool Fits(int p, int i) => House.Pieces[i].Big ? Arms(p) < 0 : SackLoad(p) + House.Pieces[i].Weight <= Rules.Sack;
        int SackLoad(int p) { int all = 0; for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == p && !House.Pieces[i].Big) all += House.Pieces[i].Weight; return all; }
        /// <summary>How fast they are with all that, as a part of how fast they could be.</summary>
        public float Pace(int p) => Mathf.Max(0.55f, 1f - Rules.Heavy * Load(p));

        public bool BeamOn(int k) => Bell <= 0f && Mathf.Repeat(Time - k * Rules.BeamStep, Rules.BeamRound) < Rules.BeamOn;
        /// <summary>Seconds until this beam changes.</summary>
        public float BeamFor(int k) { float t = Mathf.Repeat(Time - k * Rules.BeamStep, Rules.BeamRound); return t < Rules.BeamOn ? Rules.BeamOn - t : Rules.BeamRound - t; }

        /// <summary>The piece they would lay their hands on, or -1.</summary>
        public int Nearest(int p)
        {
            var me = P[p];
            int best = -1;
            float least = Rules.Reach;
            for (int i = 0; i < Loot.Length; i++)
            {
                if (!Loot[i].There) continue;
                var off = Loot[i].Pos - me.Pos;
                float far = off.magnitude;
                if (far > Rules.Reach + 0.35f) continue;
                // What stands on something wide counts from its edge; what they look at comes first
                far -= Loot[i].Moved ? 0f : 0.35f;
                far -= Vector2.Dot(off.normalized, me.Ahead) * 0.25f;
                if (far < least && (off.magnitude < 0.3f || House.Sees(me.Pos, me.Pos + off * 0.92f, false, Open))) { least = far; best = i; }
            }
            return best;
        }
        public bool AtDial(int p) => !Open && (P[p].Pos - House.Dial).sqrMagnitude < 1.1f * 1.1f && P[p].Pos.y < House.Safe.At;
        /// <summary>They stand right behind the other one, who has something to lose.</summary>
        public bool Behind(int p)
        {
            var me = P[p]; var foe = P[1 - p];
            var off = foe.Pos - me.Pos;
            return foe.Loose && off.magnitude < Rules.PocketReach && Vector2.Dot(off.normalized, foe.Ahead) > 0.25f && Vector2.Dot(off.normalized, me.Ahead) > 0.2f && Load(1 - p) > 0 && House.Sees(me.Pos, foe.Pos, false, Open);
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            if (!Over)
            {
                if (Tick == Mathf.RoundToInt((Rules.Seconds - Rules.HurryLeft) / dt)) Tell(Ev.Hurry, 0, 0, Vector2.zero);
                if (Left <= 0f && Led < 0) Finish();
            }
            Bell = Mathf.Max(0f, Bell - dt);
            for (int r = 0; r < House.Rooms; r++)
            {
                if (Lit[r] > 0f && (Lit[r] = Mathf.Max(0f, Lit[r] - dt)) <= 0f) Tell(Ev.Dark, 0, r, House.Middle((Room)r));
                if (Rings[r] <= 0f) continue;
                float was = Rings[r];
                Rings[r] = Mathf.Max(0f, was - dt);
                if (Mathf.CeilToInt(was) != Mathf.CeilToInt(Rings[r]) || was == Rules.RingFor) { Tell(Ev.Ring, byWhom[r], r, House.Phones[r]); Noise(House.Phones[r], Rules.RingLoud, 1); }
            }
            Move(P[0], a, dt);
            Move(P[1], b, dt);
            Apart();
            for (int p = 0; p < 2; p++) { Hands(P[p], dt); Air(P[p], dt); }
            Beams();
            foreach (var g in G) Watch(g, dt);
        }

        void Finish()
        {
            Over = true;
            Winner = P[0].Banked == P[1].Banked ? -1 : P[0].Banked > P[1].Banked ? 0 : 1;
            Tell(Ev.Home, Mathf.Max(0, Winner), 0, Vector2.zero);
        }

        // ---------------------------------------------------------------- the two

        static void Change(Thief me, Act to) { me.Act = to; me.T = 0f; me.On = Thief.Nothing; me.Work = 0f; me.Aiming = false; }

        void Move(Thief me, Stick s, float dt)
        {
            var was = me.Held;
            me.Held = s;
            me.T += dt;
            me.Safe = Mathf.Max(0f, me.Safe - dt); me.Rest = Mathf.Max(0f, me.Rest - dt);
            if (me.Throws < Rules.Throws && !Over && (me.Refill += dt) >= Rules.Refill) { me.Refill = 0f; me.Throws++; }
            if (!s.Take) me.Fresh = true;

            var want = Vector2.zero;
            float push = Rules.Push;
            switch (me.Act)
            {
                case Act.Free:
                    var move = Vector2.ClampMagnitude(s.Move, 1f);
                    bool busy = me.On >= 0 && me.On != Thief.Pocket;
                    if (!busy) want = move * ((s.Run ? Rules.Run : Rules.Tiptoe) * Pace(me.Who) * (me.Aiming ? 0.55f : me.On == Thief.Pocket ? 0.9f : 1f));
                    Tricks(me, s, was);
                    if (me.Act != Act.Free) break;
                    if (me.Aiming) Turn(me, s.Aim - me.Pos, dt);
                    else if (!busy && move.sqrMagnitude > 0.02f) Turn(me, move, dt);
                    else if (me.On >= 0 && me.On < Loot.Length) Turn(me, Loot[me.On].Pos - me.Pos, dt);
                    else if (me.On == Thief.Dial) Turn(me, Vector2.up, dt);
                    if (s.Shove && !was.Shove && me.Rest <= 0f) Shove(me);
                    break;
                case Act.Shove:
                    push = 14f;
                    if (me.T >= Rules.ShoveFor) Change(me, Act.Free);
                    break;
                case Act.Stumble:
                    float gone = me.T / 0.5f;
                    if (gone < 1f) { want = me.Way * (Rules.StumbleSpeed * (1f - gone)); push = 200f; Topple(me); } else push = 20f;
                    if (me.T >= Rules.Stumble + (me.Buried ? Rules.ArmourFor : 0f)) { me.Buried = false; Change(me, Act.Free); }
                    break;
                case Act.Held:
                    push = 200f;
                    if (me.T < Rules.HeldFor) break;
                    Change(me, Act.Flying);
                    me.Pos = House.Sill;
                    me.Yaw = me.Who == 0 ? 200f : -20f;
                    Tell(Ev.Out, me.Who, 0, me.Pos);
                    break;
                case Act.Flying:
                    push = 1000f;
                    me.Pos = Vector2.Lerp(House.Sill, House.Lawn[me.Who], me.T / Rules.FlyFor);
                    if (me.T < Rules.FlyFor) { me.Vel = Vector2.zero; return; }
                    Change(me, Act.Dizzy);
                    me.Safe = Rules.Safe;
                    Tell(Ev.Land, me.Who, 0, me.Pos);
                    break;
                case Act.Dizzy:
                    if (me.T >= Rules.DizzyFor) Change(me, Act.Free);
                    break;
            }
            if (Over) want = Vector2.zero;
            me.Vel = Vector2.MoveTowards(me.Vel, want, push * dt);
            if (me.Vel.sqrMagnitude < 1e-6f) { me.Vel = Vector2.zero; if (me.Act == Act.Free) return; }
            var to = me.Pos + me.Vel * dt;
            me.Pos = House.Clear(to, Rules.Body, Open);
            if (me.Running && Mathf.FloorToInt(me.T / 0.36f) != Mathf.FloorToInt((me.T - dt) / 0.36f)) Noise(me.Pos, Rules.RunLoud, 1);
        }

        static void Turn(Thief me, Vector2 way, float dt)
        {
            if (way.sqrMagnitude < 1e-6f) return;
            me.Yaw = Mathf.MoveTowardsAngle(me.Yaw, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg, 900f * dt);
            me.Yaw = Mathf.Repeat(me.Yaw + 180f, 360f) - 180f;
        }

        /// <summary>They don't walk through each other.</summary>
        void Apart()
        {
            if (!P[0].Loose || !P[1].Loose) return;
            var off = P[1].Pos - P[0].Pos;
            float far = off.magnitude, least = Rules.Body * 2f;
            if (far >= least) return;
            var way = far > 0.001f ? off / far : Vector2.right;
            for (int p = 0; p < 2; p++) P[p].Pos = House.Clear(P[p].Pos + way * ((least - far) * 0.5f * (p == 0 ? -1f : 1f)), Rules.Body, Open);
        }

        void Shove(Thief me)
        {
            var foe = P[1 - me.Who];
            var off = foe.Pos - me.Pos;
            float far = off.magnitude;
            var way = far > 0.05f ? off / far : me.Ahead;
            bool hit = foe.Loose && foe.Act != Act.Stumble && foe.Safe <= 0f && far < Rules.ShoveReach && Vector2.Dot(way, me.Ahead) > 0.1f && House.Sees(me.Pos, foe.Pos, false, Open);
            Change(me, Act.Shove);
            me.Rest = Rules.ShoveAgain;
            me.Vel = me.Ahead * 2.2f;
            if (!hit) { Tell(Ev.Miss, me.Who, 0, me.Pos); return; }
            me.Yaw = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg;
            Change(foe, Act.Stumble);
            foe.Way = way; foe.Buried = false; foe.Safe = Rules.Safe;
            foe.Yaw = Mathf.Repeat(me.Yaw + 360f, 360f) - 180f;
            Tell(Ev.Shove, me.Who, 0, foe.Pos);
            // One piece comes loose: what is in the arms, or else the best of the sack
            int best = -1;
            for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == foe.Who && (best < 0 || House.Pieces[i].Big || !House.Pieces[best].Big && Worth[i] > Worth[best])) best = i;
            if (best >= 0) Fall(foe, best, foe.Pos + new Vector2(-way.y, way.x) * 0.7f - way * 0.2f);
            Noise(foe.Pos, Rules.ShoveLoud, 2);
        }

        void Topple(Thief me)
        {
            for (int k = 0; k < House.Armours.Length; k++)
            {
                if ((Fallen >> k & 1) != 0 || (House.Armours[k] - me.Pos).sqrMagnitude > Rules.ArmourNear * Rules.ArmourNear || Vector2.Dot(House.Armours[k] - me.Pos, me.Way) < 0f) continue;
                Fallen |= 1 << k;
                me.Buried = true;
                me.T = Mathf.Max(me.T, 0.3f);
                Tell(Ev.Clang, me.Who, k, House.Armours[k]);
                Noise(House.Armours[k], Rules.ArmourLoud, 3);
            }
        }

        /// <summary>A piece lands on the floor there, or as near as there is room.</summary>
        void Fall(Thief from, int i, Vector2 at)
        {
            Loot[i].By = -1;
            Loot[i].Moved = true;
            at = House.Clear(at, 0.3f, Open);
            if (!House.Sees(from.Pos, at, false, Open)) at = from.Pos;
            Loot[i].Pos = at;
            Tell(Ev.Drop, from.Who, i, at);
        }

        void SpillAll(Thief me)
        {
            int n = 0;
            for (int i = 0; i < Loot.Length; i++)
                if (Loot[i].By == me.Who) { float a = n * 2.4f; Fall(me, i, me.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (0.45f + 0.09f * n)); n++; }
        }

        // ---------------------------------------------------------------- taking

        void Hands(Thief me, float dt)
        {
            if (Over || me.Act != Act.Free || me.Aiming) { me.On = Thief.Nothing; me.Work = 0f; if (Over) return; }
            // At the car
            if (me.Loose && (me.Pos - House.Cars[me.Who]).sqrMagnitude < Rules.CarNear * Rules.CarNear)
                for (int i = 0; i < Loot.Length; i++)
                    if (Loot[i].By == me.Who) { Loot[i].By = -1; Loot[i].Safe = true; Loot[i].Pos = Vector2.zero; me.Banked += Worth[i]; Tell(Ev.Bank, me.Who, i, me.Pos); }
            // The clock doesn't care who carries it
            int arms = Arms(me.Who);
            if (arms >= 0 && House.Pieces[arms].Kind == Kind.Clock) { if ((me.Chime -= dt) <= 0f) { me.Chime = 6f; Tell(Ev.Chime, me.Who, arms, me.Pos); Noise(me.Pos, 7f, 1); } }
            else me.Chime = 0f;

            if (me.Act != Act.Free || me.Aiming) return;
            int on = Thief.Nothing;
            float takes = 1f;
            if (me.Held.Take && me.Fresh)
            {
                if (Behind(me.Who)) { on = Thief.Pocket; takes = Rules.PocketFor; }
                else if (AtDial(me.Who)) { on = Thief.Dial; takes = 1e6f; }
                else if (!me.Held.Run || me.Held.Move.sqrMagnitude < 0.05f || me.On >= 0) { on = me.On >= 0 && me.On < Loot.Length && Loot[me.On].There && (Loot[me.On].Pos - me.Pos).magnitude < Rules.Reach + 0.4f ? me.On : Nearest(me.Who); if (on >= 0) takes = House.Pieces[on].Takes; }
            }
            if (on >= 0 && on < Loot.Length && !Fits(me.Who, on)) { me.Fresh = false; Tell(Ev.Full, me.Who, on, me.Pos); on = Thief.Nothing; }
            if (on != me.On) { me.On = on; me.Work = 0f; }
            if (on < 0) { me.Work = 0f; return; }
            me.Work += dt;
            if (on == Thief.Dial)
            {
                float was = Crack;
                Crack = Mathf.Min(1f, Crack + dt / Rules.CrackFor);
                if (Mathf.FloorToInt(was * 8f) != Mathf.FloorToInt(Crack * 8f) && Crack < 1f) { Tell(Ev.Click, me.Who, 0, House.Dial); Noise(House.Dial, 2.5f, 1); }
                if (Crack < 1f) return;
                Open = true;
                me.Fresh = false; me.On = Thief.Nothing;
                Tell(Ev.Open, me.Who, 0, House.Dial);
                Noise(House.Dial, 7f, 1);
                return;
            }
            if (me.Work < takes) return;
            me.Work = 0f;
            me.On = Thief.Nothing;
            if (on == Thief.Pocket)
            {
                me.Fresh = false;
                int foe = 1 - me.Who, best = -1;
                for (int i = 0; i < Loot.Length; i++) if (Loot[i].By == foe && Fits(me.Who, i) && (best < 0 || Worth[i] > Worth[best])) best = i;
                if (best < 0) { Tell(Ev.Full, me.Who, 0, me.Pos); return; }
                Loot[best].By = me.Who;
                Tell(Ev.Pocket, me.Who, best, me.Pos);
                return;
            }
            Loot[on].By = me.Who; Loot[on].Moved = true; Loot[on].Pos = Vector2.zero;
            if (House.Pieces[on].Kind == Kind.Clock) me.Chime = 5f;
            Tell(Ev.Take, me.Who, on, me.Pos);
        }

        // ---------------------------------------------------------------- tricks

        void Tricks(Thief me, Stick s, Stick was)
        {
            if (Over) { me.Aiming = false; return; }
            if (s.Throw && !was.Throw) { if (me.Throws > 0 && me.Toss < 0f) { me.Aiming = true; me.On = Thief.Nothing; me.Work = 0f; } else No(me, 0, Why.UsedUp); }
            else if (!s.Throw && me.Aiming)
            {
                me.Aiming = false;
                me.Throws--;
                me.From = me.Pos;
                me.To = Landing(me.Pos, s.Aim);
                me.Toss = 0f;
                Tell(Ev.Throw, me.Who, 0, me.Pos);
                Noise(me.Pos, Rules.ThrowOwnLoud, 1);
            }
            // The rest is always for the room the other one is in
            var foe = P[1 - me.Who];
            int r = (int)House.RoomAt(foe.Pos);
            bool outside = r >= House.Rooms;
            if (s.Phone && !was.Phone)
            {
                if (me.Phones <= 0) No(me, 1, Why.UsedUp);
                else if (outside) No(me, 1, Why.Outside);
                else if (r == (int)Room.Vault) No(me, 1, Why.NoPhone);
                else if (Rings[r] > 0f) No(me, 1, Why.Already);
                else { me.Phones--; Rings[r] = Rules.RingFor; byWhom[r] = me.Who; Tell(Ev.Phone, me.Who, r, House.Phones[r]); }
            }
            if (s.Light && !was.Light)
            {
                if (me.Lights <= 0) No(me, 2, Why.UsedUp);
                else if (outside) No(me, 2, Why.Outside);
                else if (Lit[r] > 0f) No(me, 2, Why.Already);
                else { me.Lights--; Lit[r] = Rules.LitFor; Tell(Ev.Light, me.Who, r, House.Middle((Room)r)); Noise(House.Middle((Room)r), Rules.LitLoud, 1); }
            }
            if (s.Tip && !was.Tip)
            {
                if (me.Tips <= 0) No(me, 3, Why.UsedUp);
                else if (outside) No(me, 3, Why.Outside);
                else if (!foe.Loose) No(me, 3, Why.Caught);
                else
                {
                    me.Tips--;
                    Tell(Ev.Tip, me.Who, r, foe.Pos);
                    foreach (var g in G) if (g.Awake && g.Mode != Mode.Chase && g.Mode != Mode.Proud) Send(g, foe.Pos, 0.3f * g.N);
                }
            }
        }

        /// <summary>trick: 0 throw, 1 telephone, 2 light, 3 tip-off.</summary>
        void No(Thief me, int trick, Why why) => Tell(Ev.No, me.Who, trick | (int)why << 2, me.Pos);
        /// <summary>What an Ev.No says: which trick, and why not.</summary>
        public static (int Trick, Why Why) Refused(int n) => (n & 3, (Why)Mathf.Min(n >> 2, (int)Why.Caught));

        /// <summary>Where something comes down that is thrown from here to there: not farther than the arm throws it, and not past a wall.</summary>
        public Vector2 Landing(Vector2 from, Vector2 to)
        {
            var off = to - from;
            float far = off.magnitude;
            if (far < 0.05f) return from;
            var way = off / far;
            far = Mathf.Min(far, Rules.ThrowFar);
            return from + way * Mathf.Max(0.1f, Mathf.Min(far, House.Ray(from, way, far + 0.3f, false, Open) - 0.3f));
        }

        void Air(Thief me, float dt)
        {
            if (me.Toss < 0f || (me.Toss += dt) < me.TossFor) return;
            me.Toss = -1f;
            Tell(Ev.Crash, me.Who, 0, me.To);
            Noise(me.To, Rules.ThrowLoud, 2);
        }

        void Beams()
        {
            if (!Open || Bell > 0f || Over) return;
            foreach (var me in P)
            {
                if (!me.Loose || Mathf.Abs(me.Pos.x) > House.BeamHalf + 0.1f) continue;
                for (int k = 0; k < House.Beams.Length; k++)
                {
                    if (!BeamOn(k) || Mathf.Abs(me.Pos.y - House.Beams[k]) > Rules.BeamWide) continue;
                    Bell = Rules.AlarmFor;
                    Tell(Ev.Alarm, me.Who, k, me.Pos);
                    foreach (var g in G) if (g.Mode != Mode.Chase && g.Mode != Mode.Proud) Send(g, new Vector2(0f, -1.6f + 0.5f * g.N), 0f);
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- guards

        /// <summary>A sound, as far as it carries through the rooms. The nearest guards go and look, this many at most.</summary>
        void Noise(Vector2 at, float loud, int most)
        {
            for (int n = 0; n < most; n++)
            {
                Guard best = null;
                float least = float.MaxValue;
                foreach (var g in G)
                {
                    if (g.Mode == Mode.Chase || g.Mode == Mode.Proud || g.Alert && g.Mode != Mode.Look && (g.Goal - at).sqrMagnitude < 2.2f) continue;
                    float ear = loud * (g.Awake ? 1f : Rules.SleepEar);
                    if ((g.Pos - at).sqrMagnitude > ear * ear) continue;
                    float far = Paths.Far(g.Pos, at, Open);
                    if (far <= ear && far < least) { least = far; best = g; }
                }
                if (best == null) return;
                Send(best, at, 0f);
            }
        }

        void Send(Guard g, Vector2 to, float late)
        {
            if (g.Mode == Mode.Sleep) Tell(Ev.Wake, 0, g.N, g.Pos);
            else if (g.Mode == Mode.Stroll) Tell(Ev.Hm, 0, g.N, g.Pos);
            bool going = g.Mode == Mode.Go;
            g.Mode = going ? Mode.Go : Mode.Wonder;
            g.T = -late;
            g.Goal = Paths.Stand(new Vector2(Mathf.Clamp(to.x, House.Left + 0.5f, House.Right - 0.5f), Mathf.Clamp(to.y, House.Front + 0.5f, House.Back - 0.5f)), Open);
        }

        /// <summary>The light falls on somebody there: a guard's torch, or the lamp of a room that he is looking at.</summary>
        public bool Lights(Guard g, Vector2 at)
        {
            var off = at - g.Pos;
            float far = off.magnitude;
            if (far > Rules.LitFar || !g.Awake) return false;
            float side = Mathf.Abs(Mathf.DeltaAngle(g.Yaw, Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg));
            var room = House.RoomAt(at);
            bool lit = room != Room.Outside && Lit[(int)room] > 0f && side < Rules.LitHalf;
            if (!lit && !(far < Rules.Torch && side < Rules.TorchHalf) && !(far < 0.95f && side < 100f)) return false;
            return House.Sees(g.Pos, at, true, Open);
        }

        void Watch(Guard g, float dt)
        {
            g.T += dt;
            if (g.Mode == Mode.Sleep) return;
            if (g.Mode == Mode.Stroll) g.Bored = Mathf.Max(0f, g.Bored - dt);

            // Eyes
            int seen = -1;
            for (int p = 0; p < 2; p++)
            {
                var t = P[p];
                if (!Over && g.Mode != Mode.Proud && t.Loose && House.Inside(t.Pos) && Lights(g, t.Pos))
                {
                    float far = (t.Pos - g.Pos).magnitude, sure = Mathf.Lerp(Rules.SureNear, Rules.SureFar, Mathf.InverseLerp(1f, Rules.Torch, far));
                    g.Sure[p] = Mathf.Min(1f, g.Sure[p] + dt / sure * (t.Running || t.Act != Act.Free ? 1.4f : 1f));
                    if (seen < 0 || g.Sure[p] > g.Sure[seen]) seen = p;
                }
                else g.Sure[p] = Mathf.Max(0f, g.Sure[p] - dt * Rules.Forget);
            }

            float speed = 0f;
            Vector2 to = g.Pos;
            float look = g.Yaw, turn = 220f;
            if (g.Mode != Mode.Chase && seen >= 0)
            {
                if (g.Sure[seen] >= 1f)
                {
                    g.Mode = Mode.Chase; g.T = 0f; g.Lost = 0f; g.After = seen; g.Goal = P[seen].Pos;
                    Tell(Ev.Spot, seen, g.N, g.Pos);
                }
                else if (g.Sure[seen] > (g.Bored > 0f ? 0.8f : 0.35f) && g.Mode != Mode.Go)
                {
                    if (g.Mode == Mode.Stroll) Tell(Ev.Hm, seen, g.N, g.Pos);
                    if (g.Mode != Mode.Wonder) g.T = 0f;
                    g.Mode = Mode.Wonder;
                    g.Goal = P[seen].Pos;
                }
            }
            switch (g.Mode)
            {
                case Mode.Stroll:
                    var round = House.Rounds[g.N];
                    to = round[g.Leg];
                    speed = Rules.Stroll;
                    if ((to - g.Pos).sqrMagnitude > 0.09f) break;
                    if (g.N == 0) { Settle(g); return; }
                    g.Leg = (g.Leg + 1) % round.Length;
                    g.T = 0f;
                    if (g.Leg % 3 == 0) { g.Mode = Mode.Look; g.Base = g.Yaw; g.T = Rules.Look * 0.4f; g.Goal = g.Pos; }
                    break;
                case Mode.Wonder:
                    look = Way(g.Goal - g.Pos, g.Yaw);
                    if (g.T > 0.65f) { g.Mode = Mode.Go; g.T = 0f; }
                    break;
                case Mode.Go:
                    to = g.Goal;
                    speed = Rules.Hasten;
                    if ((to - g.Pos).sqrMagnitude < 0.3f || g.T > 14f) { g.Mode = Mode.Look; g.T = 0f; g.Base = g.Yaw; }
                    break;
                case Mode.Look:
                    look = g.Base + 85f * Mathf.Sin(g.T * Mathf.PI * 2f / Rules.Look);
                    turn = 260f;
                    if (g.T >= Rules.Look) { if (g.Goal != g.Pos) g.Bored = Rules.Bored; g.Mode = Mode.Stroll; g.T = 0f; }
                    break;
                case Mode.Chase:
                    var foe = P[g.After];
                    bool sees = seen == g.After || foe.Loose && House.Inside(foe.Pos) && (foe.Pos - g.Pos).sqrMagnitude < 36f && Mathf.Abs(Mathf.DeltaAngle(g.Yaw, Way(foe.Pos - g.Pos, 0f))) < 70f && House.Sees(g.Pos, foe.Pos, true, Open);
                    if (sees || g.Lost < 0.45f) g.Goal = foe.Pos;
                    g.Lost = sees ? 0f : g.Lost + dt;
                    if (!foe.Loose || !House.Inside(foe.Pos) || g.Lost > Rules.Lose || Over)
                    {
                        g.Goal = Paths.Stand(new Vector2(Mathf.Clamp(g.Goal.x, House.Left + 0.6f, House.Right - 0.6f), Mathf.Clamp(g.Goal.y, House.Front + 0.6f, House.Back - 0.6f)), Open);
                        g.Mode = foe.Loose && House.Inside(foe.Pos) ? Mode.Go : Mode.Look; g.T = 0f; g.Base = g.Yaw; g.Sure[0] = Mathf.Min(g.Sure[0], 0.3f); g.Sure[1] = Mathf.Min(g.Sure[1], 0.3f);
                        Tell(Ev.Lost, g.After, g.N, g.Pos);
                        break;
                    }
                    to = g.Goal;
                    speed = g.T < Rules.Gasp ? 0f : Rules.Chase * Mathf.Clamp01(0.4f + (g.T - Rules.Gasp) * 1.4f);
                    if (speed <= 0f) look = Way(foe.Pos - g.Pos, g.Yaw);
                    turn = 420f;
                    if ((foe.Pos - g.Pos).sqrMagnitude < Rules.CatchNear * Rules.CatchNear && sees && g.T > Rules.Gasp) { Catch(g, foe); return; }
                    break;
                case Mode.Proud:
                    if (g.T > 2.4f) { g.Mode = Mode.Stroll; g.T = 0f; }
                    break;
            }
            if (speed > 0f)
            {
                var next = Paths.Next(g.Pos, to, Open);
                var off = next - g.Pos;
                if (off.sqrMagnitude > 1e-6f)
                {
                    look = Way(off, g.Yaw);
                    // Turning comes before walking
                    speed *= Mathf.Clamp01(1.25f - Mathf.Abs(Mathf.DeltaAngle(g.Yaw, look)) / 90f);
                }
                g.Speed = Mathf.MoveTowards(g.Speed, speed, 9f * dt);
                g.Pos = House.Clear(g.Pos + Vector2.ClampMagnitude(off, g.Speed * dt), 0.27f, Open);
            }
            else g.Speed = Mathf.MoveTowards(g.Speed, 0f, 12f * dt);
            g.Yaw = Mathf.Repeat(Mathf.MoveTowardsAngle(g.Yaw, look, turn * dt) + 180f, 360f) - 180f;
        }

        static float Way(Vector2 off, float otherwise) => off.sqrMagnitude < 1e-6f ? otherwise : Mathf.Atan2(off.y, off.x) * Mathf.Rad2Deg;

        /// <summary>Back into the chair.</summary>
        static void Settle(Guard g) { g.Mode = Mode.Sleep; g.T = 0f; g.Pos = House.Bed; g.Yaw = House.BedTurn - 360f; g.Speed = 0f; g.Sure[0] = g.Sure[1] = 0f; }

        void Catch(Guard g, Thief foe)
        {
            g.Mode = Mode.Proud; g.T = 0f; g.Speed = 0f; g.Sure[0] = g.Sure[1] = 0f; g.Lost = 0f;
            Tell(Ev.Caught, foe.Who, g.N, foe.Pos);
            SpillAll(foe);
            Change(foe, Act.Held);
            foe.Vel = Vector2.zero;
            foe.Safe = Rules.Safe;
            foreach (var other in G) if (other != g && other.Mode == Mode.Chase && other.After == foe.Who) { other.Mode = Mode.Look; other.T = 0f; other.Base = other.Yaw; }
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | (Open ? 2 : 0) | Fallen << 2 | Winner + 1 << 6;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Over = (all & 1) != 0; Open = (all & 2) != 0; Fallen = all >> 2 & 15; Winner = Mathf.Clamp((all >> 6) - 1, -1, 1);
            t.Do(ref Crack); t.Do(ref Bell);
            t.Open(); for (int r = 0; r < House.Rooms; r++) { t.Rare(ref Lit[r]); t.Rare(ref Rings[r]); } t.Close();
            int whom = 0;
            for (int r = 0; r < House.Rooms; r++) whom |= byWhom[r] << r;
            t.Do(ref whom);
            for (int r = 0; r < House.Rooms; r++) byWhom[r] = whom >> r & 1;
            foreach (var p in P) p.Sync(t);
            foreach (var g in G) g.Sync(t);
            // Four bits a piece: who has it (0: nobody), whether it is in a car, whether it was moved. And where, if it lies about.
            for (int i = 0; i < Loot.Length; i += 6)
            {
                int bits = 0;
                for (int k = 0; k < 6 && i + k < Loot.Length; k++) { var l = Loot[i + k]; bits |= (l.By + 1 | (l.Safe ? 4 : 0) | (l.Moved ? 8 : 0)) << k * 4; }
                t.Do(ref bits);
                for (int k = 0; k < 6 && i + k < Loot.Length; k++)
                {
                    int b = bits >> k * 4 & 15;
                    ref var l = ref Loot[i + k];
                    l.By = Mathf.Min(b & 3, 2) - 1; l.Safe = (b & 4) != 0; l.Moved = (b & 8) != 0;
                    if (l.There && l.Moved) t.Do(ref l.Pos); else if (!t.Writing) l.Pos = l.There ? House.Pieces[i + k].At : Vector2.zero;
                }
            }
            for (int i = 0; i < Worth.Length; i += 2)
            {
                // Fifties: twice twelve bits
                int two = Worth[i] / 50 | (i + 1 < Worth.Length ? Worth[i + 1] / 50 : 0) << 12;
                t.Do(ref two);
                Worth[i] = (two & 4095) * 50; if (i + 1 < Worth.Length) Worth[i + 1] = (two >> 12) * 50;
            }
            Moments.Sync(t);
        }
    }
}
