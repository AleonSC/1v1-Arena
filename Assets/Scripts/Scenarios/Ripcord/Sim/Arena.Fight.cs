using UnityEngine;

namespace Rip.Sim
{
    /// <summary>What happens on the ground: slopes, hits, rocks and edges, and what the beasts do.</summary>
    public sealed partial class Arena
    {
        void Fight()
        {
            bool over = Phase == Phase.Over;
            for (int p = 0; p < 2; p++) Whirl(ref Tops[p], Specs[p]);
            if (!over) for (int p = 0; p < 2; p++) Listen(p);
            if (Hold > 0f)
            {
                Hold -= Rules.Dt;
                for (int p = 0; p < 2; p++)
                {
                    ref var t = ref Tops[p];
                    if (t.Awake) t.AwakeFor += Rules.Dt;
                    if (t.Said < Rules.Wind) t.Said = Mathf.Min(t.Said + Rules.Dt, Rules.Wind); // whoever answers a beast in time is ready for it
                }
                return;
            }
            if (!over)
            {
                Clock = Mathf.Max(0f, Clock - Rules.Dt);
                Apart += Rules.Dt;
                for (int p = 0; p < 2; p++) { Tops[p].Said = Mathf.Min(Tops[p].Said + Rules.Dt, 99f); if (Tops[p].Awake) Power(p); }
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
            if (t.Out) // over the edge, and down
            {
                t.At += t.Vel * dt; t.Vel *= 1f - 0.8f * dt;
                t.UpVel -= Rules.Gravity * dt; t.Up += t.UpVel * dt;
                return;
            }
            Vector2 outward = r > 1e-4f ? t.At / r : Vector2.right, round = new Vector2(-outward.y, outward.x) * s.Way;

            if (t.Up <= 0f)
            {
                // Downhill; round the arena, which is the way a spinning tip drives off a slope; and wherever it is leaning.
                var push = -outward * (Rules.Gravity * Ground.Slope(r)) + (round * Mathf.Min(1f, r / 1.6f) + t.Lean.normalized * 0.45f) * (s.Drive * spin);
                t.Vel += (push - t.Vel * (Rules.Drag + (t.Spin <= 0f ? 1.6f : 0f))) * dt;
                if (Phase == Phase.Fight && !Tops[1 - p].Out && !Diving(p) && !Shelled(p) && !Obey(p))
                {
                    var them = Tops[1 - p].At - t.At;
                    float far = Mathf.Max(0.01f, them.magnitude), rush = Eager * Mathf.Clamp01((Apart - 0.12f) * 4f); // a hit throws them apart first
                    float pull = Mathf.Max(Rules.Seek * Mathf.Clamp01((Apart - Rules.SeekFrom) / Rules.SeekIn), Rules.Rush * rush);
                    var way = Ground.Round(t.At, them / far, s.Radius, Mathf.Min(1.8f, far));
                    t.Vel += way * (pull * dt);
                    t.Vel -= (t.Vel - way * Vector2.Dot(t.Vel, way)) * (Rules.Aim * pull / Rules.Rush * dt);
                }
                Skirt(p);
                // With spin to spare it holds on to the slope: only a tired one is easily thrown out.
                float outwards = Vector2.Dot(t.Vel, outward);
                if (r > Rules.HoldFrom && outwards > 0f && Phase == Phase.Fight) t.Vel -= outward * (outwards * Mathf.Min(1f, Rules.HoldOn * Mathf.Max(0f, spin - 0.12f) * dt));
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
            Bump(p);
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
            float shell = Shelled(p) || Doing(p) == Shout.Defend ? 0f : 1f;
            t.Spin -= (Rules.Fade * s.Lasts + Rules.Scrape * Mathf.Max(0f, to - 0.17f) * shell) * dt;
        }

        /// <summary>What lies about in here: whoever isn't pushed goes round a pool, and up against its rim if they are.</summary>
        void Skirt(int p)
        {
            ref var t = ref Tops[p];
            foreach (var l in Ground.Lumps)
            {
                var from = t.At - l.At;
                float far = from.magnitude, near = l.Wide + Ground.Rim - far;
                if (!l.Pool || near <= 0f || far < 0.01f) continue;
                float spin = Mathf.Clamp01(t.Spin / 90f), into = -Vector2.Dot(t.Vel, from) / far;
                t.Vel += from / far * ((Rules.PoolRim * Mathf.Min(1f, near / Ground.Rim * 1.6f) + Mathf.Max(0f, into) * Rules.PoolHold * Mathf.Max(0f, spin - 0.12f)) * Rules.Dt);
            }
        }

        /// <summary>Rocks throw a blade back, and pools take it.</summary>
        void Bump(int p)
        {
            ref var t = ref Tops[p];
            var s = Specs[p];
            foreach (var l in Ground.Lumps)
            {
                var from = t.At - l.At;
                float far = from.magnitude;
                if (l.Pool)
                {
                    if (far < l.Wide - 0.1f && t.Up <= 0.02f && Phase == Phase.Fight) { Fall(p, far > 0.01f ? from / far : Vector2.up, true); return; }
                    continue;
                }
                float reach = l.Wide + s.Radius;
                if (far >= reach || far < 0.01f || t.Up > l.High) continue;
                Against(p, from / far, l.At + from / far * reach);
            }
        }

        /// <summary>Up against something that doesn't give way. back: straight away from it.</summary>
        void Against(int p, Vector2 back, Vector2 to)
        {
            ref var t = ref Tops[p];
            var s = Specs[p];
            t.At = to;
            float into = -Vector2.Dot(t.Vel, back);
            if (into <= 0f) return;
            Vector2 along = new Vector2(back.y, -back.x) * s.Way;
            t.Vel += back * (into * (1f + Rules.WallBack)) - along * (into * 0.18f); // its rim runs along the rock, and is thrown back the way it came
            if (into < 1.5f) return;
            if (Phase == Phase.Fight && !Shelled(p)) t.Spin -= into * Rules.WallHurt * s.Takes;
            Say(Happening.Wall, p, t.At - back * s.Radius, into);
        }

        /// <summary>Over the edge, or into the lava.</summary>
        void Fall(int p, Vector2 outward, bool pool)
        {
            ref var t = ref Tops[p];
            if (Specs[p].Net && !t.NetUsed)
            {
                t.NetUsed = true;
                if (pool) { t.At += outward * 1.2f; t.Vel = outward * 5f; }
                else { t.At = outward * ((Ground.Edge - Specs[p].Radius) * 0.96f); t.Vel = -outward * 7f; }
                t.UpVel = 3.6f; t.Up = 0.03f;
                Say(Happening.Saved, p, t.At);
                return;
            }
            t.Out = true;
            if (pool) { t.Vel *= 0.35f; t.UpVel = 0f; }
            else { t.Vel = outward * Mathf.Max(3f, Vector2.Dot(t.Vel, outward)) + t.Vel * 0.2f; t.UpVel = Mathf.Max(t.UpVel, 2.2f); }
            Say(Happening.Out, p, t.At, pool ? 1f : 0f);
        }

        void Rim(int p)
        {
            ref var t = ref Tops[p];
            var s = Specs[p];
            float r = t.At.magnitude, edge = Ground.Edge - s.Radius;
            if (r < edge) return;
            var outward = t.At / r;
            if (Phase != Phase.Fight || !Ground.Gap(t.At, s.Radius * 0.72f)) Against(p, -outward, outward * edge);
            else if (r >= Ground.Edge - 0.12f) Fall(p, outward, false);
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

        readonly Turn[] turns = new Turn[2];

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
            Shout saidA = Doing(0), saidB = Doing(1);
            bool shellA = Shelled(0), shellB = Shelled(1), diveA = Diving(0), diveB = Diving(1);
            Meet(turns, into, out _);
            Turn ta = turns[0], tb = turns[1];

            bool fighting = Phase == Phase.Fight;
            float spinA = Mathf.Clamp(a.Spin / 100f, 0f, 1.1f), spinB = Mathf.Clamp(b.Spin / 100f, 0f, 1.1f);
            float toothA = Bite(0, n), toothB = Bite(1, -n), bite = toothA * toothB;
            float weight = 1f / (1f / sa.Weight + 1f / sb.Weight);
            float hard = weight * into * (1f + Rules.Bounce) + Rules.Kick * bite * (spinA + spinB) * 0.5f;
            // Two that turn the same way run against each other where they touch; one that turns the other way just rolls along.
            float slip = Vector2.Dot(a.Vel - b.Vel, along) + Rules.RimSpeed * (sa.Way * spinA + sb.Way * spinB);
            float rub = Mathf.Sign(slip) * Mathf.Min(Rules.RimGrip * (0.45f + bite) * hard, Mathf.Abs(slip) * weight * 0.6f);
            Vector2 blow = n * hard + along * rub;

            // A dive against somebody who has dug in is only a dive against a rock.
            bool bracedA = saidA == Shout.Defend, bracedB = saidB == Shout.Defend;
            a.Vel -= blow * (ta.Push * (shellA || diveA ? 0.3f : sa.Pushed) / sa.Weight) + n * ta.Throw;
            b.Vel += blow * (tb.Push * (shellB || diveB ? 0.3f : sb.Pushed) / sb.Weight) + n * tb.Throw;
            if (shellA) b.Vel += n * (Rules.ShellThrow * sa.Power * (bracedB ? 0.3f : 1f));
            if (shellB) a.Vel -= n * (Rules.ShellThrow * sb.Power * (bracedA ? 0.3f : 1f));
            a.Vel = Vector2.ClampMagnitude(a.Vel, Rules.MostSpeed + Rules.MostTired * (1f - Mathf.Min(1f, spinA)) + ta.Throw * 0.35f);
            b.Vel = Vector2.ClampMagnitude(b.Vel, Rules.MostSpeed + Rules.MostTired * (1f - Mathf.Min(1f, spinB)) + tb.Throw * 0.35f);
            Lift(ref a, hard + ta.Throw, shellA || bracedA); Lift(ref b, hard + tb.Throw, shellB || bracedB);
            a.Lean = Vector2.ClampMagnitude(a.Lean - n * (0.012f * hard + 0.02f * ta.Throw), 0.42f);
            b.Lean = Vector2.ClampMagnitude(b.Lean + n * (0.012f * hard + 0.02f * tb.Throw), 0.42f);

            if (fighting)
            {
                float LossTo(Spec me, Spec them, Turn how, float tooth, bool shell, bool dive, bool theyDive, bool theyShell, bool braced) =>
                    hard * Rules.Hurt * Mathf.Lerp(1f, Rules.Fresh, eager) * (0.5f + 0.9f * tooth) * them.Hurts * me.Takes * how.Loss * (shell ? Rules.ShellTakes : 1f) * (dive ? Rules.DiveTakes : 1f)
                    + (how.More + ((theyDive ? Rules.DiveHurts * them.Power : 0f) + (theyShell ? Rules.ShellHurts * them.Power : 0f)) * me.Takes * (braced ? Rules.DefendPower : 1f)) * (shell ? Rules.ShellTakes : 1f);
                float lossA = LossTo(sa, sb, ta, toothB, shellA, diveA, diveB && !b.Reached, shellB && into > 1.5f, bracedA), lossB = LossTo(sb, sa, tb, toothA, shellB, diveB, diveA && !a.Reached, shellA && into > 1.5f, bracedB);
                a.Spin += lossB * sa.Steals - lossA; b.Spin += lossA * sb.Steals - lossB;
                if (!shellA && ta.Loss > 0.5f) a.Spin -= sa.Way * rub * Rules.Rub * sa.Takes;
                if (!shellB && tb.Loss > 0.5f) b.Spin -= sb.Way * rub * Rules.Rub * sb.Takes;
                for (int p = 0; p < 2; p++)
                {
                    if (!(p == 0 ? diveA && !a.Reached : diveB && !b.Reached)) continue;
                    Tops[p].Reached = true;
                    Say(Happening.Reached, 1 - p, Tops[1 - p].At, (int)Beast.Wyvern);
                    if (p == 0 ? bracedB : bracedA) Brace(1 - p);
                }
            }
            if (hard > 0.7f) Say(Happening.Hit, toothA * sa.Hurts >= toothB * sb.Hurts ? 0 : 1, a.At + n * sa.Radius, hard);
        }

        /// <summary>They had dug in, and hardly felt what the other's beast did.</summary>
        void Brace(int p) => Say(Happening.Read, p, Tops[p].At, (int)Outcome.Braced);

        void Lift(ref Top t, float hard, bool steady)
        {
            if (steady || hard < Rules.HopFrom) return;
            t.UpVel = Mathf.Max(t.UpVel, Mathf.Min(Rules.HopMost, (hard - Rules.HopFrom) * Rules.HopPer + 1f) * Roll(0.6f, 1f));
            t.Up = Mathf.Max(t.Up, 0.001f);
        }

        // ---------------------------------------------------------------- beasts

        public Beast Of(int p) => Seats[p].Build.Beast;
        bool Using(int p, Beast beast, float seconds) => Phase == Phase.Fight && Tops[p].Awake && Of(p) == beast && Tops[p].SincePower >= 0f && Tops[p].SincePower < seconds;
        public bool Shelled(int p) => Using(p, Beast.Tortoise, Rules.ShellTime);
        public bool Diving(int p) => Using(p, Beast.Wyvern, Rules.DiveTime) && !Tops[p].Reached;
        public bool Blowing(int p) => Using(p, Beast.Phoenix, Rules.GustTime);
        public bool Whirling(int p) => Using(p, Beast.Octopus, Rules.WhirlTime);
        /// <summary>How far the ring of a stomp has got, or -1.</summary>
        public float Quake(int p) => Using(p, Beast.Mammoth, Rules.QuakeReach / Rules.QuakeSpeed) ? Tops[p].SincePower * Rules.QuakeSpeed : -1f;

        /// <summary>SincePower is a little below 0 once the beast has been called. At 0 it does what it does, and when that has got to Rules.Every it can be called again.</summary>
        void Power(int p)
        {
            ref var t = ref Tops[p];
            ref var o = ref Tops[1 - p];
            float dt = Rules.Dt, before = t.SincePower, strong = Specs[p].Power;
            var beast = Of(p);
            t.AwakeFor += dt;
            t.SincePower = Mathf.Min(t.SincePower + dt, Rules.Every[(int)beast]);
            bool now = before < 0f && t.SincePower >= 0f;
            if (now) { t.Reached = false; Say(Happening.Power, p, t.At, (int)beast); }
            Vector2 to = o.At - t.At;
            float far = Mathf.Max(0.01f, to.magnitude);
            Vector2 way = to / far;
            bool braced = Doing(1 - p) == Shout.Defend, safe = Shelled(1 - p);
            float gets = safe ? 0f : braced ? Rules.DefendPower : 1f; // how much of it gets through to them

            void Reach()
            {
                Tops[p].Reached = true;
                if (safe) return;
                Say(Happening.Reached, 1 - p, Tops[1 - p].At, (int)beast);
                if (braced) Brace(1 - p);
            }

            switch (beast)
            {
                case Beast.Phoenix: // beats its wings: away with them
                    if (!Blowing(p)) break;
                    o.Vel += way * (Rules.GustPush * strong * gets * Mathf.Clamp01(1.3f - far * 0.07f) * Specs[1 - p].Pushed / Specs[1 - p].Weight * dt);
                    if (t.Reached || t.SincePower < far / 26f) break;
                    o.Spin -= Rules.GustSpin * strong * gets;
                    Reach();
                    break;

                case Beast.Wyvern: // throws the blade at them
                    if (!Diving(p) || t.Up > 0f) break;
                    float soon = Mathf.Clamp(far / Rules.DiveSpeed, 0f, 0.7f);
                    var there = Ground.Round(t.At, (to + o.Vel * (soon * 0.8f)).normalized, Specs[p].Radius, Mathf.Min(2f, Mathf.Max(0f, far - 1.4f)));
                    t.Vel = now ? there * Rules.DiveSpeed : Vector2.MoveTowards(t.Vel, there * Rules.DiveSpeed, 45f * dt);
                    break;

                case Beast.Tortoise: // draws in its head and slides at them like a boulder
                    if (Shelled(p) && t.Up <= 0f) t.Vel = Vector2.MoveTowards(t.Vel, Ground.Round(t.At, way, Specs[p].Radius, Mathf.Min(2f, Mathf.Max(0f, far - 1.4f))) * Rules.ShellSpeed, 14f * dt);
                    break;

                case Beast.Stag: // a second wind
                    if (!now) break;
                    t.Spin = Mathf.Min(t.Spin + Rules.SecondWind * strong, Rules.FullSpin);
                    t.Lean *= 0.3f;
                    break;

                case Beast.Mammoth: // stamps: a ring runs out over the floor
                    if (Quake(p) < 0f || t.Reached || Quake(p) < far) break;
                    if (o.Up > 0.35f) { t.Reached = true; break; } // it went by underneath
                    o.Spin -= Rules.QuakeSpin * strong * gets;
                    Reach();
                    if (gets < 1f) break;
                    o.UpVel = Mathf.Max(o.UpVel, Rules.QuakeHop); o.Up = Mathf.Max(o.Up, 0.001f);
                    o.Vel += way * (Rules.QuakeShove * strong);
                    o.Lean = Vector2.ClampMagnitude(o.Lean + way * 0.12f, 0.42f);
                    break;

                case Beast.Octopus: // drags them in and drinks their spin
                    if (!Whirling(p)) break;
                    t.Vel -= t.Vel * (1.1f * dt);
                    o.Vel += (-way * Rules.WhirlPull * strong - o.Vel * 1.6f) * (gets * dt);
                    float sip = Rules.WhirlSpin * strong * gets * Mathf.Clamp01(1.5f - far * 0.13f) * dt;
                    o.Spin -= sip; t.Spin = Mathf.Min(t.Spin + sip * 0.8f, Rules.FullSpin);
                    if (!t.Reached) Reach();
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
                t.SincePower = Rules.Every[(int)Of(p)]; // ready to be called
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
