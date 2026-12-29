using Foresight;
using UnityEngine;

namespace Mart.Sim
{
    /// <summary>
    /// The game on the joiner's machine, a little ahead of the host's: see Foresight. What their own cart does is what it does on
    /// the host's too. The other one goes on as it was pushed last, until the host knows better.
    /// </summary>
    public sealed class MartFollower : Follower<Moment>
    {
        public const float Dt = 1f / 60f;
        const int Mine = 1;

        struct Pose { public Vector2 At; public float Yaw; }

        public MartSim Sim { get; private set; }

        // The two shoppers: a step ago, on screen before the host's last word, and how far they still are from where they should be.
        readonly Pose[] before = new Pose[2], shown = new Pose[2], slip = new Pose[2];
        readonly Loose[] floor = new Loose[Rules.MostLoose]; // a step ago
        readonly Pad[] pads = new Pad[2];

        public MartFollower() : base(Dt, Pad.Taps, MartSim.Kept) { }

        protected override IGame Game => Sim;
        protected override int Count => Sim.MomentCount;
        protected override Moment Happened(int n) => Sim.Moments[n % MartSim.Kept];

        protected override void Begin(int id, int about) => Sim = new MartSim(id) { Led = Mine };

        void Remember()
        {
            for (int p = 0; p < 2; p++) before[p] = new Pose { At = Sim.Shoppers[p].At, Yaw = Sim.Shoppers[p].Yaw };
            Sim.Floor.CopyTo(floor, 0);
        }

        protected override void Step(long mine)
        {
            Remember();
            pads[Mine] = Pad.Unpack((int)mine);
            pads[1 - Mine] = Sim.Pressed(1 - Mine); // as far as anyone knows
            Sim.Step(pads[0], pads[1], Dt);
        }

        /// <summary>Where to draw a shopper.</summary>
        public void Where(int p, out Vector2 at, out float yaw)
        {
            var s = Sim.Shoppers[p];
            at = Vector2.Lerp(before[p].At, s.At, Blend) + slip[p].At;
            yaw = Mathf.LerpAngle(before[p].Yaw, s.Yaw, Blend) + slip[p].Yaw;
        }

        /// <summary>Something on the floor, or on its way there, as it is to be drawn.</summary>
        public Loose Lying(int i)
        {
            Loose it = Sim.Floor[i], was = floor[i];
            if (it.Product < 0 || it.Product != was.Product || (it.At - was.At).sqrMagnitude > 4f) return it;
            it.At = Vector3.Lerp(was.At, it.At, Blend);
            it.Turn = Mathf.LerpAngle(was.Turn, it.Turn, Blend);
            return it;
        }

        protected override void Mark()
        {
            for (int p = 0; p < 2; p++) { Where(p, out Vector2 at, out float yaw); shown[p] = new Pose { At = at, Yaw = yaw }; }
        }

        protected override void Settle(bool another)
        {
            if (Lead == 0) Remember();
            for (int p = 0; p < 2; p++)
            {
                slip[p] = default;
                if (another) continue;
                Where(p, out Vector2 at, out float yaw);
                Vector2 off = shown[p].At - at;
                if (off.sqrMagnitude < 9f) slip[p] = new Pose { At = off, Yaw = Mathf.DeltaAngle(yaw, shown[p].Yaw) };
            }
        }

        protected override void Fade(float left)
        {
            for (int p = 0; p < 2; p++) { slip[p].At *= left; slip[p].Yaw *= left; }
        }

        protected override bool Same(in Moment a, in Moment b) =>
            a.Kind == b.Kind && (a.Kind == Happening.Ram || a.Who == b.Who) && (a.At - b.At).sqrMagnitude < 9f
            && (a.Kind != Happening.Take && a.Kind != Happening.In && a.Kind != Happening.Spill && a.Kind != Happening.Beep || a.Much == b.Much);

        /// <summary>What they do themselves. That they have won is for the host to say.</summary>
        protected override bool Foreseen(in Moment m) => m.Kind == Happening.Ram || m.Who == Mine && m.Kind != Happening.Paid;
    }
}
