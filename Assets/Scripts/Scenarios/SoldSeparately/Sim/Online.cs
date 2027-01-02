using System;
using Den.Sim;
using Foresight;
using UnityEngine;

namespace Foam.Sim
{
    /// <summary>As much of one step of the game as it takes to draw what is between it and the next.</summary>
    public sealed class Still
    {
        public readonly Dodger[] Looks = new Dodger[2];
        public readonly Vector3[] Roots = new Vector3[2], Darts = new Vector3[Game.MostDarts];
        public readonly bool[] On = new bool[Game.MostDarts];
        public Vector3 Gun;
        public Quaternion GunTurn = Quaternion.identity;

        public void Take(Game g)
        {
            for (int i = 0; i < 2; i++) { Looks[i] = g.Look(i); Roots[i] = g.R[i].Root; }
            for (int k = 0; k < Darts.Length; k++) { Darts[k] = g.Darts[k].Pos; On[k] = g.Darts[k].On; }
            g.Blaster(out Gun, out GunTurn);
        }

        /// <summary>What somebody does, t of the way from one step to the next.</summary>
        public static Dodger Between(in Dodger a, in Dodger b, float t)
        {
            float L(float x, float y) => Mathf.LerpUnclamped(x, y, t);
            var d = b;
            d.T = L(a.T, b.T); d.For = L(a.For, b.For);
            d.Lean = Vector2.LerpUnclamped(a.Lean, b.Lean, t); d.Low = L(a.Low, b.Low); d.Flow = Vector2.LerpUnclamped(a.Flow, b.Flow, t); d.Reach = L(a.Reach, b.Reach); d.Landed = L(a.Landed, b.Landed);
            d.Stride = Mathf.Repeat(L(a.Stride, b.Stride < a.Stride - 0.5f ? b.Stride + 1f : b.Stride), 1f);
            d.Aiming = L(a.Aiming, b.Aiming); d.Yaw = L(a.Yaw, b.Yaw); d.Pitch = L(a.Pitch, b.Pitch); d.Squeeze = L(a.Squeeze, b.Squeeze); d.Kick = L(a.Kick, b.Kick); d.Rock = L(a.Rock, b.Rock); d.Fill = L(a.Fill, b.Fill); d.Load = L(a.Load, b.Load);
            d.Toss = L(a.Toss, b.Toss); d.Catch = L(a.Catch, b.Catch); d.Flung = L(a.Flung, b.Flung); d.Caught = L(a.Caught, b.Caught); d.Sting = L(a.Sting, b.Sting); d.Cheer = L(a.Cheer, b.Cheer); d.Sulk = L(a.Sulk, b.Sulk);
            d.Eyes = Vector3.LerpUnclamped(a.Eyes, b.Eyes, t);
            return d;
        }
    }

    /// <summary>How far somebody on screen still is from where they should be, since the host's last word.</summary>
    public struct Slip
    {
        public Vector3 Root;
        public Vector2 Lean;
        public float Low, Yaw, Pitch;

        public static Slip operator +(Slip a, Slip b) => new Slip { Root = a.Root + b.Root, Lean = a.Lean + b.Lean, Low = a.Low + b.Low, Yaw = a.Yaw + b.Yaw, Pitch = a.Pitch + b.Pitch };
        public static Slip operator *(Slip a, float f) => new Slip { Root = a.Root * f, Lean = a.Lean * f, Low = a.Low * f, Yaw = a.Yaw * f, Pitch = a.Pitch * f };
        public static Slip Of(in Dodger d, Vector3 root) => new Slip { Root = root, Lean = d.Lean, Low = d.Low, Yaw = d.Yaw, Pitch = d.Pitch };
        public void Onto(ref Dodger d) { d.Lean += Lean; d.Low = Mathf.Clamp01(d.Low + Low); d.Yaw += Yaw; d.Pitch += Pitch; }
    }

    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. Their own dodges and darts do the same on both,
    /// and whether they are hit too. The other one goes on as they were pushed last, until the host knows better, so whether they are
    /// hit is for the host to say: a dart that gets to them waits there for it.
    /// </summary>
    public sealed class FoamFollower : Follower<Event>
    {
        const int Mine = 1, Most = Foam.Sim.Game.MostDarts, Kept = Foam.Sim.Game.Kept;

        public Game Sim { get; private set; }
        /// <summary>The step before the latest. The picture is somewhere between the two: see Blend.</summary>
        public readonly Still Before = new Still();
        public readonly Slip[] Slips = new Slip[2];
        public readonly Vector3[] DartSlips = new Vector3[Most];
        public Vector3 GunSlip { get; private set; }
        public Quaternion GunTurnSlip { get; private set; } = Quaternion.identity;

        /// <summary>What was on screen when the host's word came.</summary>
        readonly Slip[] shown = new Slip[2];
        readonly Dodge[] doing = new Dodge[2];
        readonly Vector3[] darts = new Vector3[Most];
        readonly float[] ages = new float[Most];
        Vector3 gun;
        Quaternion gunTurn;
        int held;

        readonly Func<Stick> take;

        /// <param name="take">What the hands here want in the next step.</param>
        public FoamFollower(Func<Stick> take) : base(Rules.Frame, 0, Kept) { this.take = take; }

        protected override IGame Game => Sim;
        protected override int Count => Sim.MomentCount;
        protected override Event Happened(int n) => Sim.Moments[n % Kept];
        protected override void Begin(int id, int about) { Sim = new Game(id) { Led = Mine }; Before.Take(Sim); }
        protected override long Press(long input) => take().Pack(Sim.Shooter == Mine);

        protected override void Step(long mine)
        {
            Before.Take(Sim);
            Sim.Step(Sim.R[1 - Mine].Held, Stick.Unpack((int)mine)); // the other one's as far as anyone knows
            Sim.Events.Clear(); // they are in Events here
        }

        Slip Now(int i)
        {
            var was = Slip.Of(Before.Looks[i], Before.Roots[i]);
            return was + (Slip.Of(Sim.Look(i), Sim.R[i].Root) + was * -1f) * Blend + Slips[i];
        }

        /// <summary>Where to draw the blaster.</summary>
        public void Blaster(out Vector3 at, out Quaternion turn)
        {
            Sim.Blaster(out at, out turn);
            if ((at - Before.Gun).sqrMagnitude < 0.25f) at = Vector3.Lerp(Before.Gun, at, Blend);
            at += GunSlip;
            turn = GunTurnSlip * Q.Mix(Before.GunTurn, turn, Blend);
        }

        /// <summary>Where to draw a dart that is in the air.</summary>
        public Vector3 Dart(int k)
        {
            ref var d = ref Sim.Darts[k];
            Vector3 was = Before.On[k] ? Before.Darts[k] : d.Pos - d.Vel * Mathf.Min(d.Age, Rules.Frame);
            return Vector3.Lerp(was, d.Pos, Blend) + DartSlips[k];
        }

        protected override void Mark()
        {
            for (int i = 0; i < 2; i++) { shown[i] = Now(i); doing[i] = Sim.R[i].Now; }
            for (int k = 0; k < darts.Length; k++) { ages[k] = Sim.Darts[k].On ? Sim.Darts[k].Age : -1f; if (ages[k] >= 0f) darts[k] = Dart(k); }
            Blaster(out gun, out gunTurn);
            held = Sim.Shooter;
        }

        protected override void Settle(bool another)
        {
            if (Lead == 0) Before.Take(Sim);
            for (int i = 0; i < 2; i++)
            {
                Slips[i] = default;
                if (another) continue;
                var off = shown[i] + Now(i) * -1f;
                if (doing[i] != Sim.R[i].Now) off.Lean = Vector2.zero; // another pose altogether: the view sees to that
                if (off.Root.sqrMagnitude < 1f) Slips[i] = off;
            }
            for (int k = 0; k < darts.Length; k++)
            {
                DartSlips[k] = default;
                if (another || ages[k] < 0f || !Sim.Darts[k].On || Mathf.Abs(ages[k] - Sim.Darts[k].Age) > 0.1f) continue;
                var off = darts[k] - Dart(k);
                if (off.sqrMagnitude < 1f) DartSlips[k] = off;
            }
            GunSlip = default; GunTurnSlip = Quaternion.identity;
            if (another || held != Sim.Shooter) return;
            Blaster(out var at, out var turn);
            if ((gun - at).sqrMagnitude < 0.25f) { GunSlip = gun - at; GunTurnSlip = gunTurn * new Quaternion(-turn.x, -turn.y, -turn.z, turn.w); }
        }

        protected override void Fade(float left)
        {
            for (int i = 0; i < 2; i++) Slips[i] *= left;
            for (int k = 0; k < DartSlips.Length; k++) DartSlips[k] *= left;
            GunSlip *= left;
            GunTurnSlip = Q.Mix(Quaternion.identity, GunTurnSlip, left);
        }

        protected override bool Same(in Event a, in Event b)
        {
            if (a.Kind != b.Kind || a.Who != b.Who) return false;
            switch (a.Kind)
            {
                case Ev.Shot: case Ev.Dodge: case Ev.Load: case Ev.Prize: case Ev.Rise: return a.N == b.N;
                case Ev.Land: return (a.At - b.At).sqrMagnitude < 2f;
                default: return true;
            }
        }

        /// <summary>What they do and what is done to them, and what goes by the clock. What the other one does is a guess, and time slows down when the host says so.</summary>
        protected override bool Foreseen(in Event e)
        {
            switch (e.Kind)
            {
                case Ev.Dodge: case Ev.Duck: case Ev.Hit: case Ev.Close: case Ev.Block: case Ev.Click: case Ev.Slow: return e.Who == Mine;
                case Ev.Coming: case Ev.Won: return false;
                default: return true;
            }
        }
    }
}
