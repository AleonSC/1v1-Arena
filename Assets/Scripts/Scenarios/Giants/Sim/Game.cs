using System.Collections.Generic;
using Foresight;
using UnityEngine;

namespace Giants.Sim
{
    /// <summary>What has just happened. Who is whoever is the ball; N is the man who did it, or -1.</summary>
    public enum Ev
    {
        /// <summary>Another turn: the men come down. Then it begins.</summary>
        Turn, Go,
        Dash, Bounce,
        /// <summary>One of them swings back. He kicks, and has got the ball. Or he hasn't.</summary>
        Wind, Swing, Kick, Miss,
        /// <summary>The last seconds of a turn. The end of it.</summary>
        Late, Time,
        /// <summary>It's over.</summary>
        End,
    }

    public struct Event : IMoment
    {
        public Ev Kind;
        public int Who, N;
        public Vector2 At;
        /// <summary>Which way it went.</summary>
        public float Way;

        public void Sync(Tape t)
        {
            int what = (int)Kind | Who << 4 | N + 1 << 5;
            t.Do(ref what);
            Kind = (Ev)Mathf.Clamp(what & 15, 0, (int)Ev.End); Who = what >> 4 & 1; N = Mathf.Clamp((what >> 5) - 1, -1, 9);
            t.Do(ref At); t.Do(ref Way);
        }
    }

    public enum Phase { Ready, Live, After }

    /// <summary>
    /// Two people take turns at being the ball while ten men try to kick them, in steps of a sixtieth of a second. Nothing here knows about
    /// the screen. The same sticks always give the same game.
    /// </summary>
    public sealed class Game : ITold<Event>
    {
        public readonly Man[] Men = new Man[10];
        /// <summary>What has happened since somebody last cleared this.</summary>
        public readonly List<Event> Events = new List<Event>();
        /// <summary>The same, for the line.</summary>
        public const int Kept = 24;
        public Moments<Event> Moments { get; } = new Moments<Event>(Kept);

        public int Tick { get; private set; }
        public Phase Phase;
        /// <summary>How long that has been going on, and how much is left of the turn.</summary>
        public float T, Clock = Rules.Turn;
        /// <summary>The first is 0.</summary>
        public int Turn;
        /// <summary>Who began.</summary>
        public int First;
        public readonly int[] Kicks = new int[2];
        /// <summary>The longest each of them went without a kick. And how long it is now.</summary>
        public readonly float[] Best = new float[2];
        public float Streak;

        // The ball
        public Vector2 Pos, Vel;
        /// <summary>Which way they last wanted to go.</summary>
        public Vector2 Last = Vector2.right;
        /// <summary>How much is left: of a dash, until the next one, of being kicked about, and of being left alone.</summary>
        public float Dash, Cool, Stun, Grace;
        public readonly Stick[] Held = new Stick[2];

        public bool Over { get; private set; }
        /// <summary>-1: a draw.</summary>
        public int Winner { get; private set; } = -1;
        /// <summary>On a machine that isn't the host's: who plays there, or 2 if nobody does. That it's over, only the host says. -1: this is the host's.</summary>
        public int Led = -1;
        readonly Dice dice;

        /// <summary>Whoever is the ball.</summary>
        public int Who => (Turn + First) % 2;
        /// <summary>How late in the turn it is, 0 to 1.</summary>
        public float Late => 1f - Clock / Rules.Turn;
        /// <summary>Which of their own turns this is, from 1 up.</summary>
        public int Round => Turn / 2 + 1;
        /// <summary>Until all of it is over.</summary>
        public float Left => Over ? 0f : (Rules.Turns - 1 - Turn) * (Rules.Ready + Rules.Turn + Rules.After) + (Phase == Phase.Ready ? Rules.Ready - T + Rules.Turn + Rules.After : Phase == Phase.Live ? Clock + Rules.After : Mathf.Max(0f, Rules.After - T));

        public Game(int seed)
        {
            dice = new Dice(seed);
            First = dice.Next(2);
            for (int i = 0; i < Men.Length; i++) Men[i] = new Man(i);
            Set();
        }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);

        void Tell(Ev kind, int n, Vector2 at, float way = 0f)
        {
            var e = new Event { Kind = kind, Who = Who, N = n, At = at, Way = way };
            Events.Add(e);
            Moments.Add(e);
        }

        /// <summary>Everybody back to where they belong.</summary>
        void Set()
        {
            Phase = Phase.Ready; T = 0f; Clock = Rules.Turn; Streak = 0f;
            Pos = Vel = Vector2.zero; Last = Vector2.right; Dash = Cool = Stun = Grace = 0f;
            foreach (var m in Men) m.Start(dice);
            Tell(Ev.Turn, -1, Vector2.zero);
        }

        /// <summary>Fewer kicks. If that's level, whoever went longer without one.</summary>
        public int Ahead => Kicks[0] != Kicks[1] ? Kicks[0] < Kicks[1] ? 0 : 1 : Mathf.Abs(Best[0] - Best[1]) < 0.05f ? -1 : Best[0] > Best[1] ? 0 : 1;

        public void Step(Stick a, Stick b)
        {
            const float dt = Rules.Frame;
            Tick++;
            bool fresh = !Held[Who].Dash;
            Held[0] = a; Held[1] = b;
            T += dt;
            if (Over) return;
            switch (Phase)
            {
                case Phase.Ready:
                    if (T < Rules.Ready) return;
                    Phase = Phase.Live; T = 0f;
                    Tell(Ev.Go, -1, Pos);
                    return;
                case Phase.After:
                    Slow(dt);
                    if (T < Rules.After) return;
                    if (Turn + 1 < Rules.Turns) { Turn++; Set(); return; }
                    if (Led >= 0) return;
                    Over = true; Winner = Ahead;
                    Tell(Ev.End, -1, Pos);
                    return;
            }
            var s = Held[Who];
            Roll(s.Move, s.Dash && fresh, dt);
            Chase(dt);
            Inside();
            bool early = Clock > Rules.LastSeconds;
            Clock -= dt; Streak += dt;
            Best[Who] = Mathf.Max(Best[Who], Streak);
            if (early && Clock <= Rules.LastSeconds) Tell(Ev.Late, -1, Pos);
            if (Clock > 0f) return;
            Clock = 0f; Phase = Phase.After; T = 0f;
            Tell(Ev.Time, -1, Pos);
        }

        // ---------------------------------------------------------------- the ball

        void Roll(Vector2 want, bool dash, float dt)
        {
            want = Vector2.ClampMagnitude(want, 1f);
            float much = want.magnitude;
            if (much > 0.2f) Last = want / much;
            Cool = Mathf.Max(0f, Cool - dt); Grace = Mathf.Max(0f, Grace - dt);
            if (Stun > 0f) { Stun = Mathf.Max(0f, Stun - dt); Vel *= Mathf.Exp(-2.4f * dt); }
            else if (Dash > 0f) Dash = Mathf.Max(0f, Dash - dt);
            else
            {
                Vel += (want * Rules.Speed - Vel) * (1f - Mathf.Exp(-(much > 0.1f ? Rules.Grip : Rules.Roll) * dt));
                if (dash && Cool <= 0f)
                {
                    Vel = Last * Rules.Dash; Dash = Rules.DashFor; Cool = Rules.DashEvery;
                    Tell(Ev.Dash, -1, Pos, Angle(Last));
                }
            }
            Pos += Vel * dt;
            const float w = Rules.Wide - Rules.Ball, h = Rules.Deep - Rules.Ball;
            float hard = 0f;
            if (Mathf.Abs(Pos.x) > w) { hard = Mathf.Abs(Vel.x); Pos.x = Mathf.Sign(Pos.x) * w; Vel.x *= -Rules.Bounce; }
            if (Mathf.Abs(Pos.y) > h) { hard = Mathf.Max(hard, Mathf.Abs(Vel.y)); Pos.y = Mathf.Sign(Pos.y) * h; Vel.y *= -Rules.Bounce; }
            if (hard > 14f) Tell(Ev.Bounce, -1, Pos, Angle(Vel));
        }

        void Inside() => Pos = new Vector2(Mathf.Clamp(Pos.x, Rules.Ball - Rules.Wide, Rules.Wide - Rules.Ball), Mathf.Clamp(Pos.y, Rules.Ball - Rules.Deep, Rules.Deep - Rules.Ball));

        // ---------------------------------------------------------------- the men

        public static float Angle(Vector2 v) => Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg;

        /// <summary>The turn is over: everybody comes to a stop.</summary>
        void Slow(float dt)
        {
            Vel *= Mathf.Exp(-4f * dt); Pos += Vel * dt; Stun = Mathf.Max(0f, Stun - dt); Grace = Mathf.Max(0f, Grace - dt); Dash = 0f;
            Inside();
            foreach (var m in Men)
            {
                m.T += dt; m.Vel *= Mathf.Exp(-6f * dt); m.Pos += m.Vel * dt;
                if (m.Does == Does.Down ? m.T > Rules.Down : m.Does != Does.Run) { m.Does = Does.Run; m.T = 0f; }
                Keep(m);
            }
        }

        static void Keep(Man m) => m.Pos = new Vector2(Mathf.Clamp(m.Pos.x, 1f - Rules.Wide, Rules.Wide - 1f), Mathf.Clamp(m.Pos.y, 1f - Rules.Deep, Rules.Deep - 1f));

        void Chase(float dt)
        {
            float late = Late;
            int chasers = Rules.Chasers + Mathf.RoundToInt(late * Rules.ChasersLate), busy = 0;
            foreach (var m in Men) if (m.Busy) busy++;
            for (int i = 0; i < Men.Length; i++)
            {
                var m = Men[i];
                m.T += dt; m.Cool -= dt;
                var to = Pos - m.Pos;
                float far = Mathf.Max(0.001f, to.magnitude);
                switch (m.Does)
                {
                    case Does.Run:
                    {
                        int nearer = 0;
                        for (int k = 0; k < Men.Length; k++) { float d = (Men[k].Pos - Pos).magnitude; if (d < far || d == far && k < i) nearer++; }
                        Vector2 goal; float fast;
                        if (nearer < chasers) { float a = m.Id * 2.4f; goal = Pos + Vel * 0.35f + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3f; fast = Rules.Chase + late * Rules.ChaseLate; }
                        else { goal = m.Home * 0.8f + new Vector2(Pos.x * 0.35f, Pos.y * 0.3f); fast = Rules.Stroll; }
                        var go = goal - m.Pos;
                        float n = Mathf.Max(0.001f, go.magnitude);
                        go *= fast * Mathf.Min(1f, n * 0.5f) / n;
                        // Not into each other
                        foreach (var o in Men)
                        {
                            if (o == m) continue;
                            var off = m.Pos - o.Pos;
                            float q = off.magnitude;
                            if (q < 6f && q > 0.001f) go += off / q * ((6f - q) * 3f);
                        }
                        m.Vel += (go - m.Vel) * (1f - Mathf.Exp(-6f * dt));
                        if (far < 16f) m.Face = Mathf.MoveTowardsAngle(m.Face, Angle(to), 460f * dt);
                        else if (m.Vel.sqrMagnitude > 1f) m.Face = Mathf.MoveTowardsAngle(m.Face, Angle(m.Vel), 460f * dt);
                        if (far < Rules.Range && m.Cool <= 0f && Grace <= 0f && busy < Rules.AtOnce)
                        {
                            m.Does = Does.Wind; m.T = 0f; m.Wind = Rules.Wind - late * Rules.WindLate; m.Aim = Angle(to);
                            busy++;
                            Tell(Ev.Wind, i, m.Pos, m.Aim);
                        }
                        break;
                    }
                    case Does.Wind:
                        m.Vel *= Mathf.Exp(-9f * dt);
                        if (m.T < m.Wind * Rules.Locked) { m.Aim = Angle(Pos + Vel * Rules.Lead - m.Pos); m.Face = Mathf.MoveTowardsAngle(m.Face, m.Aim, 800f * dt); }
                        else m.Face = m.Aim;
                        if (m.T < m.Wind) break;
                        m.Does = Does.Kick; m.T = 0f; m.Vel = m.Way * Rules.Lunge;
                        Tell(Ev.Swing, i, m.Pos, m.Aim);
                        break;
                    case Does.Kick:
                        if (Grace <= 0f && (m.Pos + m.Way * Rules.Toe - Pos).magnitude < Rules.Ball + Rules.Boot)
                        {
                            Kicks[Who]++; Streak = 0f; Grace = Rules.Grace; Stun = Rules.Stun; Dash = 0f;
                            Vel = m.Way * Rules.Punt;
                            m.Does = Does.Run; m.T = 0f; m.Cool = 1.6f; m.Vel *= 0.2f;
                            Tell(Ev.Kick, i, Pos, m.Aim);
                        }
                        else if (m.T >= Rules.LungeFor) { m.Does = Does.Down; m.T = 0f; Tell(Ev.Miss, i, m.Pos, m.Aim); }
                        break;
                    case Does.Down:
                        m.Vel *= Mathf.Exp(-7f * dt);
                        if (m.T > Rules.Down) { m.Does = Does.Run; m.T = 0f; m.Cool = Any(0.7f, 1.8f); }
                        break;
                }
                m.Pos += m.Vel * dt;
                Keep(m);
                // Nobody stands in the ball
                const float room = Rules.Ball + Rules.Man * 0.7f;
                if ((m.Does == Does.Run || m.Does == Does.Wind) && far < room && Stun <= 0f) Pos += to / far * (room - far);
            }
        }

        // ---------------------------------------------------------------- over the line

        public void Sync(Tape t)
        {
            int tick = Tick, all = (Over ? 1 : 0) | Winner + 1 << 1 | (int)Phase << 3 | Turn << 5 | First << 9;
            t.Do(ref tick); t.Do(ref all);
            Tick = tick; Over = (all & 1) != 0; Winner = Mathf.Clamp((all >> 1 & 3) - 1, -1, 1); Phase = (Phase)Mathf.Clamp(all >> 3 & 3, 0, 2); Turn = Mathf.Clamp(all >> 5 & 15, 0, Rules.Turns - 1); First = all >> 9 & 1;
            t.Do(ref T); t.Do(ref Clock); t.Do(ref Streak);
            t.Do(ref Kicks[0]); t.Do(ref Kicks[1]); t.Do(ref Best[0]); t.Do(ref Best[1]);
            t.Do(ref Pos); t.Do(ref Vel); t.Do(ref Last);
            t.Open(); t.Rare(ref Dash); t.Rare(ref Cool); t.Rare(ref Stun); t.Rare(ref Grace); t.Close();
            foreach (var m in Men) m.Sync(t);
            Held[0].Sync(t); Held[1].Sync(t);
            dice.Sync(t);
            Moments.Sync(t);
        }
    }
}
