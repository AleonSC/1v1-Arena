using Foresight;
using UnityEngine;

namespace Pursuit.Sim
{
    /// <summary>
    /// The chase on the joiner's machine, a little ahead of the host's: see Foresight. What their own car does is what it does on
    /// the host's too. The other one goes on as it was driven last, until the host knows better.
    /// </summary>
    public sealed class ChaseFollower : Follower<Moment>
    {
        public const float Dt = 1f / 60f;
        const int Heli = 2 + Rules.Traffic, Things = Heli + 1;

        struct Pose { public Vector2 At; public float Yaw, High; }

        public ChaseSim Sim { get; private set; }
        /// <summary>Which player is the cop, and the car that the joiner drives.</summary>
        public int Cop => About;
        public int Mine => About == 1 ? Rules.Cop : Rules.Robber;

        // All the cars as in ChaseSim.All, and the helicopter: a step ago, on screen before the host's last word, and how far they still are from where they should be.
        readonly Pose[] before = new Pose[Things], shown = new Pose[Things], slip = new Pose[Things];
        readonly Pedals[] pedals = new Pedals[2];

        public ChaseFollower() : base(Dt, Pedals.Taps, ChaseSim.Kept) { }

        protected override IGame Game => Sim;
        protected override int Count => Sim.MomentCount;
        protected override Moment Happened(int n) => Sim.Moments[n % ChaseSim.Kept];

        protected override void Begin(int id, int about) => Sim = new ChaseSim(id) { Led = about == 1 ? Rules.Cop : Rules.Robber };

        Pose Now(int i)
        {
            if (i == Heli) return new Pose { At = Sim.Heli };
            var c = Sim.All[i];
            return new Pose { At = c.At, Yaw = c.Yaw, High = c.High };
        }

        protected override void Step(long mine)
        {
            for (int i = 0; i < Things; i++) before[i] = Now(i);
            pedals[Mine] = Pedals.Unpack((int)mine);
            pedals[1 - Mine] = Sim.Pressed(1 - Mine); // as far as anyone knows
            Sim.Step(pedals[Rules.Cop], pedals[Rules.Robber], Dt);
        }

        /// <summary>Where it is between the last two steps. Whoever was put somewhere else didn't come past what's in between.</summary>
        Pose Between(int i)
        {
            Pose a = before[i], b = Now(i);
            if ((b.At - a.At).sqrMagnitude > 36f) return b;
            return new Pose { At = Vector2.Lerp(a.At, b.At, Blend), Yaw = a.Yaw + Car.Wrap(b.Yaw - a.Yaw) * Blend, High = Mathf.Lerp(a.High, b.High, Blend) };
        }

        /// <summary>Where to draw a car, by its number in ChaseSim.All, or the helicopter, which is the last.</summary>
        public void Where(int i, out Vector2 at, out float yaw, out float high)
        {
            Pose p = Between(i);
            at = p.At + slip[i].At; yaw = Car.Wrap(p.Yaw + slip[i].Yaw); high = p.High + slip[i].High;
        }

        protected override void Mark()
        {
            for (int i = 0; i < Things; i++) { Where(i, out Vector2 at, out float yaw, out float high); shown[i] = new Pose { At = at, Yaw = yaw, High = high }; }
        }

        protected override void Settle(bool another)
        {
            for (int i = 0; i < Things; i++)
            {
                slip[i] = default;
                if (Lead == 0) before[i] = Now(i);
                if (another) continue;
                Pose p = Between(i), was = shown[i];
                Vector2 off = was.At - p.At;
                if (off.sqrMagnitude < 100f) slip[i] = new Pose { At = off, Yaw = Car.Wrap(was.Yaw - p.Yaw), High = was.High - p.High };
            }
        }

        protected override void Fade(float left)
        {
            for (int i = 0; i < Things; i++) { slip[i].At *= left; slip[i].Yaw *= left; slip[i].High *= left; }
        }

        protected override bool Same(in Moment a, in Moment b) =>
            a.Kind == b.Kind && (a.Kind == Happening.Ram || a.Who == b.Who) && (a.Kind != Happening.Smash || a.What == b.What) && (a.At - b.At).sqrMagnitude < 900f;

        /// <summary>What their own car does. Who sees whom, and an arrest, take two: the host has to know about the other.</summary>
        protected override bool Foreseen(in Moment m)
        {
            switch (m.Kind)
            {
                case Happening.Ram: return true;
                case Happening.Lost: case Happening.Spotted: case Happening.TipOff: case Happening.Cornered: return false;
                default: return m.Who == Mine;
            }
        }
    }
}
