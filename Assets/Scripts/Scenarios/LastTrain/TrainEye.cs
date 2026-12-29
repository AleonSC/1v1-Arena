using Train.Sim;
using UnityEngine;

namespace Train
{
    /// <summary>Where a player's own camera goes while they plan: behind them, over the shoulder that has
    /// the rival beside it. Only sums in here.</summary>
    public sealed class TrainEye
    {
        public Vector3 At, Look;
        public float Fov = 50f;
        /// <summary>Where the sun goes down in this picture: behind the rival, a little to the left. It's a poster, so it's always there.</summary>
        public Vector3 Low => new Vector3(-0.10f * TrainLine.Way(who), 0f, TrainLine.Way(who)).normalized;
        readonly int who;
        Vector3 foot, there;
        float inner;
        bool placed;

        public TrainEye(int who) => this.who = who;

        /// <summary>The ride: nothing on a train is ever quite still.</summary>
        public static Vector3 Rattle(float time, float much) => new Vector3(Mathf.Sin(time * 7.3f) * 0.6f + Mathf.Sin(time * 17.1f) * 0.4f, Mathf.Sin(time * 11.7f + 1f) * 0.6f + Mathf.Sin(time * 23.9f) * 0.4f, 0f) * much;

        public void Update(Stand me, Stand rival, float time, float aspect, float dt)
        {
            int way = TrainLine.Way(who);
            bool narrow = aspect < 1.2f;
            float want = me.At.x > 0f ? -1f : 1f;
            if (!placed) { placed = true; foot = me.At; there = rival.At; inner = want; dt = 0f; }
            foot = Vector3.Lerp(foot, me.At, 1f - Mathf.Exp(-7f * dt));
            there = Vector3.Lerp(there, rival.At, 1f - Mathf.Exp(-7f * dt));
            inner = Mathf.MoveTowards(inner, want, dt * 5f);
            // The line from here to the rival passes this far beside their own head.
            float back = narrow ? 2.45f : 2.1f, k = back / (back + Mathf.Max(1f, (there.z - foot.z) * way));
            At = new Vector3((foot.x + inner * (narrow ? 0.50f : 0.62f) - there.x * k) / (1f - k), foot.y + 1.92f, foot.z - way * back) + Rattle(time, 0.006f);
            var to = there + Vector3.up * 1.02f;
            Look = Vector3.Lerp(foot + Vector3.up * 1.2f, to, 0.72f);
            Fov = narrow ? 56f : 46f;
        }
    }

    /// <summary>
    /// The one camera that shows both while a turn plays out: beside the train, on the side the sun is on, so that Player 1 is on
    /// the left. It creeps round a little, closes in when it hurts, and follows whoever goes over the edge.
    /// </summary>
    public sealed class TrainFilm
    {
        public Vector3 At, Look;
        public float Fov = 34f;
        /// <summary>Where the sun goes down in this picture: behind the two of them. It comes along, but not quite as far as the camera turns, until it's behind whoever won.</summary>
        public Vector3 Low
        {
            get
            {
                float a = Mathf.Atan2(Look.z - At.z, At.x - Look.x) * Mathf.Lerp(0.72f, 1f, ending); // 0: straight across the train
                return new Vector3(-Mathf.Cos(a), 0.10f * ending, Mathf.Sin(a)).normalized;
            }
        }
        float middle, far, punch, swing, low, ending;
        bool placed;

        /// <summary>Whatever comes next is a new shot.</summary>
        public void Cut() => placed = false;
        public void Punch(float much) => punch = Mathf.Max(punch, much);

        static float Near(float now, float want, float speed, float dt) => Mathf.Lerp(now, want, 1f - Mathf.Exp(-speed * dt));

        /// <summary>bodies: their middles. dt: seconds as they pass on the train.</summary>
        public void Update(TrainState s, Stand[] stands, Vector3[] bodies, float time, float aspect, float dt)
        {
            bool shift = s.Stage == Stage.Shift;
            float a = stands[0].At.z, b = stands[1].At.z, apart = Mathf.Abs(b - a), tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float wantFar = Mathf.Max(shift ? 7.0f : 4.6f, (Mathf.Max(apart, 1.7f) + (shift ? 4.0f : 2.7f)) / (2f * tan * Mathf.Max(aspect, 0.6f)));
            float wantMiddle = (a + b) * 0.5f;
            float wantSwing = shift ? -16f : s.Stage != Stage.Show ? 0f : Mathf.Lerp(-15f, 15f, TrainLine.Smooth(s.Since / Rules.ShowTime)) * (s.Turn % 2 == 0 ? 1f : -1f);
            if (!placed) { placed = true; middle = wantMiddle; far = wantFar * 1.12f; swing = wantSwing; punch = low = 0f; }
            middle = Near(middle, wantMiddle, shift ? 5f : 4f, dt);
            far = Near(far, wantFar, 2.6f, dt);
            swing = Near(swing, wantSwing, 3f, dt);
            punch = Mathf.MoveTowards(punch, 0f, dt * 1.6f);

            // Down under the ceiling while the tunnel goes by.
            float until = s.UntilTunnel;
            low = Near(low, until < 0.75f && until > -0.75f ? 1f : 0f, 7f, dt);

            float turn = swing * Mathf.Deg2Rad, off = far * (1f - 0.09f * punch);
            At = new Vector3(Mathf.Cos(turn) * off, Mathf.Lerp(1.22f + 0.045f * off, 0.72f, low), middle + Mathf.Sin(turn) * off) + Rattled(time);
            Look = new Vector3(0f, Mathf.Lerp(1.02f, 0.80f, low), middle);
            Fov = 34f;
            ending = 0f;
            if (s.Outcome == 0) return;

            int won = s.Outcome - 1, lost = 1 - won;
            float t = s.Over;
            if (s.HeartsNow(lost) <= 0)
            {
                // After them for a moment, and then up to the one who's still there.
                float k = TrainLine.Smooth((t - 0.15f) / 0.5f) * (1f - TrainLine.Smooth((t - 1.25f) / 0.6f));
                Look = Vector3.Lerp(Look, bodies[lost], k * 0.75f);
                At += new Vector3(1.6f, 0.7f, 0f) * k;
            }
            float close = TrainLine.Smooth((t - 1.25f) / 1.5f);
            if (close <= 0f) return;
            ending = close;
            float round = Mathf.Lerp(0.95f, 0.50f, TrainLine.Smooth((t - 1.4f) / 5f)); // from the side towards the front
            var it = stands[won].At;
            int way = TrainLine.Way(won);
            At = Vector3.Lerp(At, it + new Vector3(Mathf.Sin(round) * 3.0f, 1.12f, way * Mathf.Cos(round) * 3.0f), close);
            Look = Vector3.Lerp(Look, it + Vector3.up * 1.22f, close);
        }

        static Vector3 Rattled(float time) { var r = TrainEye.Rattle(time, 0.010f); return new Vector3(0f, r.y, r.x); }
    }
}
