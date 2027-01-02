using UnityEngine;

namespace Rc.Sim
{
    /// <summary>
    /// Drives with the same remote as everybody else: looks a little way ahead along the track, steers there, and brakes for what bends more sharply
    /// than its car can. The better it is, the later it brakes, the less it wavers, and the better it uses its boost.
    /// </summary>
    public sealed class Brain
    {
        readonly float skill;
        readonly System.Random dice;
        readonly Model wants;
        float wait, side, change, stuck, back, waver, wave;
        int pressed;

        public Brain(float skill, int seed)
        {
            this.skill = Mathf.Clamp01(skill);
            dice = new System.Random(seed);
            wants = (Model)dice.Next(3);
            wait = Any(1.2f, 3f);
            side = Any(-1f, 1f) * 0.3f;
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Game g, int who)
        {
            const float dt = Rules.Frame;
            var me = g.Cars[who]; var foe = g.Cars[1 - who];
            var s = new Stick();
            if (g.Phase == Phase.Pick)
            {
                if ((wait -= dt) > 0f || me.Ready) return s;
                if (pressed++ == 0) { if (me.Model == wants) s.Ok = true; else s.Right = true; }
                else { pressed = 0; wait = Any(0.4f, 1.1f); }
                return s;
            }
            if (g.Phase == Phase.Count) { s.Gas = g.Age > Rules.CountFor - 0.4f ? 1f : 0f; return s; }
            if (g.Over || me.Act != Act.Drive) { stuck = back = 0f; return s; }

            var track = g.Track; var kit = me.Kit;
            float along = me.At * track.Step, pace = Mathf.Max(0f, me.Pace);

            // Which side: where the battery is, or round the other one, or whatever it feels like
            if ((change -= dt) <= 0f)
            {
                change = Any(0.5f, 1.1f);
                waver = Any(-1f, 1f) * By(0.40f, 0.10f);
                side = Any(-0.25f, 0.25f);
                float most = 0f;
                for (int i = 0; i < g.Gone.Length; i++)
                {
                    float to = track.Gap(along, track.Batteries[i].x);
                    if (to > 0.6f && to < 6f && g.Gone[i] < to / 5f && me.Boost < 0.8f) { side = track.Batteries[i].y; change = to / 5f; most = to; }
                }
                foreach (var r in track.Ramps)
                {
                    float to = track.Gap(along, Index(track, r));
                    float mid = track.Aside(r.At, track.Index(Index(track, r)));
                    if (to < 0.2f || to > 4f || r.Wide > track.Wide * 0.55f && Mathf.Abs(mid) < 0.1f) continue;
                    // The buggy jumps; the others know better, if they are good
                    bool jumps = me.Model == Model.Buggy || Any(0f, 1f) > By(0.4f, 0.8f);
                    side = jumps ? mid : -Mathf.Sign(mid) * (track.Wide * 0.5f - 0.36f);
                    change = to / 5f + 0.3f;
                }
                float gap = foe.Far - me.Far;
                if (most <= 0f && gap > 0f && gap < 2.2f && foe.Act != Act.Fetched) { float his = track.Aside(foe.Pos, foe.At); side = his > 0f ? -0.45f : 0.45f; }
            }

            float look = 0.75f + pace * 0.24f;
            var aim = track.At(along + look, Mathf.Clamp(side, -0.5f, 0.5f) + Mathf.Clamp(track.Bend[track.Index(along + look)] * 0.45f, -0.3f, 0.3f)) - me.Pos;
            float want = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(me.Yaw + me.Spin * 0.045f, want);
            wave += dt * 2.1f;
            s.Steer = Mathf.Clamp(-off / 20f + waver * Mathf.Sin(wave), -1f, 1f);

            // How fast it may be, so that it still gets round every bend it can see
            float hold = kit.Hold * track.Hold * By(0.62f, 0.98f), may = 99f;
            for (float d = 0f; d < 4.5f; d += 0.3f)
            {
                float bend = Mathf.Abs(track.Bend[track.Index(along + d)]);
                float there = Mathf.Sqrt(hold / Mathf.Max(0.02f, bend * 0.86f));
                may = Mathf.Min(may, Mathf.Sqrt(there * there + 2f * Rules.Brake * 0.7f * Mathf.Max(0f, d - 0.3f)));
            }
            // The cat is in the way, or about to be
            if (track.HasCat)
            {
                g.Cat.At(g.Time + 0.35f, out var cat, out _, out float does);
                int i = track.Near(cat, track.Index(along), 80);
                float to = track.Gap(along, i * track.Step), left = track.Aside(cat, i);
                if (does >= 1f && to > 0f && to < By(1.6f, 3.4f) && Mathf.Abs(left) < track.Wide * 0.5f + 0.5f)
                {
                    float free = left > 0f ? left + track.Wide * 0.5f : track.Wide * 0.5f - left;
                    if (free > 1.55f) { side = left > 0f ? -0.55f : 0.55f; change = 0.4f; may = Mathf.Min(may, 3.6f); }
                    else may = Mathf.Min(may, Mathf.Max(0f, (to - 0.9f) * 2.2f));
                }
            }

            if (Mathf.Abs(off) > 75f) may = Mathf.Min(may, 1.6f);
            if (pace > may + 0.25f) s.Brake = Mathf.Clamp01((pace - may) * 0.9f);
            else s.Gas = pace > may ? 0f : By(0.9f, 1f);
            // Boost where it is straight for a while
            bool straight = may > kit.Top * By(1.6f, 1.12f) && Mathf.Abs(off) < 12f;
            s.Boost = straight && (me.Fast ? me.Boost > 0f : me.Boost > By(0.7f, 0.3f)) && pace > 2f;

            // Against something
            if (back > 0f) { back -= dt; s.Gas = 0f; s.Boost = false; s.Brake = 1f; s.Steer = -s.Steer; return s; }
            if (Mathf.Abs(me.Pace) < 0.35f && s.Gas > 0f && g.Time > 1f) { if ((stuck += dt) > 0.7f) { stuck = 0f; back = 0.6f; } } else stuck = 0f;
            return s;
        }

        static float Index(Track t, Ramp r)
        {
            int best = 0; float least = 99f;
            for (int i = 0; i < Track.Points; i += 4) { if (Vector2.Dot(t.Way[i], r.Way) < 0.9f) continue; float d = (t.P[i] - r.At).sqrMagnitude; if (d < least) { least = d; best = i; } }
            return best * t.Step;
        }
    }
}
