using UnityEngine;

namespace Rip.Sim
{
    /// <summary>What happens in the dish: slopes, hits, the wall, and what the beasts do.</summary>
    public sealed partial class Arena
    {
        void Fight()
        {
            bool over = Phase == Phase.Over;
            for (int p = 0; p < 2; p++) Whirl(ref Tops[p], Specs[p]);
            if (Hold > 0f) { Hold -= Rules.Dt; for (int p = 0; p < 2; p++) if (Tops[p].Awake) Tops[p].AwakeFor += Rules.Dt; return; }
            if (!over)
            {
                Clock = Mathf.Max(0f, Clock - Rules.Dt);
                Apart += Rules.Dt;
                for (int p = 0; p < 2; p++) if (Tops[p].Awake) Power(p);
            }
            for (int p = 0; p < 2; p++) Move(p);
            if (!Tops[0].Out && !Tops[1].Out) Clash();
            if (!over) Judge();
        }

        static void Whirl(ref Top t, Spec s) => t.Turn = Whole(t.Turn + s.Way * Rules.TurnRate * Mathf.Max(0f, t.Spin) / 100f * Rules.Dt);

        // ---------------------------------------------------------------- on its own

        void Move(int p)
        {
            ref var t = ref Tops[p];
            var s = Specs[p];
            float dt = Rules.Dt, spin = Mathf.Clamp(t.Spin / 100f, 0f, 1.1f), r = t.At.magnitude;
            if (t.Out) // gone through a gap, and down
            {
                t.At += t.Vel * dt; t.Vel *= 1f - 0.8f * dt;
                t.UpVel -= Rules.Gravity * dt; t.Up += t.UpVel * dt;
                return;
            }
            Vector2 outward = r > 1e-4f ? t.At / r : Vector2.right, round = new Vector2(-outward.y, outward.x) * s.Way;

            if (t.Up <= 0f)
            {
                // Downhill; round the dish, which is the way a spinning tip drives off a slope; and wherever it is leaning.
                var push = -outward * (Rules.Gravity * Dish.Slope(r)) + (round * Mathf.Min(1f, r / 1.1f) + t.Lean.normalized * 0.45f) * (s.Drive * spin);
                t.Vel += (push - t.Vel * (Rules.Drag + (t.Spin <= 0f ? 1.6f : 0f))) * dt;
                if (Phase == Phase.Fight && !Tops[1 - p].Out)
                {
                    var way = (Tops[1 - p].At - t.At).normalized;
                    float rush = Eager * Mathf.Clamp01((Apart - 0.12f) * 4f); // a hit throws them apart first
                    t.Vel += way * (Mathf.Max(Rules.Seek * Mathf.Clamp01((Apart - 0.35f) * 0.8f), Rules.Rush * rush) * dt);
                    t.Vel -= (t.Vel - way * Vector2.Dot(t.Vel, way)) * (Rules.Aim * rush * dt);
                    // And they hold on to the slope: nobody should be out of it before it has begun.
                    if (r > 2.6f) t.Vel -= outward * (Mathf.Max(0f, Vector2.Dot(t.Vel, outward)) * Mathf.Min(1f, Rules.Cling * Eager * dt));
                }
            }
            if (t.Up > 0f || t.UpVel > 0f)
            {
                t.UpVel -= Rules.Gravity * dt;
                t.Up += t.UpVel * dt;
                if (t.Up <= 0f)
                {
                    if (t.UpVel < -2.2f) Say(Happening.Landed, p, t.At, -t.UpVel / 6f);
                    t.Up = 0f;
                    t.UpVel = t.UpVel < -2.2f ? -t.UpVel * 0.3f : 0f;
                }
            }
            t.At += t.Vel * dt;
            Rim(p);

            // The lean goes round, slowly while it is fast and quicker as it tires. Spin sets it upright; without enough it tips over.
            float turn = s.Way * (2.6f + 7.5f * (1f - Mathf.Min(1f, spin))) * dt, c = Mathf.Cos(turn), n = Mathf.Sin(turn);
            t.Lean = new Vector2(t.Lean.x * c - t.Lean.y * n, t.Lean.x * n + t.Lean.y * c);
            float lean = Mathf.Max(0.001f, t.Lean.magnitude), to = lean;
            const float weak = 0.2f;
            if (t.Spin <= 0f) to = Mathf.MoveTowards(lean, 1.15f, 2.4f * dt);
            else if (spin > weak) to += (0.045f + 0.1f * (1f - Mathf.Min(1f, spin)) - lean) * (1.9f * dt);
            else to = Mathf.Min(0.5f, lean + (weak - spin) * 1.5f * dt);
            t.Lean *= to / lean;

            if (Phase == Phase.Over) return;
            float shell = Shelled(p) ? 0f : 1f;
            t.Spin -= (Rules.Fade * s.Lasts + Rules.Scrape * Mathf.Max(0f, to - 0.17f) * shell) * dt;
        }

        void Rim(int p)
        {
            ref var t = ref Tops[p];
            var s = Specs[p];
            float r = t.At.magnitude, edge = Dish.Wall - s.Radius;
            if (r < edge) return;
            Vector2 outward = t.At / r;
            if (Phase == Phase.Fight && (t.Up > Dish.WallHigh || Dish.Open(t.At, s.Radius * 0.72f)))
            {
                if (r < Dish.Wall - 0.12f) return;
                if (s.Net && !t.NetUsed)
                {
                    t.NetUsed = true;
                    t.At = outward * edge * 0.97f;
                    t.Vel = -outward * 6.5f;
                    t.UpVel = 3.4f; t.Up = 0.02f;
                    Say(Happening.Saved, p, t.At);
                    return;
                }
                t.Out = true;
                t.Vel = outward * Mathf.Max(3f, Vector2.Dot(t.Vel, outward)) + t.Vel * 0.2f;
                t.UpVel = Mathf.Max(t.UpVel, 2.2f);
                Say(Happening.Out, p, t.At);
                return;
            }
            t.At = outward * edge;
            float into = Vector2.Dot(t.Vel, outward);
            if (into <= 0f) return;
            Vector2 round = new Vector2(-outward.y, outward.x) * s.Way;
            t.Vel -= outward * (into * 1.6f) + round * (into * 0.22f); // its rim runs along the wall, and is thrown back the way it came
            if (into < 1f) return;
            if (Phase == Phase.Fight && !Shelled(p)) t.Spin -= into * 0.3f * s.Takes;
            Say(Happening.Wall, p, t.At + outward * s.Radius, into);
        }

        // ---------------------------------------------------------------- against each other

        /// <summary>1 as the fight begins, 0 once the opening is over.</summary>
        public float Eager => Phase == Phase.Fight && !Tops[0].Awake && !Tops[1].Awake ? Mathf.Clamp01((Rules.Opening - Age) / 3f) : 0f;

        /// <summary>How many teeth each beast's blade has. Art/Ripcord/blades.py makes as many.</summary>
        public static readonly int[] Teeth = { 3, 4, 6, 5, 4, 8 };

        /// <summary>1: a tooth points that way right now, 0: a gap.</summary>
        float Bite(int p, Vector2 way)
        {
            float turn = Mathf.Atan2(way.y, way.x) - Tops[p].Turn;
            return 0.5f + 0.5f * Mathf.Cos(turn * Teeth[(int)Seats[p].Build.Beast]);
        }

        void Clash()
        {
            ref var a = ref Tops[0];
            ref var b = ref Tops[1];
            Spec sa = Specs[0], sb = Specs[1];
            Vector2 apart = b.At - a.At;
            float far = apart.magnitude, reach = sa.Radius + sb.Radius;
            if (far >= reach || far < 1e-4f || Mathf.Abs(a.Up - b.Up) > 0.5f) return;
            Vector2 n = apart / far, along = new Vector2(-n.y, n.x);
            float share = sb.Weight / (sa.Weight + sb.Weight);
            a.At -= n * ((reach - far) * share); b.At += n * ((reach - far) * (1f - share));
            float into = Vector2.Dot(a.Vel - b.Vel, n);
            if (into <= 0f) return;
            Apart = 0f;
            float eager = Eager;

            bool fighting = Phase == Phase.Fight;
            float spinA = Mathf.Clamp(a.Spin / 100f, 0f, 1.1f), spinB = Mathf.Clamp(b.Spin / 100f, 0f, 1.1f);
            float toothA = Bite(0, n), toothB = Bite(1, -n), bite = toothA * toothB;
            float weight = 1f / (1f / sa.Weight + 1f / sb.Weight);
            float hard = weight * into * (1f + Rules.Bounce + Rules.Spring * eager) + Rules.Kick * bite * (spinA + spinB) * 0.5f;
            // Two that turn the same way run against each other where they touch; one that turns the other way just rolls along.
            float slip = Vector2.Dot(a.Vel - b.Vel, along) + Rules.RimSpeed * (sa.Way * spinA + sb.Way * spinB);
            float rub = Mathf.Sign(slip) * Mathf.Min(Rules.RimGrip * (0.45f + bite) * hard, Mathf.Abs(slip) * weight * 0.6f);
            Vector2 blow = n * hard + along * rub;

            bool shellA = Shelled(0), shellB = Shelled(1), diveA = Diving(0), diveB = Diving(1);
            a.Vel -= blow * ((shellA || diveA ? 0.4f : sa.Pushed) / sa.Weight);
            b.Vel += blow * ((shellB || diveB ? 0.4f : sb.Pushed) / sb.Weight);
            if (shellA) b.Vel += n * (Rules.ShellThrow * sa.Power);
            if (shellB) a.Vel -= n * (Rules.ShellThrow * sb.Power);
            Lift(ref a, hard, shellA); Lift(ref b, hard, shellB);
            a.Lean = Vector2.ClampMagnitude(a.Lean - n * (0.016f * hard), 0.42f);
            b.Lean = Vector2.ClampMagnitude(b.Lean + n * (0.016f * hard), 0.42f);

            if (fighting)
            {
                float LossTo(Spec me, Spec them, float tooth, bool shell, bool dive, bool theyDive) =>
                    hard * Rules.Hurt * Mathf.Lerp(1f, Rules.Fresh, eager) * (0.5f + 0.9f * tooth) * them.Hurts * me.Takes * (shell ? Rules.ShellTakes : 1f) * (dive ? Rules.DiveTakes : 1f)
                    * (theyDive ? 1f + (Rules.DiveHurts - 1f) * them.Power : 1f);
                float lossA = LossTo(sa, sb, toothB, shellA, diveA, diveB), lossB = LossTo(sb, sa, toothA, shellB, diveB, diveA);
                a.Spin += lossB * sa.Steals - lossA; b.Spin += lossA * sb.Steals - lossB;
                if (!shellA) a.Spin -= sa.Way * rub * Rules.Rub * sa.Takes;
                if (!shellB) b.Spin -= sb.Way * rub * Rules.Rub * sb.Takes;
            }
            if (hard > 0.7f) Say(Happening.Hit, toothA * sa.Hurts >= toothB * sb.Hurts ? 0 : 1, a.At + n * sa.Radius, hard);
        }

        void Lift(ref Top t, float hard, bool steady)
        {
            if (steady || hard < Rules.HopFrom) return;
            t.UpVel = Mathf.Max(t.UpVel, Mathf.Min(Rules.HopMost, (hard - Rules.HopFrom) * Rules.HopPer + 1f) * Roll(0.6f, 1f));
            t.Up = Mathf.Max(t.Up, 0.001f);
        }

        // ---------------------------------------------------------------- beasts

        public Beast Of(int p) => Seats[p].Build.Beast;
        bool Doing(int p, Beast beast, float seconds) => Phase == Phase.Fight && Tops[p].Awake && Of(p) == beast && Tops[p].SincePower >= 0f && Tops[p].SincePower < seconds;
        public bool Shelled(int p) => Doing(p, Beast.Tortoise, Rules.ShellTime);
        public bool Diving(int p) => Doing(p, Beast.Wyvern, Rules.DiveTime);
        public bool Blowing(int p) => Doing(p, Beast.Phoenix, Rules.GustTime);
        public bool Whirling(int p) => Doing(p, Beast.Octopus, Rules.WhirlTime);
        /// <summary>How far the ring of a stomp has got, or -1.</summary>
        public float Quake(int p) => Doing(p, Beast.Mammoth, Rules.QuakeReach / Rules.QuakeSpeed) ? Tops[p].SincePower * Rules.QuakeSpeed : -1f;

        /// <summary>SincePower counts up from below 0: at 0 the first power goes off, and again every Rules.Every seconds.</summary>
        void Power(int p)
        {
            ref var t = ref Tops[p];
            ref var o = ref Tops[1 - p];
            float dt = Rules.Dt, before = t.SincePower, strong = Specs[p].Power;
            var beast = Of(p);
            t.AwakeFor += dt;
            t.SincePower += dt;
            bool now = before < 0f && t.SincePower >= 0f;
            if (t.SincePower >= Rules.Every[(int)beast]) { t.SincePower = 0f; now = true; }
            if (now) { t.Reached = false; Say(Happening.Power, p, t.At, (int)beast); }
            Vector2 to = o.At - t.At;
            float far = Mathf.Max(0.01f, to.magnitude);
            Vector2 way = to / far;
            switch (beast)
            {
                case Beast.Phoenix: // beats its wings: away with them, up the slope
                    if (!Blowing(p) || Shelled(1 - p)) break;
                    o.Vel += way * (Rules.GustPush * strong * Mathf.Clamp01(1.35f - far * 0.13f) * Specs[1 - p].Pushed / Specs[1 - p].Weight * dt);
                    if (!t.Reached) { t.Reached = true; o.Spin -= Rules.GustSpin * strong; Say(Happening.Reached, 1 - p, o.At, (int)beast); }
                    break;

                case Beast.Wyvern: // throws the blade at them
                    if (now) { float soon = Mathf.Clamp01(far / Rules.DiveSpeed); t.Vel = (to + o.Vel * (soon * 0.7f)).normalized * Rules.DiveSpeed; }
                    else if (Diving(p) && !t.Reached && t.Up <= 0f) t.Vel = Vector2.MoveTowards(t.Vel, way * Rules.DiveSpeed, 26f * dt);
                    if (Diving(p) && far < Specs[0].Radius + Specs[1].Radius + 0.02f) t.Reached = true;
                    break;

                case Beast.Stag: // a second wind
                    if (!now) break;
                    t.Spin = Mathf.Min(t.Spin + Rules.SecondWind * strong, Rules.FullSpin);
                    t.Lean *= 0.3f;
                    break;

                case Beast.Mammoth: // stamps: a ring runs out over the floor
                    if (Quake(p) < 0f || t.Reached || Quake(p) < far) break;
                    t.Reached = true;
                    if (o.Up > 0.35f || Shelled(1 - p)) break; // it went by underneath
                    o.Spin -= Rules.QuakeSpin * strong;
                    o.UpVel = Mathf.Max(o.UpVel, Rules.QuakeHop); o.Up = Mathf.Max(o.Up, 0.001f);
                    o.Vel += way * (Rules.QuakeShove * strong);
                    o.Lean = Vector2.ClampMagnitude(o.Lean + way * 0.12f, 0.42f);
                    Say(Happening.Reached, 1 - p, o.At, (int)beast);
                    break;

                case Beast.Octopus: // drags them in and drinks their spin
                    if (!Whirling(p) || Shelled(1 - p)) break;
                    o.Vel += (-way * Rules.WhirlPull * strong - o.Vel * 1.6f) * dt;
                    t.Vel -= t.Vel * (1.1f * dt);
                    float sip = Rules.WhirlSpin * strong * Mathf.Clamp01(1.6f - far * 0.28f) * dt;
                    o.Spin -= sip; t.Spin += sip * 0.8f;
                    if (!t.Reached) { t.Reached = true; Say(Happening.Reached, 1 - p, o.At, (int)beast); }
                    break;
            }
        }

        // ---------------------------------------------------------------- who has won

        void Judge()
        {
            for (int p = 0; p < 2; p++)
            {
                ref var t = ref Tops[p];
                if (t.Awake || t.Out || t.Spin > Specs[p].WakeAt || t.Spin <= 0f) continue;
                t.Awake = true;
                t.AwakeFor = 0f;
                t.SincePower = -Rules.FirstPower;
                Hold = Rules.WakeHold;
                Say(Happening.Woke, p, t.At, (int)Of(p));
            }
            bool lostA = Tops[0].Out || Tops[0].Spin <= 0f, lostB = Tops[1].Out || Tops[1].Spin <= 0f;
            if (!lostA && !lostB && Clock > 0f) return;
            if (lostA || lostB) End = Tops[0].Out || Tops[1].Out ? Ending.RingOut : Ending.SpunOut;
            else End = Ending.TimeUp;
            // Both in the same step: whoever has more left, and if that's nothing either, whoever was less far under.
            Winner = lostA != lostB ? lostA ? 1 : 0 : Tops[0].Out != Tops[1].Out ? Tops[0].Out ? 1 : 0 : Tops[0].Spin >= Tops[1].Spin ? 0 : 1;
            for (int p = 0; p < 2; p++)
            {
                if (p == Winner) { Tops[p].Spin = Mathf.Max(Tops[p].Spin, 6f); continue; }
                if (!Tops[p].Out && End == Ending.SpunOut) { Tops[p].Spin = 0f; Say(Happening.Toppled, p, Tops[p].At); }
            }
            Hold = 0f;
            Go(Phase.Over);
            Say(Happening.Won, Winner, Tops[Winner].At);
        }
    }
}
