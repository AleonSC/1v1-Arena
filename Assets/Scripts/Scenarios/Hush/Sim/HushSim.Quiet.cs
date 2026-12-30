using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// The quiet way to end it on the platform: stroll up right behind the rival while nobody close by looks, and use the knife.
    /// They hear it drawn, and live if they turn round or run in time.
    /// </summary>
    public sealed partial class HushSim
    {
        /// <summary>How far round from straight ahead of player `of` the other one is: 0 in front, 180 right behind.</summary>
        float Round(int of) { Seat s = Seats[of], o = Seats[1 - of]; return Mathf.Abs(Geo.Wrap(Geo.YawOf(o.At - s.At) - s.Yaw)); }

        /// <summary>See Seat.Sneak.</summary>
        int Behind(int i)
        {
            Seat s = Seats[i], foe = Seats[1 - i];
            if (s.Act != Act.None || s.Hurrying || s.SinceRun < Rules.SneakAfterRun || foe.Hurrying || (foe.At - s.At).magnitude > Rules.SneakReach) return 0;
            if (Round(1 - i) < Rules.SneakBehind || Round(i) > 50f || !Station.Sight(s.At, foe.At)) return 0;
            foreach (var p in Crowd.All) if (p.Sighted(i) && (p.At - s.At).sqrMagnitude < Rules.SneakEyes * Rules.SneakEyes) return 1;
            return 2;
        }

        void Draw(int i)
        {
            var s = Seats[i];
            s.Act = Act.Cut; s.T = 0f; s.Buffer = 0f; s.Pressed = 0f; s.Sneak = 0;
            Say(Happening.Sneak, i, 0, Geo.Up(s.At, 1.1f));
        }

        /// <summary>A quick step or two after them, for as long as it takes.</summary>
        Vector2 Lunge(Seat s, float dt)
        {
            var to = Seats[1 - Of(s)].At - s.At;
            float far = to.magnitude;
            s.Yaw = Geo.Towards(s.Yaw, Geo.YawOf(to), 260f * dt);
            return far > 0.6f ? to / far * Rules.SneakStep : Vector2.zero;
        }

        void Quiet(float dt)
        {
            for (int i = 0; i < 2 && Outcome == 0; i++)
            {
                Seat s = Seats[i], foe = Seats[1 - i];
                if (s.Act != Act.Cut || (s.T += dt) < Rules.SneakTime) continue;
                var way = Geo.Up(foe.At - s.At, 0f);
                if (way.magnitude > Rules.SneakLast || foe.Hurrying || Round(1 - i) < Rules.SneakTurned)
                {
                    s.Act = Act.None; s.T = 0f; s.Again = Rules.SneakRest;
                    Say(Happening.SneakMiss, i, 0, Geo.Up(s.At, 1.1f));
                    if (!Loud) Crowd.Hear(i);
                    continue;
                }
                foe.Health = 0f; foe.SinceHurt = 0f; foe.Act = Act.Down;
                Say(Happening.Cut, 1 - i, 100, Geo.Up(Vector2.Lerp(s.At, foe.At, 0.7f), 1.2f), way.normalized);
                Say(Happening.Down, 1 - i, 0, Geo.Up(foe.At, 1f));
                Finish(i, How.Quiet);
            }
        }
    }
}
