using Hushed.Sim;
using UnityEngine;

namespace Hushed
{
    /// <summary>
    /// The people the last train is packed with: what each of them is busy with, and how they rock with the carriage and are
    /// jostled by the two who fight between them. None of them ever looks. Worked out from the state alone, on both machines.
    /// </summary>
    public sealed class HushRiders
    {
        public enum Busy { Nothing, Phone, Paper, Dozing, Loop, LoopAndPhone, Pockets, Strap }

        public sealed class One
        {
            public Rider Seat;
            public Busy Busy;
            /// <summary>0 to 1, and different for everybody.</summary>
            public float Own;
            public Vector2 At;
            internal Vector2 off, speed;
        }

        public readonly One[] All = new One[Carriage.Riders.Length];

        public HushRiders()
        {
            Busy[] sitting = { Busy.Phone, Busy.Dozing, Busy.Paper, Busy.Phone, Busy.Nothing, Busy.Phone, Busy.Dozing }, standing = { Busy.LoopAndPhone, Busy.Loop, Busy.Phone, Busy.Loop, Busy.Pockets, Busy.LoopAndPhone, Busy.Strap }, wedged = { Busy.Phone, Busy.Strap, Busy.Pockets, Busy.Phone };
            for (int i = 0; i < All.Length; i++)
            {
                var r = Carriage.Riders[i];
                All[i] = new One { Seat = r, At = r.At, Own = (i * 0.618034f + 0.31f) % 1f, Busy = r.Sits ? sitting[i % sitting.Length] : r.Holds ? standing[i % standing.Length] : wedged[i % wedged.Length] };
            }
        }

        public void Update(HushState s, float dt)
        {
            foreach (var r in All)
            {
                // Whoever is pushed against gives a little, and leans back into their place.
                var push = Vector2.zero;
                for (int i = 0; i < 2 && !r.Seat.Sits; i++)
                {
                    var to = r.Seat.At + r.off - s.Seats[i].At;
                    float far = to.magnitude, bump = Mathf.Exp(-s.Seats[i].SinceHurt * 7f) + (s.Seats[i].Act == Act.Slip ? 0.6f : 0f);
                    if (far < 1.15f) push += to / Mathf.Max(far, 0.1f) * ((1.15f - far) * (3f + 16f * bump));
                }
                r.speed += (push - r.off * 40f - r.speed * 9f) * Mathf.Min(dt, 0.03f);
                r.off = Vector2.ClampMagnitude(r.off + r.speed * Mathf.Min(dt, 0.03f), 0.14f);
                r.At = r.Seat.At + r.off;
            }
        }

        /// <summary>What their body does. size: how tall they are, see HushPose.Size.</summary>
        public HushPose.Doing Doing(One r, float time, float size, Vector2 way, float speed, float far)
        {
            var rock = Carriage.Rock(time - r.Own * 0.12f); // not quite all at once
            float yaw = r.Seat.Yaw;
            bool phone = r.Busy == Busy.Phone || r.Busy == Busy.LoopAndPhone, loop = r.Busy == Busy.Loop || r.Busy == Busy.LoopAndPhone;
            // Eyes wander, away from the middle of the carriage and never towards it.
            float away = Geo.Wrap((r.At.y > 0f ? 0f : 180f) - yaw) > 0f ? 1f : -1f, look = away * (10f + 26f * Mathf.Clamp01(Mathf.Sin(time * 0.23f + r.Own * 40f) * 2f));
            var d = new HushPose.Doing
            {
                Way = way, Speed = speed, Far = far, Time = time, Own = r.Own, Sits = r.Seat.Sits, Reads = r.Busy == Busy.Paper, Dozes = r.Busy == Busy.Dozing,
                Mood = phone ? Mood.Phone : Mood.Calm, Look = phone || r.Busy == Busy.Paper ? 0f : look,
                Habit = loop ? HushPose.Habit.Loop : r.Busy == Busy.Pockets ? HushPose.Habit.Pockets : r.Busy == Busy.Strap ? HushPose.Habit.Strap : HushPose.Habit.None,
                Rock = new Vector2(Vector2.Dot(rock, Geo.RightOf(yaw)), Vector2.Dot(rock, Geo.Heading(yaw))),
            };
            if (loop)
            {
                // The nearest of the loops over the seats: Art/Hush/station.py hangs them there. The left hand, as phones go in the right one.
                var hang = new Vector2(Mathf.Sign(r.Seat.At.x) * 0.62f, Mathf.Round((r.At.y - 0.1f * Mathf.Sign(r.Seat.At.x) + 5.2f) / 0.52f) * 0.52f - 5.2f) - r.At;
                d.Loop = new Vector3(Vector2.Dot(hang, Geo.RightOf(yaw)), 1.75f, Vector2.Dot(hang, Geo.Heading(yaw)) - 0.03f) / size;
            }
            return d;
        }
    }
}
