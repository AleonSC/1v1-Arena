using UnityEngine;

namespace Rip.Sim
{
    /// <summary>What a player can do once the cords are out: shout, and call their beast.</summary>
    public sealed partial class Arena
    {
        /// <summary>What a blade is doing because it has been told to, just now.</summary>
        public Shout Doing(int p)
        {
            ref var t = ref Tops[p];
            return Phase == Phase.Fight && !t.Spent && !t.Out && t.Said >= Rules.Wind && t.Said < Rules.Wind + Rules.Told ? t.Shout : Shout.None;
        }

        /// <summary>Told to attack, but it is only drawing back for it.</summary>
        public bool Revving(int p) => Doing(p) == Shout.Attack && For(p) < Rules.Rev;
        /// <summary>Waiting to be hit, to throw it back.</summary>
        public bool Waiting(int p) => Doing(p) == Shout.Counter && For(p) < Rules.CounterWait;

        /// <summary>For how long it has been at it.</summary>
        float For(int p) => Tops[p].Said - Rules.Wind;

        /// <summary>How much of their breath is back, 0 to 1. At 1 they can shout again.</summary>
        public float Breath(int p) => Phase == Phase.Fight ? Mathf.Clamp01(Tops[p].Said / Rules.Breath) : 1f;
        public bool CanShout(int p) => Phase == Phase.Fight && !Tops[p].Out && Tops[p].Said >= Rules.Breath;

        /// <summary>How near its beast is to being ready, 0 to 1. At 1 it can be called.</summary>
        public float Charge(int p) => Tops[p].Awake ? Mathf.Clamp01(Tops[p].SincePower / Rules.Every[(int)Of(p)]) : 0f;
        public bool CanCall(int p) => Phase == Phase.Fight && Tops[p].Awake && !Tops[p].Out && Tops[p].SincePower >= Rules.Every[(int)Of(p)];
        /// <summary>Called, but hasn't done it yet.</summary>
        public bool Called(int p) => Phase == Phase.Fight && Tops[p].Awake && Tops[p].SincePower < 0f;

        /// <summary>Heard even while everything stands still, so that there is time to answer a beast.</summary>
        void Listen(int p)
        {
            ref var t = ref Tops[p];
            if (t.Out) return;
            if (CanShout(p))
            {
                var what = Shout.None;
                for (var s = Shout.Attack; s <= Shout.Flee && what == Shout.None; s++) if (Down(p, Pad.Of(s))) what = s;
                if (what != Shout.None)
                {
                    t.Shout = what; t.Said = 0f; t.Spent = false; t.Slipping = 0f;
                    Say(Happening.Shouted, p, t.At, (int)what);
                }
            }
            if (CanCall(p) && !Called(1 - p) && Down(p, Pad.Act | Pad.Click))
            {
                t.SincePower = -Rules.CallWind;
                Hold = Mathf.Max(Hold, Rules.CallHold);
                Say(Happening.Called, p, t.At, (int)Of(p));
            }
        }

        /// <summary>Where a blade goes because it has been told to. False: nobody has told it anything.</summary>
        bool Obey(int p)
        {
            ref var t = ref Tops[p];
            ref var o = ref Tops[1 - p];
            float dt = Rules.Dt, strong = 0.55f + 0.45f * Mathf.Clamp01(t.Spin / 90f);
            Vector2 to = o.At - t.At;
            float far = Mathf.Max(0.01f, to.magnitude);
            Vector2 way = to / far;

            void Go(Vector2 where, float speed, float pull)
            {
                float sees = Mathf.Min(2.4f, Mathf.Max(0f, far - 1.4f));
                if (Doing(p) == Shout.Flee) sees = 2.4f;
                Tops[p].Vel = Vector2.MoveTowards(Tops[p].Vel, Ground.Round(Tops[p].At, where, Specs[p].Radius, sees) * (speed * strong), pull * dt);
            }

            switch (Doing(p))
            {
                case Shout.Attack:
                    if (Revving(p)) { Tops[p].Vel = Vector2.MoveTowards(Tops[p].Vel, -way * Rules.RevSpeed, 16f * dt); return true; }
                    float soon = Mathf.Min(0.6f, far / Rules.AttackSpeed); // to where they will be by then
                    Go((to + o.Vel * (soon * 0.8f)).normalized, Rules.AttackSpeed, Rules.AttackPull);
                    return true;

                case Shout.Counter:
                    if (Waiting(p)) t.Vel *= Mathf.Max(0f, 1f - 5.5f * dt);
                    else Go(way, Rules.LungeSpeed, Rules.LungePull);
                    return true;

                case Shout.Defend:
                    t.Vel *= Mathf.Max(0f, 1f - 7f * dt);
                    t.Lean *= 1f - 1.5f * dt;
                    t.Spin -= Rules.Grind * dt;
                    return true;

                case Shout.Flee:
                    // Away from them, and along the edge rather than over it.
                    float r = t.At.magnitude;
                    Vector2 outward = r > 0.01f ? t.At / r : Vector2.right, round = new Vector2(-outward.y, outward.x);
                    if (Vector2.Dot(round, -way) + 0.3f * Vector2.Dot(round, t.Vel.normalized) < 0f) round = -round;
                    float near = Mathf.InverseLerp(3.4f, 6.4f, r);
                    var go = -way * (1f - 0.75f * near) + round * (0.35f + near) - outward * (near * near * 0.7f);
                    Go(go.normalized, Rules.FleeSpeed, Rules.FleePull);
                    t.Spin = Mathf.Min(Rules.FullSpin, Mathf.Max(t.Spin, t.Spin + Rules.Rest * dt));
                    if (Doing(1 - p) != Shout.Defend) return true;
                    t.Spin = Mathf.Min(Rules.FullSpin, Mathf.Max(t.Spin, t.Spin + Rules.Slip * dt));
                    if (t.Slipping < Rules.SlipAfter && (t.Slipping += dt) >= Rules.SlipAfter) Say(Happening.Read, p, t.At, (int)Outcome.Slipped);
                    return true;
            }
            return false;
        }

        /// <summary>What a shout does to a hit: how much of it each still feels, how much they are pushed, and what comes on top of that.</summary>
        struct Turn
        {
            public float Loss, Push, More, Throw;
        }

        /// <summary>The same as Doing, but an attack only counts once it has set off.</summary>
        Shout Charging(int p) => Revving(p) ? Shout.None : Doing(p);

        /// <summary>
        /// They have run into each other. What becomes of it goes by what both have been told. n: from the first to the second;
        /// into: how fast. Fills in how it goes for each, and gives back who was right, or -1.
        /// </summary>
        int Meet(Turn[] turn, float into, out Outcome what)
        {
            what = Outcome.Clash;
            int right = -1;
            for (int p = 0; p < 2; p++) turn[p] = new Turn { Loss = 1f, Push = 1f };
            Shout a = Charging(0), b = Charging(1);
            if (a == Shout.Attack && b == Shout.Attack)
            {
                for (int p = 0; p < 2; p++) { turn[p].Loss = 1.7f; turn[p].Push = 1.25f; Tops[p].Spent = true; }
                Hold = Mathf.Max(Hold, Rules.ClashHold);
                Say(Happening.Read, -1, (Tops[0].At + Tops[1].At) * 0.5f, (int)Outcome.Clash);
                return -1;
            }
            for (int p = 0; p < 2; p++)
            {
                int q = 1 - p;
                Shout me = Charging(p), they = Charging(q);
                bool waiting = Waiting(p), lunging = me == Shout.Counter && !waiting;
                if (waiting && they == Shout.Attack)
                {
                    right = p; what = Outcome.Countered;
                    turn[p].Loss = 0f; turn[p].Push = 0.15f;
                    turn[q].Loss = 0.4f; turn[q].More = Rules.CounterHurts * Specs[p].Hurts * Specs[q].Takes; turn[q].Throw = Rules.CounterThrow;
                }
                else if (waiting && into > 2f)
                {
                    turn[p].Loss = Rules.ParryTakes; turn[p].Push = 0.4f;
                    turn[q].Loss = Rules.ParryHurts; turn[q].Throw = 2.5f;
                }
                else if (lunging && they == Shout.Defend)
                {
                    right = q; what = Outcome.Blocked;
                    turn[q].Loss = 0f; turn[q].Push = 0.1f;
                    turn[p].Loss = 0.4f; turn[p].More = Rules.BlockHurts * Specs[p].Takes; turn[p].Throw = Rules.BlockThrow;
                }
                else if (lunging) { turn[p].Loss *= 0.85f; turn[q].Loss *= 1.2f; }
                else if (me == Shout.Attack && they == Shout.Flee)
                {
                    right = p; what = Outcome.Caught;
                    turn[p].Loss = 0.3f; turn[p].Push = 0.5f;
                    turn[q].Loss = 1.3f; turn[q].More = Rules.CaughtHurts * Specs[p].Hurts * Specs[q].Takes; turn[q].Throw = Rules.CaughtThrow;
                }
                else if (me == Shout.Attack && they != Shout.Counter) { turn[p].Loss *= Rules.AttackTakes; turn[q].Loss *= Rules.AttackHurts; turn[q].Push *= 1.3f; }
                if (me == Shout.Defend) { turn[p].Loss *= Rules.DefendTakes; turn[p].Push *= Rules.DefendPushed; }
            }
            if (into > 2f) for (int p = 0; p < 2; p++) if (Charging(p) == Shout.Attack || Doing(p) == Shout.Counter) Tops[p].Spent = true;
            if (right < 0) return -1;
            Tops[0].Spent = Tops[1].Spent = true;
            Hold = Mathf.Max(Hold, Rules.ReadHold);
            Say(Happening.Read, right, (Tops[0].At + Tops[1].At) * 0.5f, (int)what);
            return right;
        }
    }
}
