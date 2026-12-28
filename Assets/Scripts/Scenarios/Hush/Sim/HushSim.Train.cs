using UnityEngine;

namespace Hushed.Sim
{
    /// <summary>
    /// The ride: two knives in a packed carriage, held low so that nobody sees. Small quick cuts, one after the other, and a guard
    /// that stops them for as long as there is breath behind it. A guard at the last moment turns the knife aside.
    /// </summary>
    public sealed partial class HushSim
    {
        /// <summary>Seconds since the doors closed.</summary>
        public float RideT;
        /// <summary>The lights are out.</summary>
        public bool Dark;
        /// <summary>Nobody moves until the knives are out.</summary>
        public const float DrawTime = 1.3f;

        void GetOn()
        {
            Phase = Phase.Train;
            RideT = 0f; Loud = false;
            for (int i = 0; i < 2; i++)
            {
                var s = Seats[i];
                s.At = new Vector2(0f, i == 0 ? -0.5f : 0.5f); s.Vel = Vector2.zero;
                s.Yaw = i == 0 ? 0f : 180f; s.Pitch = 0f;
                s.Health = Mathf.Max(s.Health, Rules.AtLeast);
                s.Act = Act.None; s.T = 0f; s.Breath = 1f; s.Ready = 0f; s.Bleeding = false; s.Buffer = 0f; s.Fired = s.Pushed = true; s.Pressed = 0f; s.Reload = 0f; s.Hurrying = false; s.Flurry = 0;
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
            // Both blades of the same step meet, whoever comes first.
            bool a = Due(Seats[0]), b = Due(Seats[1]);
            if (a) Strike(0);
            if (b && Seats[1].Act == Act.Cut) Strike(1);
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

        /// <summary>Takes breath, and says whether there wasn't enough.</summary>
        static bool Pay(Seat s, float cost)
        {
            bool winded = s.Breath < cost;
            s.Breath = Mathf.Max(0f, s.Breath - cost); s.BreathIn = Rules.BreatheWait;
            return winded;
        }

        /// <summary>Seconds into a cut at which it lands.</summary>
        public static float Lands(Seat s) => s.Flurry > 1 ? Rules.NextCut : Rules.CutTime;

        void Fight(int i, float dt)
        {
            Seat s = Seats[i], foe = Seats[1 - i]; var pad = pads[i];
            bool press = pad.Fire && !s.Fired, hop = pad.Hurry && !s.Pushed;
            s.Fired = pad.Fire; s.Pushed = pad.Hurry;
            s.Buffer = press ? 0.3f : Mathf.Max(0f, s.Buffer - dt);
            s.SinceGuard += dt;
            s.BreathIn = Mathf.Max(0f, s.BreathIn - dt);
            if (s.Act == Act.Guard)
            {
                s.Breath = Mathf.Max(0f, s.Breath - Rules.GuardDrain * dt);
            }
            else if (s.BreathIn <= 0f) s.Breath = Mathf.Min(1f, s.Breath + Rules.Breathe * dt);

            if (s.Act != Act.Stagger) s.Yaw = Geo.Towards(s.Yaw, Geo.YawOf(foe.At - s.At), 300f * dt);

            s.T += dt / s.Slow;
            switch (s.Act)
            {
                case Act.Cut:
                    if (s.T <= Lands(s) + Rules.CutAfter) break;
                    // The next one, without a pause; or they are done, and need a moment.
                    if (s.Buffer > 0f && s.Flurry < Rules.Flurry) { Cut(i, s.Flurry + 1); break; }
                    if (s.Flurry >= Rules.Flurry && s.T <= Lands(s) + Rules.CutAfter + Rules.FlurryRest) break;
                    Free(s);
                    break;
                case Act.Slip: if (s.T > Rules.SlipTime) Free(s); break;
                case Act.Recoil: if (s.T > Rules.RecoilTime) Free(s); break;
                case Act.Hurt: if (s.T > Rules.HurtTime) Free(s); break;
                case Act.Stagger: if (s.T > Rules.StaggerTime) Free(s); break;
            }
            if (s.Free)
            {
                if (hop)
                {
                    s.Slow = Pay(s, Rules.SlipCost) ? Rules.Winded : 1f;
                    var d = Vector2.ClampMagnitude(pad.Move, 1f);
                    s.Way = d.sqrMagnitude < 0.05f ? -Geo.Heading(s.Yaw) : (Geo.RightOf(s.Yaw) * d.x + Geo.Heading(s.Yaw) * d.y).normalized;
                    Begin(s, Act.Slip);
                    Say(Happening.Slip, i, 0, Geo.Up(s.At, 0.2f), Geo.Up(s.Way, 0f));
                }
                else if (s.Buffer > 0f) Cut(i, 1);
                else if (pad.Ready && s.Act != Act.Guard) { s.Fluttered = s.SinceGuard < 0.4f; Begin(s, Act.Guard); } // no parrying by hammering the button
                else if (!pad.Ready && s.Act == Act.Guard) Free(s);
            }
            if (s.Act == Act.Guard) s.SinceGuard = 0f;

            // Feet: half steps.
            var move = Vector2.ClampMagnitude(pad.Move, 1f);
            float speed = s.Act == Act.None ? Rules.KnifeWalk : s.Act == Act.Guard ? Rules.GuardWalk : 0f, quick = Rules.KnifeQuick;
            var want = (Geo.RightOf(s.Yaw) * move.x + Geo.Heading(s.Yaw) * move.y) * speed;
            if (s.Act == Act.Cut) want = s.T < Lands(s) ? Geo.Heading(s.Yaw) * Rules.Press : want;
            else if (s.Act == Act.Slip) { want = s.Way * (Rules.SlipSpeed * Mathf.Clamp01(1.2f - s.T / Rules.SlipTime)); quick = 26f; }
            else if (s.Act >= Act.Recoil) quick = 7f;
            s.Vel = Vector2.Lerp(s.Vel, want, 1f - Mathf.Exp(-quick * dt));
            s.At = Carriage.Settle(s.At + s.Vel * dt);
        }

        void Cut(int i, int count)
        {
            var s = Seats[i];
            s.Buffer = 0f;
            s.Slow = Pay(s, Rules.CutCost) ? Rules.Winded : 1f;
            s.Flurry = count; s.Left = !s.Left;
            Begin(s, Act.Cut);
            Say(Happening.Swing, i, s.Left ? 1 : 0, Geo.Up(s.At, 1.1f), Geo.Way(s.Yaw, 0f));
        }

        static void Free(Seat s) { s.Act = Act.None; s.T = 0f; s.Slow = 1f; s.Flurry = 0; }

        /// <summary>They can't walk through each other, and there is no way round.</summary>
        void Squeeze()
        {
            Seat a = Seats[0], b = Seats[1];
            for (int round = 0; round < 3; round++)
            {
                var d = b.At - a.At;
                float far = d.magnitude;
                if (far >= Rules.Apart) return;
                var push = new Vector2(0f, 1f) * ((Rules.Apart - far) * 0.5f + 1e-3f); // apart along the carriage, so that they never change ends
                a.At = Carriage.Settle(a.At - push); b.At = Carriage.Settle(b.At + push);
            }
        }

        static bool Safe(Seat s) => s.Act == Act.Slip && s.T >= Rules.SafeFrom && s.T <= Rules.SafeTo;
        static bool Due(Seat s) => s.Act == Act.Cut && !s.Landed && s.T >= Lands(s);

        /// <summary>A blade gets there: on what?</summary>
        void Strike(int i)
        {
            Seat s = Seats[i], foe = Seats[1 - i];
            s.Landed = true;
            var to = foe.At - s.At;
            float far = to.magnitude;
            var way = Geo.Up(to / Mathf.Max(far, 1e-3f), 0f);
            var between = Geo.Up(Vector2.Lerp(s.At, foe.At, 0.6f), 1.14f);
            if (far > Rules.CutReach || Safe(foe) || foe.Act == Act.Down) { s.T -= Rules.Whiff; s.Flurry = Rules.Flurry; return; } // a miss leaves them open for longer

            // Blade on blade.
            if (foe.Act == Act.Cut && !foe.Landed && foe.T > Lands(foe) - 0.07f)
            {
                Begin(s, Act.Recoil); Begin(foe, Act.Recoil);
                s.Vel -= Geo.Flat(way) * 0.5f; foe.Vel += Geo.Flat(way) * 0.5f;
                Say(Happening.Clash, i, 0, between, way);
                return;
            }
            if (foe.Act == Act.Guard && foe.T >= Rules.GuardUp)
            {
                if (foe.T <= Rules.ParryWindow + 1e-3f && !foe.Fluttered)
                {
                    Begin(s, Act.Stagger); s.Slow = 1f;
                    s.Vel = Geo.Flat(way) * -0.6f;
                    Say(Happening.Parried, 1 - i, 0, between, way);
                    return;
                }
                foe.Vel += Geo.Flat(way) * 0.35f;
                foe.Breath -= Rules.BlockCost; foe.BreathIn = Rules.BreatheWait;
                if (foe.Breath <= 0f) { foe.Breath = 0f; Begin(foe, Act.Stagger); Say(Happening.Broken, 1 - i, 0, between, way); return; } // and the flurry goes on
                Begin(s, Act.Recoil);
                Say(Happening.Blocked, 1 - i, 0, between, way);
                return;
            }
            float hurt = Rules.CutHurt * (foe.Act == Act.Stagger ? Rules.FreeHurt : 1f);
            bool open = foe.Act == Act.Stagger; // still off balance after the first of them
            foe.Health = Mathf.Max(0f, foe.Health - hurt); foe.SinceHurt = 0f;
            foe.Vel += Geo.Flat(way) * Rules.Shove;
            if (!open) { Begin(foe, Act.Hurt); foe.Slow = 1f; }
            Say(Happening.Cut, 1 - i, Mathf.RoundToInt(hurt), between, way);
        }

        void Fall()
        {
            bool a = Seats[0].Health <= 0f, b = Seats[1].Health <= 0f;
            if (!a && !b) return;
            for (int i = 0; i < 2; i++) if (Seats[i].Health <= 0f) { Begin(Seats[i], Act.Down); Say(Happening.Down, i, 1, Geo.Up(Seats[i].At, 1f)); }
            Finish(a && b ? -1 : a ? 1 : 0, How.Knifed);
        }
    }
}
