using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Loops.Sim
{
    /// <summary>Everything that happens. Who: whose doing it is. N: which station, or which loop somebody is from.</summary>
    public enum Ev : byte
    {
        Grab, Shove, Hit,            // Hit: a player goes down. Who: whoever was hit. N: which loop whoever did it is from
        Fall, Burn, Bump,            // a player, by themselves
        Open, Shut, Free,            // a gate; Free: a hatch has been cranked open
        Fire, Off, On,               // N: which grate; gravity goes and comes back
        Back, Start,                 // the loop is over, the next begins (N)
        Escape, TimeUp,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who + 1 << 5 | N + 1 << 7;
            t.Do(ref what); t.Do(ref At);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.TimeUp); Who = Mathf.Clamp((what >> 5 & 3) - 1, -1, 1); N = (what >> 7 & 15) - 1;
        }
    }

    public enum Phase : byte { Run, Rewind, Over }

    /// <summary>
    /// The whole game: two players on a ship whose last 25 seconds happen over and over, and everybody they were before, 60
    /// steps a second. A past self doesn't think. It does what was written down, and nothing can stop it: whatever was open for it is
    /// open again, because whoever held it does that again too. Only the two players can be hit, also by what the other one once was.
    /// </summary>
    public sealed class Voyage : ITold<Event>
    {
        public readonly int Seed;
        public readonly Trouble Trouble;
        /// <summary>
        /// On a machine that isn't the host's: who plays there, or 2 if nobody does. What happens to them can be foreseen, and so can
        /// the ship and everybody from earlier loops. Whether the other one is hit or falls, and who gets away, can't: they
        /// wait there for the host's word. -1: this is the host's.
        /// </summary>
        public int Led = -1;
        bool Sure(Self s) => Led < 0 || Led == s.Who;

        public int Tick { get; private set; }
        /// <summary>Which loop it is, from 1, and how many steps of it are over.</summary>
        public int Loop { get; private set; } = 1;
        public int T { get; private set; }
        public Phase Phase { get; private set; }
        /// <summary>How long it has been like that, in seconds. Only for Rewind and Over.</summary>
        public float Since { get; private set; }
        public float Time => T * Rules.Frame;
        public float Left => Mathf.Max(0f, Phase == Phase.Over ? 0f : (Rules.Loops - Loop) * (Rules.Loop + Rules.Rewind) + Rules.Loop - Time + (Phase == Phase.Rewind ? -Since : 0f));

        public readonly Self[] Live = { new Self(0) { Live = true, From = 1 }, new Self(1) { Live = true, From = 1 } };
        /// <summary>Everybody they were, the oldest first. There are Loop - 1 of each.</summary>
        public readonly Self[][] Past = { new Self[Rules.Selves], new Self[Rules.Selves] };
        /// <summary>How far each station's gate is, 0 to 1: doors, bridges, shutters, hatches.</summary>
        public readonly float[] Open = new float[Deck.Stations];
        /// <summary>How far each of the two hatches has been cranked.</summary>
        public readonly float[] Crank = new float[2];
        /// <summary>How many have hold of each station right now.</summary>
        public readonly int[] Held = new int[Deck.Stations];
        /// <summary>How far each got at best: metres, and ten more for the hatch.</summary>
        public readonly float[] Best = new float[2];
        /// <summary>Both only wait, so time flies.</summary>
        public bool Hurried { get; private set; }

        public bool Over => Phase == Phase.Over;
        public bool Escaped { get; private set; }
        public int Winner { get; private set; } = -1;
        public bool Done => Over && Since >= (Escaped ? Rules.Finale : Rules.Finale * 0.6f);

        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);
        /// <summary>
        /// All that each of them did in each loop, step by step. That's far too long for a word: every machine writes its own, and with
        /// every word come the last few steps as they really were.
        /// </summary>
        public readonly Note[][][] Log = { Blank(), Blank() };
        const int Told = 6;
        static Note[][] Blank() { var a = new Note[Rules.Loops][]; for (int i = 0; i < a.Length; i++) a[i] = new Note[Rules.Ticks]; return a; }
        /// <summary>How far doors, bridges and shutters were in each step of this loop and of the last. That's what the bot remembers of it.</summary>
        readonly byte[][][] opened = { Fresh(), Fresh() };
        public byte[][] Was => opened[Loop - 1 & 1];
        static byte[][] Fresh() { var a = new byte[6][]; for (int i = 0; i < 6; i++) a[i] = new byte[Rules.Ticks]; return a; }

        public Voyage(int seed)
        {
            Seed = seed;
            Trouble = new Trouble(seed);
            for (int p = 0; p < 2; p++) for (int i = 0; i < Rules.Selves; i++) Past[p][i] = new Self(p) { From = i + 1, Act = Act.Gone, Notes = Log[p][i] };
            Wake();
        }

        void Say(Ev kind, int who, int n = -1, Vector2 at = default)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        /// <summary>Everybody back in their bunks.</summary>
        void Wake()
        {
            T = 0; Since = 0f; Phase = Phase.Run; Hurried = false;
            System.Array.Clear(Open, 0, Open.Length); System.Array.Clear(Held, 0, Held.Length); Crank[0] = Crank[1] = 0f;
            for (int p = 0; p < 2; p++)
            {
                var s = Live[p];
                s.From = Loop; s.At = Deck.Bunk(p); s.Speed = Vector2.zero; s.Yaw = 0f; s.Safe = Rules.Early; s.Wait = 0f;
                s.Do(Act.Run);
                s.Notes = Log[p][Loop - 1];
                for (int i = 0; i < Loop - 1; i++)
                {
                    var o = Past[p][i];
                    o.At = Deck.Bunk(p); o.Speed = Vector2.zero; o.Yaw = 0f; o.Safe = 0f;
                    o.Do(Act.Run);
                    o.Calm();
                    for (int t = 0; t < Warned; t++) Expect(o, t, t);
                }
            }
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            if (Phase == Phase.Rewind)
            {
                Since += Rules.Frame;
                if (Since >= Rules.Rewind) Again();
                return;
            }
            if (Phase == Phase.Over)
            {
                Since += Rules.Frame;
                if (Escaped && T < Rules.Ticks) One(default, default); // the others go on without them
                return;
            }
            bool idle = Live[0].Act == Act.Wait && Live[1].Act == Act.Wait && Mathf.Min(Live[0].Time, Live[1].Time) > Rules.WaitFirst;
            Hurried = idle;
            for (int n = idle ? Rules.Hurry : 1; n > 0 && Phase == Phase.Run && T < Rules.Ticks; n--) One(a, b);
        }

        /// <summary>What they just did, they'll now do every time.</summary>
        void Again()
        {
            Loop++;
            Wake();
            Say(Ev.Start, -1, Loop);
        }

        void One(Stick a, Stick b)
        {
            int t = T++;
            float time = t * Rules.Frame;
            for (int p = 0; p < 2; p++) for (int i = 0; i < Loop - 1; i++) Repeat(Past[p][i], t);
            Play(Live[0], a, time);
            Play(Live[1], b, time);
            Apart();
            Shoves();
            Turn();
            Tell(time);

            for (int p = 0; p < 2; p++)
            {
                var s = Live[p];
                s.Notes[t] = s.Written;
                if (!Over && s.Act != Act.Fall) Best[p] = Mathf.Max(Best[p], Mathf.Min(s.At.y, Deck.WheelZ) + (s.At.y > Deck.WheelZ - 1.5f ? 10f * Mathf.Min(1f, Mathf.Max(Crank[0], Crank[1])) : 0f));
            }
            for (int i = 0; i < 6; i++) opened[Loop & 1][i][t] = (byte)(Open[i] * 255f);
            if (Over) return;

            bool one = Live[0].Act == Act.Out, two = Live[1].Act == Act.Out;
            if (one || two)
            {
                if (Led >= 0) return;
                Phase = Phase.Over; Since = 0f; Escaped = true;
                Winner = one && two ? (Live[0].At.y == Live[1].At.y ? Tick & 1 : Live[0].At.y > Live[1].At.y ? 0 : 1) : one ? 0 : 1;
                Say(Ev.Escape, Winner, Loop, Live[Winner].At);
                // There's only room for one
                if (one && two) { var late = Live[1 - Winner]; late.Do(Act.Run); late.At.y = Deck.WheelZ; late.Speed = Vector2.zero; }
            }
            else if (T >= Rules.Ticks)
            {
                Since = 0f; Hurried = false;
                if (Loop < Rules.Loops) { Phase = Phase.Rewind; Say(Ev.Back, -1, Loop); return; }
                if (Led >= 0) return;
                Phase = Phase.Over;
                Winner = Mathf.Abs(Best[0] - Best[1]) < 0.5f ? -1 : Best[0] > Best[1] ? 0 : 1;
                Say(Ev.TimeUp, Winner);
            }
        }

        // ---------------------------------------------------------------- those who were here before

        const int Warned = (int)(Rules.Warns * 60f + 0.5f);

        /// <summary>If they push somebody then, it will be an ambush. t: which step, soon: how many steps from now.</summary>
        void Expect(Self s, int t, int soon)
        {
            if (t >= Rules.Ticks || !s.Notes[t].Known || s.Notes[t].Act != Act.Shove || s.Notes[t].Since != 0) return;
            s.Aim = soon * Rules.Frame; s.AimAt = s.Notes[t].At; s.AimYaw = s.Notes[t].Yaw;
        }

        void Repeat(Self s, int t)
        {
            s.Aim -= Rules.Frame;
            if (!s.Aims) s.Calm();
            if (s.Notes[t].Known) s.Read(s.Notes[t]); else { s.At += s.Speed * Rules.Frame; s.Since++; } // whoever came in later has missed that
            Expect(s, t + Warned, Warned);
        }

        // ---------------------------------------------------------------- the two of them

        void Play(Self s, Stick k, float time)
        {
            bool push = k.Shove && (s.Before & 1) == 0;
            s.Stick = k; s.Before = k.Buttons;
            s.Since++;
            s.Safe = Mathf.Max(0f, s.Safe - Rules.Frame); s.Wait = Mathf.Max(0f, s.Wait - Rules.Frame);
            if (push && s.Wait > 0f && s.Wait < 0.2f) s.Before &= ~1; // a little early counts too
            bool floats = Trouble.Floats(time);
            float grip = (floats ? Rules.Adrift : Rules.Accel) * Rules.Frame;
            switch (s.Act)
            {
                case Act.Run:
                case Act.Wait:
                    s.Yaw = k.Yaw;
                    if (push && s.Wait <= 0f)
                    {
                        s.Do(Act.Shove);
                        s.Speed = s.Ahead * Rules.LungeSpeed;
                        Say(Ev.Shove, s.Who, s.From, s.At);
                        break;
                    }
                    s.Speed = Vector2.MoveTowards(s.Speed, k.Way * Rules.Speed, grip);
                    if (k.Use)
                    {
                        int near = Near(s);
                        if (near >= 0) { int slot = Place(near); s.Do(Act.Hold); s.Station = near; s.Slot = slot; Say(Ev.Grab, s.Who, near, s.At); break; }
                        if (k.Move.sqrMagnitude < 0.01f) { if (s.Act != Act.Wait) s.Do(Act.Wait); break; }
                    }
                    if (s.Act == Act.Wait) s.Do(Act.Run);
                    break;
                case Act.Hold:
                    if (!k.Use || Deck.KindOf(s.Station) == Kind.Wheel && Crank[Deck.SideOf(s.Station)] >= 1f) { s.Do(Act.Run); s.Yaw = k.Yaw; s.Wait = Mathf.Max(s.Wait, Rules.LetGo); break; }
                    s.Speed = Vector2.zero;
                    s.At = Vector2.MoveTowards(s.At, Deck.At(s.Station, s.Slot), 7f * Rules.Frame);
                    s.Yaw = Mathf.MoveTowardsAngle(s.Yaw, Deck.Facing(s.Station), 900f * Rules.Frame);
                    return; // nothing burns or falls where there's something to hold
                case Act.Shove:
                    s.Speed = Vector2.MoveTowards(s.Speed, s.Ahead * Rules.Speed, (floats ? 4f : 14f) * Rules.Frame);
                    if (s.Time >= Rules.Lunge) { s.Do(Act.Run); s.Wait = Rules.ShoveWait; }
                    break;
                case Act.Down:
                    s.Speed *= floats ? 0.985f : 0.90f;
                    if (s.Time >= Rules.Down) { s.Do(Act.Run); s.Safe = Rules.Safe; }
                    break;
                case Act.Fall:
                    // Down, a hand on the edge, and up again on the side they came from
                    s.Speed = Vector2.zero;
                    s.At.y = Mathf.Lerp(s.At.y, Deck.GapFrom - 0.75f, 0.09f);
                    if (s.Time >= Rules.Falls) { s.At.y = Deck.GapFrom - 0.75f; s.Do(Act.Run); s.Safe = Rules.Safe; }
                    return;
                case Act.Out:
                    s.Speed = Vector2.zero;
                    s.At = Vector2.MoveTowards(s.At, new Vector2(0f, Deck.PodZ), 4f * Rules.Frame);
                    return;
            }

            Vector2 was = s.At;
            s.At = Deck.Go(was, s.Speed * Rules.Frame, Open);
            if (s.Act != Act.Shove) s.Speed = Vector2.ClampMagnitude((s.At - was) / Rules.Frame, s.Speed.magnitude);

            if (s.At.y > Deck.EndZ + 0.45f) { if (!Over) s.Do(Act.Out); return; }
            if (!floats && !Deck.Floor(s.At, Open))
            {
                if (!Sure(s)) { s.At = was; s.Speed = Vector2.zero; return; }
                s.Do(Act.Fall);
                Say(Ev.Fall, s.Who, -1, s.At);
                return;
            }
            Suffer(s, time, was);
        }

        /// <summary>The fires and the loose tank. was: where they were a step ago.</summary>
        void Suffer(Self s, float time, Vector2 was)
        {
            for (int f = 0; f < 2; f++)
                if (Trouble.Burns(f, time) && Mathf.Abs(s.At.y - Trouble.FireZ(f)) < Rules.FireWide && s.Safe <= 0f && s.Act != Act.Down)
                {
                    if (!Sure(s)) { s.At = was; s.Speed = Vector2.zero; break; }
                    float away = s.At.y < Trouble.FireZ(f) ? -1f : 1f;
                    s.Do(Act.Down); s.Speed = new Vector2(0f, away * 7f);
                    Say(Ev.Burn, s.Who, f, s.At);
                }
            float x = Trouble.Tank(time), off = s.At.x - x, room = Rules.TankThick + Rules.Radius;
            if (Mathf.Abs(s.At.y - Deck.TankZ) > Rules.TankLong + Rules.Radius * 0.6f || Mathf.Abs(off) > room) return;
            float roll = Trouble.TankSpeed(time);
            float side = Mathf.Abs(roll) > 0.3f ? Mathf.Sign(roll) : Mathf.Sign(off);
            if (Mathf.Abs(roll) > 1.2f && off * roll > 0f && s.Safe <= 0f && s.Act != Act.Down && Sure(s)) { s.Do(Act.Down); s.Speed = new Vector2(roll * 1.6f, 0f); Say(Ev.Bump, s.Who, -1, s.At); }
            float to = x + (off * roll > 0f || Mathf.Abs(roll) <= 0.3f ? side : -side) * room, wall = Deck.HalfWide - Rules.Radius;
            // Between the tank and the wall there's no room: out at the end of it
            if (Mathf.Abs(to) > wall) s.At.y = Deck.TankZ + (s.At.y < Deck.TankZ ? -1f : 1f) * (Rules.TankLong + Rules.Radius * 0.65f);
            else s.At.x = to;
        }

        /// <summary>The station in reach, or -1.</summary>
        public int Near(Self s)
        {
            int best = -1;
            float least = Rules.Grab;
            for (int i = 0; i < Deck.Stations; i++)
            {
                if (Deck.KindOf(i) == Kind.Plate || Deck.KindOf(i) == Kind.Wheel && Crank[Deck.SideOf(i)] >= 1f) continue;
                for (int slot = 0; slot < Deck.Slots; slot++)
                {
                    float d = (Deck.At(i, slot) - s.At).magnitude;
                    if (d < least && Deck.Sees(s.At, Deck.At(i, slot))) { least = d; best = i; }
                }
            }
            return best;
        }

        /// <summary>The first of a station's places that nobody has.</summary>
        int Place(int station)
        {
            for (int slot = 0; slot < Deck.Slots; slot++)
            {
                bool free = true;
                foreach (var s in All) if (s.On && s.Act == Act.Hold && s.Station == station && s.Slot == slot) free = false;
                if (free) return slot;
            }
            return 0;
        }

        /// <summary>Everybody there is, the players last.</summary>
        public IEnumerable<Self> All
        {
            get
            {
                for (int i = 0; i < Loop - 1; i++) for (int p = 0; p < 2; p++) yield return Past[p][i];
                yield return Live[0];
                yield return Live[1];
            }
        }

        /// <summary>The two players can't be in the same place. Past selves are no more than a drawing.</summary>
        void Apart()
        {
            Self a = Live[0], b = Live[1];
            if (a.Act == Act.Fall || b.Act == Act.Fall || a.Act == Act.Out || b.Act == Act.Out) return;
            Vector2 off = b.At - a.At;
            float d = off.magnitude, need = 2f * Rules.Radius - d;
            if (need <= 0f || !Deck.Sees(a.At, b.At)) return;
            off = d > 0.001f ? off / d : new Vector2(1f, 0f);
            float half = a.Act == Act.Hold ? 0f : b.Act == Act.Hold ? 1f : 0.5f;
            if (a.Act != Act.Hold) a.At = Deck.Go(a.At, -off * need * half, Open);
            if (b.Act != Act.Hold) b.At = Deck.Go(b.At, off * need * (1f - half), Open);
        }

        /// <summary>Players hit each other, and past selves hit players. Nobody can hit a past self.</summary>
        void Shoves()
        {
            by[0] = by[1] = 0;
            foreach (var a in All)
            {
                if (!a.On || !a.Shoves || !a.Live && !a.Aims) continue;
                var b = Live[1 - a.Who];
                if (!Sure(b) || b.Safe > 0f || b.Act == Act.Down || b.Act == Act.Fall || b.Act == Act.Out || by[b.Who] > 0) continue;
                Vector2 to = b.At - a.At, ahead = a.Ahead;
                float far = Vector2.Dot(to, ahead);
                if (far < -0.15f || far > Rules.Reach || Mathf.Abs(to.x * ahead.y - to.y * ahead.x) > Rules.Broad || !Deck.Sees(a.At, b.At)) continue;
                by[b.Who] = a.From; from[b.Who] = ahead;
            }
            for (int p = 0; p < 2; p++)
            {
                if (by[p] == 0) continue;
                Say(Ev.Hit, p, by[p], Live[p].At);
                Live[p].Do(Act.Down);
                Live[p].Speed = from[p] * Rules.Knock;
            }
        }

        readonly int[] by = new int[2];
        readonly Vector2[] from = new Vector2[2];

        // ---------------------------------------------------------------- the ship

        /// <summary>Which of them are held by somebody of whom this machine can be sure.</summary>
        readonly bool[] firm = new bool[Deck.Stations];

        void HandsOn()
        {
            System.Array.Clear(Held, 0, Held.Length); System.Array.Clear(firm, 0, firm.Length);
            foreach (var s in All)
            {
                if (!s.On) continue;
                bool sure = !s.Live || Sure(s);
                if (s.Holds) { Held[s.Station]++; firm[s.Station] |= sure; }
                if (s.Act == Act.Fall || s.Act == Act.Out) continue;
                for (int side = 0; side < 2; side++) { int plate = Deck.Station(Kind.Plate, side); if ((s.At - Deck.At(plate, 0)).sqrMagnitude < Rules.Plate * Rules.Plate) { Held[plate]++; firm[plate] |= sure; } }
            }
        }

        void Turn()
        {
            HandsOn();
            for (int i = 0; i < Deck.Stations; i++)
            {
                float was = Open[i];
                switch (Deck.KindOf(i))
                {
                    case Kind.Lever: Open[i] = Move(was, Held[i] > 0, Rules.DoorOpens, Rules.DoorShuts); break;
                    case Kind.Plate: Open[i] = Move(was, Held[i] > 0, Rules.BridgeOut, Rules.BridgeIn); break;
                    case Kind.Shutter: Open[i] = Move(was, Held[i] > 0, Rules.ShutterUp, Rules.ShutterDown); break;
                    default:
                        int side = Deck.SideOf(i);
                        bool shut = Crank[side] < 1f;
                        Crank[side] = Mathf.Min(1f, Crank[side] + Held[i] * Rules.Frame / Rules.Crank);
                        if (shut && Crank[side] >= 1f) Say(Ev.Free, side, i, Deck.At(i, 0));
                        Open[i] = Move(was, Crank[side] >= 1f, Rules.HatchOpens, 0f);
                        continue;
                }
                if (was <= 0f && Open[i] > 0f && firm[i]) Say(Ev.Open, Deck.SideOf(i), i, Deck.At(i, 0));
                if (was >= 1f && Open[i] < 1f) Say(Ev.Shut, Deck.SideOf(i), i, Deck.At(i, 0));
            }
        }

        static float Move(float now, bool held, float opens, float shuts) => Mathf.Clamp01(now + (held ? opens : -shuts) * Rules.Frame);

        void Tell(float time)
        {
            float before = time - Rules.Frame;
            for (int f = 0; f < 2; f++) if (Trouble.Burns(f, time) && !Trouble.Burns(f, before)) Say(Ev.Fire, -1, f, new Vector2(0f, Trouble.FireZ(f)));
            if (Trouble.Floats(time) != Trouble.Floats(before)) Say(Trouble.Floats(time) ? Ev.Off : Ev.On, -1);
        }

        // ---------------------------------------------------------------- over the network

        public void Sync(Tape t)
        {
            int tick = Tick, what = (int)Phase | Winner + 1 << 2 | (Escaped ? 1 << 4 : 0) | (Hurried ? 1 << 5 : 0) | Loop << 6, at = T;
            float since = Since;
            t.Do(ref tick); t.Do(ref what); t.Do(ref at); t.Do(ref since); t.Do(ref Best[0]); t.Do(ref Best[1]);
            Tick = tick; Phase = (Phase)Mathf.Clamp(what & 3, 0, 2); Winner = Mathf.Clamp((what >> 2 & 3) - 1, -1, 1); Escaped = (what >> 4 & 1) != 0; Hurried = (what >> 5 & 1) != 0;
            Loop = Mathf.Clamp(what >> 6 & 15, 1, Rules.Loops); T = Mathf.Clamp(at, 0, Rules.Ticks); Since = since;
            t.Open();
            for (int i = 0; i < Deck.Stations; i++) t.Rare(ref Open[i]);
            t.Rare(ref Crank[0]); t.Rare(ref Crank[1]);
            t.Close();
            for (int p = 0; p < 2; p++)
            {
                Live[p].Sync(t);
                Live[p].From = Loop; Live[p].Notes = Log[p][Loop - 1];
                for (int k = Mathf.Max(0, T - Told); k < T; k++) Live[p].Notes[k].Sync(t);
                for (int i = 0; i < Rules.Selves; i++)
                {
                    var s = Past[p][i];
                    if (i >= Loop - 1) { s.Act = Act.Gone; continue; }
                    s.SyncPast(t);
                    if (!t.Writing && T > 0) s.Notes[T - 1] = s.Written;
                }
            }
            Moments.Sync(t);
            if (!t.Writing) HandsOn();
        }
    }
}
