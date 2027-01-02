using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Lunar.Sim
{
    /// <summary>What has just happened. Who is one of the two; N is what it was done with, or how many points it gave.</summary>
    public enum Ev
    {
        /// <summary>It is down. N: points for how soft it was.</summary>
        Down,
        /// <summary>It is down, in pieces.</summary>
        Crash,
        /// <summary>The first foot on the moon. Somebody hops, and comes down again.</summary>
        Foot, Hop, Thud,
        /// <summary>N: which sample.</summary>
        Dug, Dropped,
        /// <summary>The bag is empty, and it's all in the lander. N: how many kilos of samples.</summary>
        Stowed,
        /// <summary>A fuel can has gone into the tank. N: how much it added.</summary>
        Fuel,
        /// <summary>N: 1 if it was the first on the hill.</summary>
        Flag,
        /// <summary>They have knocked the other one over. N: what that one lost, or -1.</summary>
        Bump,
        /// <summary>There's nothing to do here. Full: it doesn't fit into the bag.</summary>
        No, Full,
        Lift, Fell,
        /// <summary>Not a drop left.</summary>
        Dry,
        /// <summary>Through the hoop. N: 1 if they were the first.</summary>
        Home,
        Hurry,
        /// <summary>It's over.</summary>
        End,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector3 At;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 5 | N + 1 << 6;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 31, 0, (int)Ev.End); Who = what >> 5 & 1; N = Mathf.Clamp((what >> 6) - 1, -1, 200);
            t.Do(ref At);
        }
    }

    /// <summary>
    /// Two people race to the moon and back, in steps of a sixtieth of a second. Nothing here knows about the screen. The same two sticks
    /// always give the same game: the only dice are thrown before it begins.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Racer[] P = { new Racer(0), new Racer(1) };
        public readonly Sample[] Samples = new Sample[Luna.Samples];
        /// <summary>Where each of them has to fly through.</summary>
        public readonly Vector3[] Hoops = new Vector3[2];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 16;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public float Time => Tick * Rules.Frame;
        /// <summary>Until it's over: less when one of them is back.</summary>
        public float Left { get; private set; } = Rules.Seconds;
        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. Who has won, only the host says. -1: this is the host's.</summary>
        public int Led = -1;

        public Game(int seed)
        {
            var starts = new Vector2[2];
            Luna.Scatter(new Dice(seed), Samples, Hoops, starts);
            for (int p = 0; p < 2; p++)
            {
                P[p].Pos = new Vector3(starts[p].x, Rules.StartHigh, starts[p].y);
                var way = (Luna.Pads[p] - starts[p]).normalized;
                way = (way + Vector2.Perpendicular(way) * 0.6f).normalized * Rules.StartSpeed;
                P[p].Vel = new Vector3(way.x, -1.5f, way.y);
            }
        }

        void Tell(Ev kind, int who, int n, Vector3 at)
        {
            var e = new Event { Kind = kind, Who = who, N = n, At = at };
            Events.Add(e);
            Moments.Add(e);
        }

        // ---------------------------------------------------------------- what is where

        bool Bagged(int i, int p) => Samples[i].By == p && !Samples[i].Stowed;
        /// <summary>What the bag weighs, and how many things are in it.</summary>
        public int Kilos(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Bagged(i, p)) all += Luna.Stuffs[(int)Samples[i].Kind].Kilos; return all; }
        public int Many(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Bagged(i, p)) all++; return all; }
        /// <summary>How many fuel cans are in the bag.</summary>
        public int Cans(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Bagged(i, p) && Samples[i].Kind == Kind.Fuel) all++; return all; }
        /// <summary>Kilos of samples already in the lander.</summary>
        public int Stored(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == p && Samples[i].Stowed && Samples[i].Kind != Kind.Fuel) all += Luna.Stuffs[(int)Samples[i].Kind].Kilos; return all; }
        /// <summary>Kilos of samples they'd have to lift if they took off with all they have. Fuel cans stay behind.</summary>
        public int Cargo(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == p && Samples[i].Kind != Kind.Fuel) all += Luna.Stuffs[(int)Samples[i].Kind].Kilos; return all; }
        /// <summary>What they have in the bag and in the lander is worth this much. It counts once it's home.</summary>
        public int Worth(int p) { int all = 0; for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == p) all += Luna.Stuffs[(int)Samples[i].Kind].Points; return all; }
        /// <summary>What they have for sure.</summary>
        public int Points(int p) { var me = P[p]; return me.Smooth + me.Gas + me.Ring + me.Flag + me.First + (me.Stage == Stage.Home ? Worth(p) : 0); }

        /// <summary>What there is in the tank for the way up.</summary>
        public float Tank(int p) => P[p].Split ? P[p].Fuel : Mathf.Max(P[p].Fuel, Rules.Reserve);
        /// <summary>About how much fuel it takes to get so many kilos home, for somebody who doesn't waste much of it.</summary>
        public static float Needs(int kilos)
        {
            // A long burn, and then as far as it goes by itself
            float up = Rules.LiftPush / (1f + kilos * Rules.Kilo) - Rules.Gravity;
            if (up < 0.1f) return 999f; // no tank is big enough
            float v = Mathf.Sqrt(2f * Rules.HoopHigh / (1f / up + 1f / Rules.Gravity));
            return v / up * Rules.LiftBurn * 1.22f + 2f;
        }
        /// <summary>How many kilos that is enough for.</summary>
        public static int Lifts(float fuel) { int k = 0; while (Needs(k + 1) <= fuel) k++; return k; }

        /// <summary>The sample they could dig up from here, or -1.</summary>
        public int Nearest(int p)
        {
            int best = -1;
            float least = Rules.Reach * Rules.Reach;
            for (int i = 0; i < Samples.Length; i++)
            {
                if (Samples[i].By >= 0) continue;
                float far = (Samples[i].Pos - P[p].Flat).sqrMagnitude;
                if (far < least) { least = far; best = i; }
            }
            return best;
        }

        public bool Fits(int p, int sample) => Kilos(p) + Luna.Stuffs[(int)Samples[sample].Kind].Kilos <= Rules.Bag;
        /// <summary>Who had their flag up first, or -1.</summary>
        public int Flagged => P[0].Flag > 0 ? 0 : P[1].Flag > 0 ? 1 : -1;
        public bool AtHill(int p) => Flagged < 0 && (P[p].Flat - Luna.Hill).sqrMagnitude < Rules.FlagNear * Rules.FlagNear;
        public bool AtLadder(int p) => (P[p].Flat - P[p].Site).sqrMagnitude < Rules.Ladder * Rules.Ladder;
        /// <summary>How far it is from the lander to the ground.</summary>
        public float High(int p) => Mathf.Max(0f, P[p].Pos.y - Luna.At(P[p].Flat));
        /// <summary>How long it takes them to do what they are at.</summary>
        public float Takes(int p)
        {
            switch (P[p].Stage)
            {
                case Stage.Tape: return Rules.TapeUp;
                case Stage.Out: return Rules.Out;
                case Stage.Dig: return P[p].Digs < 0 ? 1f : Rules.Dig + Rules.DigKilo * Luna.Stuffs[(int)Samples[P[p].Digs].Kind].Kilos;
                case Stage.Plant: return Rules.PlantFor;
                case Stage.In: return Rules.In;
                case Stage.Stow: return Rules.Stow;
                case Stage.Down: return Rules.DownFor;
                case Stage.Fell: return Rules.Again;
                default: return 0f;
            }
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            const float dt = Rules.Frame;
            if (!Over)
            {
                float was = Left;
                Left = Mathf.Max(0f, Left - dt);
                if (was > Rules.HurryLeft && Left <= Rules.HurryLeft) Tell(Ev.Hurry, 0, -1, Vector3.zero);
            }
            Move(P[0], a, dt);
            Move(P[1], b, dt);
            Meet();
            if (Over || Led >= 0) return;
            if (Left <= 0f || P[0].Stage == Stage.Home && P[1].Stage == Stage.Home) Finish();
        }

        void Finish()
        {
            Over = true;
            int a = Points(0), b = Points(1);
            Winner = a == b ? -1 : a > b ? 0 : 1;
            Tell(Ev.End, Mathf.Max(0, Winner), -1, Vector3.zero);
        }

        static void Change(Racer me, Stage to) { me.Stage = to; me.T = 0f; if (to != Stage.Dig) me.Digs = -1; }

        void Move(Racer me, Stick s, float dt)
        {
            var was = me.Held;
            me.Held = s;
            me.T += dt;
            me.Safe = Mathf.Max(0f, me.Safe - dt);
            me.Burns = me.Gentles = false;
            if (Over) s = was = default;
            bool use = s.Use && !was.Use, drop = s.Drop && !was.Drop;
            switch (me.Stage)
            {
                case Stage.Land: Fly(me, s, dt); break;
                case Stage.Tape: if (me.T >= Rules.TapeUp) Change(me, Stage.Out); break;
                case Stage.Out:
                    if (me.T < Rules.Out) break;
                    Change(me, Stage.Foot);
                    var foot = me.Site + Way(Luna.Fronts[me.Who]) * (Rules.Wide + 0.6f);
                    me.Pos = new Vector3(foot.x, Luna.At(foot), foot.y); me.Vel = Vector3.zero; me.Yaw = Luna.Fronts[me.Who];
                    Tell(Ev.Foot, me.Who, -1, me.Pos);
                    break;
                case Stage.Foot:
                    if (drop) { if (Many(me.Who) > 0) Drop(me, Last(me.Who), 1.1f); else Tell(Ev.No, me.Who, -1, me.Pos); }
                    Walk(me, s, was, dt);
                    if (use && !me.Air) Hands(me);
                    break;
                case Stage.Dig: case Stage.Plant: case Stage.In: case Stage.Stow:
                    // Only as long as they keep at it
                    Walk(me, default, was, dt);
                    if (!s.Use) { Change(me, Stage.Foot); break; }
                    if (me.Stage == Stage.Dig && Samples[me.Digs].By >= 0 || me.Stage == Stage.Plant && Flagged >= 0) { Change(me, Stage.Foot); Tell(Ev.No, me.Who, -1, me.Pos); break; }
                    if (me.T >= Takes(me.Who)) Done(me);
                    break;
                case Stage.Down:
                    Walk(me, default, was, dt);
                    if (me.T >= Rules.DownFor) Change(me, Stage.Foot);
                    break;
                case Stage.Lift:
                    if (drop) Drop(me, Last(me.Who), 0f);
                    Fly(me, s, dt);
                    break;
                case Stage.Fell: if (me.T >= Rules.Again) { Change(me, Stage.Lift); me.Fuel = Mathf.Max(me.Fuel, Rules.Reserve); } break;
                case Stage.Home:
                    // It hangs there, in the hoop
                    var to = Hoops[me.Who];
                    me.Vel = Vector3.MoveTowards(me.Vel, (to - me.Pos) * 1.5f, 14f * dt);
                    me.Pos += me.Vel * dt;
                    me.Lean = Vector2.MoveTowards(me.Lean, Vector2.zero, Rules.LeanSpeed * dt);
                    break;
            }
        }

        static Vector2 Way(float yaw) => new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad));

        // ---------------------------------------------------------------- flying

        void Fly(Racer me, Stick s, float dt)
        {
            bool up = me.Stage == Stage.Lift;
            int p = me.Who;
            var steer = Vector2.ClampMagnitude(s.Move, 1f);
            // On the ground it stands
            bool stands = up && High(p) < 0.05f && me.Vel.sqrMagnitude < 0.01f;
            if (stands && me.Fuel <= 0f) { Fall(me); return; }
            me.Lean = Vector2.MoveTowards(me.Lean, stands ? Vector2.zero : steer * Rules.Lean, Rules.LeanSpeed * dt);
            float weight = up ? 1f + Cargo(p) * Rules.Kilo : 1f;
            if (me.Fuel > 0f && (s.Burn || s.Gentle))
            {
                me.Burns = s.Burn; me.Gentles = !s.Burn;
                me.Fuel -= (up ? s.Burn ? Rules.LiftBurn : Rules.LiftBurnGentle : s.Burn ? Rules.Burn : Rules.BurnGentle) * dt;
                if (me.Fuel <= 0f) { me.Fuel = 0f; Tell(Ev.Dry, p, -1, me.Pos); }
            }
            float push = (me.Burns ? up ? Rules.LiftPush : Rules.Push : me.Gentles ? up ? Rules.LiftGentle : Rules.Gentle : 0f) / weight;
            if (stands && push <= Rules.Gravity) { me.Vel = Vector3.zero; return; }
            me.Vel += (Racer.Up(me.Lean) * push - Vector3.up * Rules.Gravity) * dt;
            var flat = new Vector2(me.Vel.x, me.Vel.z);
            if (steer.sqrMagnitude > 0.01f) flat += steer * (Rules.Jets * dt); else flat = Vector2.MoveTowards(flat, Vector2.zero, Rules.Brake * dt);
            // Two of them don't fly through each other
            var foe = P[1 - p];
            var off = me.Flat - (foe.Walks || foe.Stage == Stage.Home ? foe.Site : foe.Flat);
            float under = foe.Flies ? foe.Pos.y : Luna.At(foe.Site);
            if (foe.Stage != Stage.Home && Mathf.Abs(me.Pos.y - under) < 5.5f && off.sqrMagnitude < 49f) flat += (off.sqrMagnitude > 0.01f ? off.normalized : Way(Luna.Fronts[p] + 180f)) * (9f * dt);
            me.Vel = Vector3.ClampMagnitude(new Vector3(flat.x, me.Vel.y, flat.y), Rules.Fastest);
            var from = me.Pos;
            me.Pos += me.Vel * dt;
            // The room ends somewhere
            var at = me.Flat;
            if (at.sqrMagnitude > Luna.Edge * Luna.Edge) { at = Luna.Inside(at); var rim = at.normalized; float outward = Vector2.Dot(flat, rim); if (outward > 0f) flat -= rim * outward; me.Vel = new Vector3(flat.x, me.Vel.y, flat.y); me.Pos = new Vector3(at.x, me.Pos.y, at.y); }
            float top = Rules.HoopHigh + 12f;
            if (me.Pos.y > top) { me.Pos.y = top; me.Vel.y = Mathf.Min(me.Vel.y, 0f); }

            if (up && Through(from, me.Pos, Hoops[p])) { Dock(me); return; }
            if (High(p) > 0.001f || me.Vel.y > 0f) return;
            if (!up) Touch(me); else if (me.T < 1f && me.Vel.y > -1f) { me.Pos.y = Luna.At(at); me.Vel = Vector3.zero; } else Fall(me);
        }

        /// <summary>From below or from above, or it has touched the middle.</summary>
        static bool Through(Vector3 from, Vector3 to, Vector3 hoop)
        {
            // The middle of the lander, not its feet
            from.y += 1.2f; to.y += 1.2f;
            if ((to - hoop).sqrMagnitude < 2.4f * 2.4f) return true;
            if (from.y < hoop.y == to.y < hoop.y) return false;
            var at = Vector3.Lerp(from, to, Mathf.InverseLerp(from.y, to.y, hoop.y)) - hoop;
            return at.x * at.x + at.z * at.z < Rules.HoopWide * Rules.HoopWide;
        }

        void Touch(Racer me)
        {
            var at = me.Flat;
            var up = Racer.Up(me.Lean);
            float fall = -me.Vel.y, slide = new Vector2(me.Vel.x, me.Vel.z).magnitude, tilt = Vector3.Angle(up, Luna.Up(at, 3f)), off = (at - Luna.Pads[me.Who]).magnitude;
            me.Wreck = fall > Rules.FallWreck || slide > Rules.SlideWreck || tilt > Rules.TiltWreck;
            me.Smooth = me.Wreck ? 0 : Mathf.RoundToInt(Rules.Soft * (1f - Mathf.InverseLerp(Rules.FallSoft, Rules.FallHard, fall)) * (1f - 0.6f * Mathf.InverseLerp(Rules.SlideSoft, Rules.SlideHard, slide)) * (1f - 0.5f * Mathf.InverseLerp(Rules.TiltSoft, Rules.TiltHard, tilt)));
            if (me.Wreck) me.Fuel = Mathf.Max(0f, me.Fuel - Rules.Leak);
            me.Gas = Mathf.RoundToInt(me.Fuel);
            me.Ring = 0;
            for (int i = Rules.RingRadius.Length - 1; i >= 0; i--) if (off < Rules.RingRadius[i]) me.Ring = Rules.RingPoints[i];
            me.Touch = new Vector3(fall, slide, off);
            me.Site = at; me.Pos = new Vector3(at.x, Luna.At(at), at.y); me.Vel = Vector3.zero; me.Lean = Vector2.zero;
            Change(me, me.Wreck ? Stage.Tape : Stage.Out);
            Tell(me.Wreck ? Ev.Crash : Ev.Down, me.Who, me.Smooth, me.Pos);
        }

        void Fall(Racer me)
        {
            me.Pos.y = Luna.At(me.Flat); me.Vel = Vector3.zero; me.Lean = Vector2.zero;
            int worst = -1;
            for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == me.Who && Samples[i].Kind != Kind.Fuel && (worst < 0 || Luna.Stuffs[(int)Samples[i].Kind].Kilos > Luna.Stuffs[(int)Samples[worst].Kind].Kilos)) worst = i;
            Drop(me, worst, 3.5f);
            Change(me, Stage.Fell);
            Tell(Ev.Fell, me.Who, -1, me.Pos);
        }

        void Dock(Racer me)
        {
            bool first = P[1 - me.Who].Stage != Stage.Home;
            me.First = first ? Rules.First : 0;
            if (first) Left = Mathf.Min(Left, Rules.LastCall);
            Change(me, Stage.Home);
            Tell(Ev.Home, me.Who, first ? 1 : 0, me.Pos);
        }

        // ---------------------------------------------------------------- on foot

        void Walk(Racer me, Stick s, Stick was, float dt)
        {
            var move = Vector2.ClampMagnitude(s.Move, 1f);
            float pace = 1f - Rules.Heavy * Kilos(me.Who) / Rules.Bag;
            var flat = new Vector2(me.Vel.x, me.Vel.z);
            float ground = Luna.At(me.Flat);
            bool air = me.Pos.y > ground + 0.02f || me.Vel.y > 0.01f;
            if (move.sqrMagnitude > 0.02f)
            {
                me.Yaw = Mathf.MoveTowardsAngle(me.Yaw, Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg, (air ? 300f : 700f) * dt);
                me.Yaw = Mathf.Repeat(me.Yaw + 180f, 360f) - 180f;
            }
            if (!air)
            {
                flat = Vector2.MoveTowards(flat, move * (Rules.Walk * pace), Rules.Grip * dt);
                if (s.Burn && !was.Burn)
                {
                    me.Vel.y = Rules.HopUp;
                    if (move.sqrMagnitude > 0.02f) flat = move * (Rules.Hop * pace);
                    air = true;
                    Tell(Ev.Hop, me.Who, -1, me.Pos);
                }
            }
            else flat = Vector2.MoveTowards(flat, move.sqrMagnitude > 0.02f ? move * Mathf.Max(flat.magnitude, Rules.Walk * pace) : flat, Rules.AirGrip * dt);
            var at = Clear(me.Flat + flat * dt);
            ground = Luna.At(at);
            float high = me.Pos.y;
            if (air)
            {
                me.Vel.y -= Rules.HopGravity * dt;
                high += me.Vel.y * dt;
                if (high <= ground && me.Vel.y <= 0f) { high = ground; me.Vel.y = 0f; Tell(Ev.Thud, me.Who, -1, new Vector3(at.x, ground, at.y)); }
                else high = Mathf.Max(high, ground);
            }
            else { high = ground; me.Vel.y = 0f; }
            me.Vel = new Vector3(flat.x, me.Vel.y, flat.y);
            me.Pos = new Vector3(at.x, high, at.y);
        }

        /// <summary>Not off the sheet, and not through a lander.</summary>
        Vector2 Clear(Vector2 at)
        {
            at = Luna.Inside(at);
            foreach (var p in P)
            {
                if (!p.Landed) continue;
                var off = at - p.Site;
                if (off.sqrMagnitude >= Rules.Wide * Rules.Wide) continue;
                at = p.Site + (off.sqrMagnitude > 1e-4f ? off.normalized : Way(Luna.Fronts[p.Who])) * Rules.Wide;
            }
            return at;
        }

        /// <summary>Use has just been pressed: what lies here comes first, then the flag, then the lander: with something in the bag it goes in there, with none they climb in themselves.</summary>
        void Hands(Racer me)
        {
            int p = me.Who, near = Nearest(p);
            if (near >= 0 && Fits(p, near)) { Change(me, Stage.Dig); me.Digs = near; Face(me, Samples[near].Pos); }
            else if (AtHill(p)) { Change(me, Stage.Plant); Face(me, Luna.Hill); }
            else if (AtLadder(p)) { Change(me, Many(p) > 0 ? Stage.Stow : Stage.In); Face(me, me.Site); }
            else Tell(near >= 0 ? Ev.Full : Ev.No, p, near, me.Pos);
        }

        static void Face(Racer me, Vector2 to)
        {
            to -= me.Flat;
            if (to.sqrMagnitude > 0.01f) me.Yaw = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
        }

        void Done(Racer me)
        {
            int p = me.Who;
            switch (me.Stage)
            {
                case Stage.Dig:
                    int n = me.Digs, last = 0;
                    for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == p) last = Mathf.Max(last, Samples[i].Nth);
                    Samples[n].By = p; Samples[n].Nth = last + 1;
                    Tell(Ev.Dug, p, n, me.Pos);
                    Change(me, Stage.Foot);
                    break;
                case Stage.Plant:
                    me.Flag = Rules.Flag;
                    Tell(Ev.Flag, p, 1, me.Pos);
                    Change(me, Stage.Foot);
                    break;
                case Stage.Stow:
                    Stow(me);
                    Change(me, Stage.Foot);
                    break;
                default:
                    Change(me, Stage.Lift);
                    me.Fuel = Mathf.Max(me.Fuel, Rules.Reserve);
                    me.Pos = new Vector3(me.Site.x, Luna.At(me.Site), me.Site.y); me.Vel = Vector3.zero; me.Lean = Vector2.zero; me.Yaw = Luna.Fronts[p];
                    Tell(Ev.Lift, p, -1, me.Pos);
                    break;
            }
        }

        /// <summary>All that's in the bag goes into the lander, and the fuel cans into its tank.</summary>
        void Stow(Racer me)
        {
            int p = me.Who, kilos = 0, cans = Cans(p);
            for (int i = 0; i < Samples.Length; i++)
            {
                if (!Bagged(i, p)) continue;
                Samples[i].Stowed = true;
                if (Samples[i].Kind != Kind.Fuel) kilos += Luna.Stuffs[(int)Samples[i].Kind].Kilos;
            }
            // On top of the reserve, so that it's always worth the trip
            if (cans > 0) me.Fuel = Tank(p) + Rules.Can * cans;
            if (kilos > 0) Tell(Ev.Stowed, p, kilos, me.Pos);
            if (cans > 0) Tell(Ev.Fuel, p, Mathf.RoundToInt(Rules.Can * cans), me.Pos);
        }

        /// <summary>The latest thing in the bag, or -1. Once they fly, the latest sample on board.</summary>
        public int Last(int p) { int best = -1; for (int i = 0; i < Samples.Length; i++) if (Samples[i].By == p && Samples[i].Stowed == P[p].Split && !(Samples[i].Stowed && Samples[i].Kind == Kind.Fuel) && (best < 0 || Samples[i].Nth > Samples[best].Nth)) best = i; return best; }

        /// <summary>It falls out of the bag, or off the lander, so far ahead of them.</summary>
        void Drop(Racer me, int n, float far)
        {
            if (n < 0) return;
            ref var it = ref Samples[n];
            it.By = -1; it.Nth = 0; it.Stowed = false; it.Moved = true;
            it.Pos = Clear(me.Flat + me.Ahead * far);
            Tell(Ev.Dropped, me.Who, n, me.Pos);
        }

        /// <summary>They don't walk through each other, and whoever hops into the other one knocks them over.</summary>
        void Meet()
        {
            if (!P[0].Walks || !P[1].Walks) return;
            var off = P[1].Flat - P[0].Flat;
            float far = off.magnitude, high = P[1].Pos.y - P[0].Pos.y;
            if (Mathf.Abs(high) > 1.6f || far >= Rules.Bump) return;
            var way = far > 0.001f ? off / far : Vector2.right;
            // Whoever is higher up in the air
            for (int k = 0; k < 2; k++)
            {
                int p = high > 0f ? 1 - k : k;
                Racer me = P[p], foe = P[1 - p];
                if (!me.Air || me.Stage != Stage.Foot || foe.Stage == Stage.Down || foe.Safe > 0f || new Vector2(me.Vel.x, me.Vel.z).magnitude < 1.5f) continue;
                int lost = Last(foe.Who);
                var push = p == 0 ? way : -way;
                foe.Yaw = Mathf.Atan2(-push.y, -push.x) * Mathf.Rad2Deg;
                Change(foe, Stage.Down);
                foe.Safe = Rules.Safe;
                foe.Vel = new Vector3(push.x * Rules.BumpSpeed, Mathf.Max(foe.Vel.y, 1.1f), push.y * Rules.BumpSpeed);
                if (lost >= 0) Drop(foe, lost, 0.9f);
                Tell(Ev.Bump, p, lost, foe.Pos);
                return;
            }
            float least = Rules.Body * 2f;
            if (far >= least) return;
            for (int p = 0; p < 2; p++) { var at = Clear(P[p].Flat + way * ((least - far) * 0.5f * (p == 0 ? -1f : 1f))); P[p].Pos = new Vector3(at.x, Mathf.Max(P[p].Air ? P[p].Pos.y : -99f, Luna.At(at)), at.y); }
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | Winner + 1 << 1;
            float left = Left;
            t.Do(ref tick); t.Do(ref all); t.Do(ref left);
            Tick = tick; Over = (all & 1) != 0; Winner = Mathf.Clamp((all >> 1) - 1, -1, 1); Left = left;
            foreach (var p in P) p.Sync(t);
            // Two to a number: who has it, if it was moved, which of theirs it is, and if it's in the lander
            for (int i = 0; i < Samples.Length; i += 2)
            {
                int two = 0;
                for (int k = 0; k < 2; k++) two |= (Samples[i + k].By + 1 | (Samples[i + k].Moved ? 4 : 0) | Mathf.Min(Samples[i + k].Nth, 31) << 3 | (Samples[i + k].Stowed ? 256 : 0)) << k * 9;
                t.Do(ref two);
                for (int k = 0; k < 2; k++) { int one = two >> k * 9 & 511; ref var it = ref Samples[i + k]; it.By = Mathf.Min(one & 3, 2) - 1; it.Moved = (one & 4) != 0; it.Nth = one >> 3 & 31; it.Stowed = (one & 256) != 0; }
            }
            for (int i = 0; i < Samples.Length; i++) if (Samples[i].Moved) t.Do(ref Samples[i].Pos);
            Moments.Sync(t);
        }
    }
}
