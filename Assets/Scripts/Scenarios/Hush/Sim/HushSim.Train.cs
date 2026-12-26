using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// The ride: two knives in a carriage. A slash is quick, but a guard stops it. A stab goes through a guard, but takes so long
    /// that a slash gets there first. Two stabs at once lock.
    /// </summary>
    public sealed partial class HushSim
    {
        /// <summary>Seconds since the doors closed.</summary>
        public float RideT;
        /// <summary>The lights are out.</summary>
        public bool Dark;
        /// <summary>While the knives are locked: -1 = player 2 is about to win it, 1 = player 1. LockT: seconds into it.</summary>
        public float Push, LockT;
        /// <summary>Nobody moves until the knives are out.</summary>
        public const float DrawTime = 1.3f;

        void GetOn()
        {
            Phase = Phase.Train;
            RideT = 0f; Loud = false;
            for (int i = 0; i < 2; i++)
            {
                var s = Seats[i];
                s.At = new Vector2(0f, i == 0 ? -2.4f : 2.4f); s.Vel = Vector2.zero;
                s.Yaw = i == 0 ? 0f : 180f; s.Pitch = 0f;
                s.Health = Mathf.Max(s.Health, Rules.AtLeast);
                s.Act = Act.None; s.T = 0f; s.Breath = 1f; s.Ready = 0f; s.Bleeding = false; s.Buffer = 0f; s.Fired = s.Pushed = true; s.Pressed = 0f; s.Reload = 0f; s.Hurrying = false;
            }
            Say(Happening.Knives, 0, 0, new Vector3(0f, 1.2f, 0f));
        }

        void Ride(float dt)
        {
            RideT += dt;
            bool dark = false;
            for (float t = Rules.DarkFirst; t < Rules.TrainSeconds; t += Rules.DarkEvery) dark |= RideT >= t && RideT < t + Rules.DarkFor;
            dark &= Outcome == 0;
            if (dark && !Dark) Say(Happening.LightsOut, 0, 0, Vector3.zero);
            Dark = dark;
            if (Outcome != 0) { Coast(dt); return; }
            if (RideT < DrawTime) return;

            for (int i = 0; i < 2; i++) Fight(i, dt);
            Squeeze();
            for (int i = 0; i < 2; i++) Strike(i);
            if (Seats[0].Act == Act.Lock) Wrestle(dt);
            Fall();
            if (Outcome == 0 && Clock <= 0f)
            {
                float ahead = Seats[0].Health - Seats[1].Health;
                if (Mathf.Abs(ahead) < 0.5f) ahead = Seats[1].Heat - Seats[0].Heat;
                Say(Happening.NextStop, 0, 0, Vector3.zero);
                Finish(Mathf.Abs(ahead) < 0.001f ? -1 : ahead > 0f ? 0 : 1, How.NextStop);
            }
        }

        void Coast(float dt)
        {
            foreach (var s in Seats) { s.T += dt; s.Vel *= Mathf.Exp(-7f * dt); s.At = Carriage.Settle(s.At + s.Vel * dt); }
        }

        static void Begin(Seat s, Act act, float at = 0f) { s.Act = act; s.T = at; s.Landed = false; }

        bool Pay(Seat s, float cost)
        {
            bool short_ = s.Breath < cost;
            s.Breath = Mathf.Max(0f, s.Breath - cost); s.BreathIn = Rules.BreatheWait;
            return short_;
        }

        void Fight(int i, float dt)
        {
            Seat s = Seats[i], foe = Seats[1 - i]; var pad = pads[i];
            bool press = pad.Fire && !s.Fired, hop = pad.Hurry && !s.Pushed;
            s.Fired = pad.Fire; s.Pushed = pad.Hurry;
            s.Buffer = press ? 0.2f : Mathf.Max(0f, s.Buffer - dt);
            s.SinceGuard += dt;
            s.BreathIn = Mathf.Max(0f, s.BreathIn - dt);
            if (s.Act == Act.Guard) s.Breath = Mathf.Max(0f, s.Breath - Rules.GuardDrain * dt);
            else if (s.BreathIn <= 0f) s.Breath = Mathf.Min(1f, s.Breath + Rules.Breathe * dt);

            if (s.Act != Act.Dodge && s.Act != Act.Stagger) s.Yaw = Geo.Towards(s.Yaw, Geo.YawOf(foe.At - s.At), 480f * dt);
            if (s.Act == Act.Lock) { if (press && LockT >= Rules.LockReady) Push = Mathf.Clamp(Push + (i == 0 ? 1f : -1f) * Rules.LockPush, -1f, 1f); return; }

            s.T += dt / s.Slow;
            switch (s.Act)
            {
                case Act.Wind:
                    if (s.T < Rules.WindTime) break;
                    if (pad.Fire) { Pay(s, Rules.StabCost - Rules.SlashCost); s.Act = Act.Stab; }
                    else { s.Act = Act.Slash; s.Left = !s.Left; Say(Happening.Swing, i, s.Left ? 1 : 0, Geo.Up(s.At, 1.25f), Geo.Way(s.Yaw, 0f)); }
                    break;
                case Act.Slash: if (s.T > Rules.SlashTime + Rules.SlashAfter) Free(s); break;
                case Act.Stab: if (s.T > Rules.StabTime + Rules.StabAfter) Free(s); break;
                case Act.Dodge: if (s.T > Rules.DodgeTime) Free(s); break;
                case Act.Recoil: if (s.T > Rules.RecoilTime) Free(s); break;
                case Act.Hurt: if (s.T > Rules.HurtTime) Free(s); break;
                case Act.Stagger: if (s.T > Rules.StaggerTime) Free(s); break;
            }
            if (s.Free)
            {
                if (hop)
                {
                    s.Slow = Pay(s, Rules.DodgeCost) ? Rules.Winded : 1f;
                    var d = Vector2.ClampMagnitude(pad.Move, 1f);
                    s.Way = d.sqrMagnitude < 0.05f ? -Geo.Heading(s.Yaw) : (Geo.RightOf(s.Yaw) * d.x + Geo.Heading(s.Yaw) * d.y).normalized;
                    Begin(s, Act.Dodge);
                    Say(Happening.Dodge, i, 0, Geo.Up(s.At, 0.2f), Geo.Up(s.Way, 0f));
                }
                else if (s.Buffer > 0f)
                {
                    s.Buffer = 0f;
                    s.Slow = Pay(s, Rules.SlashCost) ? Rules.Winded : 1f;
                    Begin(s, Act.Wind);
                }
                else if (pad.Ready && s.Act != Act.Guard) { s.Fluttered = s.SinceGuard < 0.4f; Begin(s, Act.Guard); } // no parrying by hammering the button
                else if (!pad.Ready && s.Act == Act.Guard) Free(s);
            }
            if (s.Act == Act.Guard) s.SinceGuard = 0f;

            // Feet.
            var move = Vector2.ClampMagnitude(pad.Move, 1f);
            float speed = s.Act == Act.None ? Rules.KnifeWalk * (move.y < 0f ? 0.85f : 1f) : s.Act == Act.Guard ? Rules.GuardWalk : s.Act == Act.Wind ? 1.1f : 0f;
            var want = (Geo.RightOf(s.Yaw) * move.x + Geo.Heading(s.Yaw) * move.y) * speed;
            float quick = Rules.KnifeQuick;
            if (s.Act == Act.Stab) want = s.T > Rules.StabTime - 0.2f && !s.Landed ? Geo.Heading(s.Yaw) * Rules.Lunge : Geo.Heading(s.Yaw) * 0.3f;
            else if (s.Act == Act.Slash && s.T < Rules.SlashTime) want = Geo.Heading(s.Yaw) * 1.3f;
            else if (s.Act == Act.Dodge) { want = s.Way * (Rules.DodgeSpeed * Mathf.Clamp01(1.25f - s.T / Rules.DodgeTime)); quick = 30f; }
            else if (s.Act == Act.Hurt || s.Act == Act.Stagger || s.Act == Act.Recoil) { want = Vector2.zero; quick = 6f; }
            s.Vel = Vector2.Lerp(s.Vel, want, 1f - Mathf.Exp(-quick * dt));
            s.At = Carriage.Settle(s.At + s.Vel * dt);
        }

        static void Free(Seat s) { s.Act = Act.None; s.T = 0f; s.Slow = 1f; }

        /// <summary>They can't walk through each other. Dodging past needs the room by a door.</summary>
        void Squeeze()
        {
            Seat a = Seats[0], b = Seats[1];
            for (int round = 0; round < 3; round++)
            {
                var d = b.At - a.At;
                float far = d.magnitude;
                if (far >= Rules.Apart) return;
                var push = (far > 1e-3f ? d / far : new Vector2(0f, 1f)) * ((Rules.Apart - far) * 0.5f + 1e-3f);
                a.At = Carriage.Settle(a.At - push); b.At = Carriage.Settle(b.At + push);
            }
        }

        static bool Safe(Seat s) => s.Act == Act.Dodge && s.T >= Rules.SafeFrom && s.T <= Rules.SafeTo;

        /// <summary>Whether a blade lands now, and on what.</summary>
        void Strike(int i)
        {
            Seat s = Seats[i], foe = Seats[1 - i];
            bool stab = s.Act == Act.Stab;
            if (s.Landed || !stab && s.Act != Act.Slash || s.T < (stab ? Rules.StabTime : Rules.SlashTime)) return;
            s.Landed = true;
            var to = foe.At - s.At;
            float far = to.magnitude;
            var way = Geo.Up(to / Mathf.Max(far, 1e-3f), 0f);
            var between = Geo.Up(Vector2.Lerp(s.At, foe.At, 0.55f), 1.22f);
            if (stab) Say(Happening.Thrust, i, 0, Geo.Up(s.At, 1.2f), way);
            if (far > (stab ? Rules.StabReach : Rules.SlashReach) || Safe(foe) || foe.Act == Act.Down) { s.T -= stab ? 0.12f : 0.1f; return; } // a miss leaves them open for longer

            // Blade on blade.
            if (stab && foe.Act == Act.Stab && !foe.Landed && foe.T > Rules.StabTime - 0.22f)
            {
                Begin(s, Act.Lock); Begin(foe, Act.Lock);
                s.Vel = foe.Vel = Vector2.zero; Push = 0f; LockT = 0f;
                Say(Happening.Locked, i, 0, between, way);
                return;
            }
            if (!stab && foe.Act == Act.Slash && !foe.Landed)
            {
                Begin(s, Act.Recoil); Begin(foe, Act.Recoil);
                s.Vel -= Geo.Flat(way) * 0.9f; foe.Vel += Geo.Flat(way) * 0.9f;
                Say(Happening.Clash, i, 0, between, way);
                return;
            }
            bool guarded = foe.Act == Act.Guard && foe.T >= Rules.GuardUp && Mathf.Abs(Geo.Wrap(Geo.YawOf(-to) - foe.Yaw)) < 85f;
            if (guarded && foe.T <= Rules.ParryWindow + 1e-3f && !foe.Fluttered)
            {
                Begin(s, Act.Stagger); s.Slow = 1f;
                s.Vel = -Geo.Flat(way) * 1.4f;
                Say(Happening.Parried, 1 - i, 0, between, way);
                return;
            }
            if (guarded && !stab)
            {
                Begin(s, Act.Recoil);
                foe.Vel += Geo.Flat(way) * 0.8f;
                foe.Breath -= Rules.BlockCost; foe.BreathIn = Rules.BreatheWait;
                Say(Happening.Blocked, 1 - i, 0, between, way);
                if (foe.Breath <= 0f) { foe.Breath = 0f; Begin(foe, Act.Stagger, Rules.StaggerTime * 0.35f); }
                return;
            }
            float hurt = (stab ? Rules.StabHurt * (guarded ? Rules.ThroughGuard : 1f) : Rules.SlashHurt) * (foe.Act == Act.Stagger ? Rules.FreeHurt : 1f);
            Wound(1 - i, hurt, stab, between, way);
        }

        void Wound(int who, float much, bool deep, Vector3 at, Vector3 way)
        {
            var s = Seats[who];
            s.Health = Mathf.Max(0f, s.Health - much); s.SinceHurt = 0f;
            s.Vel += Geo.Flat(way) * (deep ? Rules.Shove * 1.4f : Rules.Shove);
            Begin(s, Act.Hurt); s.Slow = 1f;
            Say(deep ? Happening.Stabbed : Happening.Cut, who, Mathf.RoundToInt(much), at, way);
        }

        void Wrestle(float dt)
        {
            LockT += dt;
            if (Mathf.Abs(Push) < 0.999f && LockT < Rules.LockTime) return;
            Seat a = Seats[0], b = Seats[1];
            var way = Geo.Up((b.At - a.At).normalized, 0f);
            var at = Geo.Up((a.At + b.At) * 0.5f, 1.25f);
            Begin(a, Act.Recoil); Begin(b, Act.Recoil);
            a.Vel = -Geo.Flat(way) * 1.6f; b.Vel = Geo.Flat(way) * 1.6f;
            if (Mathf.Abs(Push) < 0.1f) { Say(Happening.Clash, 0, 1, at, way); return; }
            int won = Push > 0f ? 0 : 1;
            Say(Happening.LockWon, won, 0, at, way);
            Wound(1 - won, Rules.LockHurt, true, at, won == 0 ? way : -way);
        }

        void Fall()
        {
            bool a = Seats[0].Health <= 0f, b = Seats[1].Health <= 0f;
            if (!a && !b) return;
            for (int i = 0; i < 2; i++)
                if (Seats[i].Health <= 0f) { Begin(Seats[i], Act.Down); Say(Happening.Down, i, 1, Geo.Up(Seats[i].At, 1f)); }
                else if (Seats[i].Act == Act.Lock) Free(Seats[i]);
            Finish(a && b ? -1 : a ? 1 : 0, How.Knifed);
        }
    }
}
