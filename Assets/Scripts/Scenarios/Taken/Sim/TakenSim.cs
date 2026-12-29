using System;
using UnityEngine;

namespace Abduction.Sim
{
    /// <summary>What the farmer could do where they stand. Which: the number of the hideout or racket.</summary>
    public enum Job : byte { None, Hide, Leave, Gun, Racket, Wire }

    public sealed class Farmer
    {
        public Vector2 At, Going;
        public float Yaw, Pitch;
        /// <summary>0 upright, 1 crouching.</summary>
        public float Duck;
        /// <summary>What's left for sprinting and in the torch, 0 to 1. Empty, they have to come halfway back first.</summary>
        public float Breath = 1f, Torch = 1f;
        public bool Winded, Flat, TorchOn, Sprinting;
        public int Shells;
        /// <summary>The hideout they are in, or -1, and how far in they are, 0 to 1.</summary>
        public int Hidden = -1;
        public float In;
        /// <summary>What they have their hands on, and how far along it is.</summary>
        public Job Doing;
        public int Which = -1;
        public float Progress;
        /// <summary>The alien has hold of them. Loose: how far they have wriggled free, 0 to 1.</summary>
        public bool Held;
        public float Loose;
        public int Grabs;
        /// <summary>Seconds left: can't be grabbed again, stunned by a ray, seen in a heat pulse, held up by the beam.</summary>
        public float Safe, Stun, Shown, InBeam;
        /// <summary>How far a tracker has stuck to them, and how many more times it calls.</summary>
        public float Tag;
        public int Calls;
        public float Eye => Mathf.Lerp(Rules.StandEye, Rules.DuckEye, Duck);
        public bool Inside => Hidden >= 0 && In > 0.5f;
    }

    public sealed class Alien
    {
        public Vector2 At, Going;
        public float Yaw, Pitch;
        public bool Out;
        /// <summary>Seconds until each can be used again, and seconds left of what goes on now.</summary>
        public float RayWait, PulseWait, LeapWait, Leaping, Stumbling, Dazzled, Down, Glare, Tough;
        /// <summary>How much of their looking about goes through: little while they are down.</summary>
        public float Turning => Down > 0f ? 0.25f : 1f;
        public Vector2 LeapWay;
        public bool Carrying;
        /// <summary>The hideout being searched, or -1.</summary>
        public int Searching = -1;
        public float Progress;
        /// <summary>Seconds since the last heat pulse, and where it came from.</summary>
        public float PulseAge = 99f;
        public Vector2 PulseAt;
        // The ray on its way.
        public bool RayOn;
        public Vector2 RayAt, RayWay;
        public float RayGone;
    }

    public enum ShipPhase : byte { Flying, Landing, Parked }

    public sealed class Ship
    {
        public Vector2 At, Going, From;
        /// <summary>Which way it faces, and which way its pilot looks: the same until it comes down.</summary>
        public float Yaw, View, Pitch = 60f;
        public ShipPhase State;
        public float Battery = 100f;
        public bool Beam, Heat;
        /// <summary>0 in the air, 1 on the ground.</summary>
        public float Landed;
        /// <summary>What the beam has hold of, as a number that says what it is (see TakenSim.Grip), or -1, and how far off the ground it is, 0 to 1.</summary>
        public int Lifting = -1;
        public float Lift;
        /// <summary>How far the farmer has got with its wires.</summary>
        public float Wired;
        public float High => Rules.High * (1f - Mathf.SmoothStep(0f, 1f, Landed));
    }

    public sealed class Cow
    {
        public Vector2 At, Goal;
        public float Yaw, Speed, Wait, Fear, Moo;
        public bool Gone;
    }

    /// <summary>
    /// The whole game without any scene objects: Farm is the place, this is what happens in it. The host runs it and
    /// TakenState copies out what both machines need to draw it.
    /// </summary>
    public sealed class TakenSim
    {
        public readonly Farmer Farmer = new Farmer();
        public readonly Alien Alien = new Alien();
        public readonly Ship Ship = new Ship();
        public readonly Cow[] Cows = new Cow[Farm.CowStarts.Length];
        public readonly System.Random Luck;

        public float Clock = Rules.Seconds, Time;
        public readonly bool[] Ripped = new bool[Farm.Roofs.Length], Gone = new bool[Farm.Hideouts.Length];
        /// <summary>How warm each hideout is, 0 to 1.</summary>
        public readonly float[] Warm = new float[Farm.Hideouts.Length];
        /// <summary>For each racket: above NoiseTime it's about to start, above 0 it's on, below 0 it needs a rest.</summary>
        public readonly float[] Noise = new float[Farm.Rackets.Length];
        /// <summary>Where the shotgun is, or -1 once it's been taken.</summary>
        public int Gun;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 20;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>0 = still going, 1 = taken aboard, 2 = the farmer flew off in the ship, 3 = the sun came up.</summary>
        public int Outcome;

        Pad oldFarmer, oldAlien;
        float stride, alienStride, tracker, quiet, wireSay;

        public TakenSim(int seed)
        {
            Luck = new System.Random(seed);
            Farmer.At = Farm.FarmerStarts[Luck.Next(Farm.FarmerStarts.Length)];
            Farmer.Yaw = Luck.Next(4) * 90f;
            Gun = Luck.Next(Farm.GunSpots.Length);
            Ship.At = Farm.ShipStart;
            for (int i = 0; i < Cows.Length; i++) Cows[i] = new Cow { At = Farm.CowStarts[i], Goal = Farm.CowStarts[i], Yaw = Luck.Next(360), Wait = 1f + 5f * Roll(), Moo = 6f + 20f * Roll() };
        }

        float Roll() => (float)Luck.NextDouble();
        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        static float Off(float yaw, Vector2 to) => Mathf.Abs(Mathf.DeltaAngle(yaw, Bearing(to)));

        void Say(Happening kind, Vector2 at, float what = 0f) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, What = what };

        // What the beam holds: a roof, then a hideout, then a cow.
        public static int RoofGrip(int roof) => roof;
        public static int HideoutGrip(int hideout) => Farm.Roofs.Length + hideout;
        public static int CowGrip(int cow) => Farm.Roofs.Length + Farm.Hideouts.Length + cow;

        public bool Covered(Vector2 p) { int r = Farm.RoofOver(p); return r >= 0 && !Ripped[r]; }
        public bool Loud(int racket) => Noise[racket] > 0f && Noise[racket] <= Rules.NoiseTime;

        /// <summary>farmer and alien: what each is pressing. In the air, the alien's go to the ship.</summary>
        public void Step(Pad farmer, Pad alien, float dt)
        {
            if (Outcome != 0) return;
            Time += dt;
            Clock -= dt;
            Rackets(dt);
            Herd(dt);
            if (Ship.State == ShipPhase.Parked) Walk(alien, dt); else Fly(alien, dt);
            if (Outcome == 0) Move(farmer, dt);
            if (Outcome == 0) Work(farmer, dt);
            Warmth(dt);
            Track(dt);
            oldFarmer = farmer; oldAlien = alien;
            if (Outcome == 0 && Clock <= 0f) { Outcome = 3; Say(Happening.Dawn, Farmer.At); }
        }

        // ---------------------------------------------------------------- the farm

        void Rackets(float dt)
        {
            for (int i = 0; i < Noise.Length; i++)
            {
                float was = Noise[i];
                if (was == 0f) continue;
                float now = was < 0f ? Mathf.Min(0f, was + dt) : was - dt;
                if (was > Rules.NoiseTime && now <= Rules.NoiseTime) { Say(Happening.NoiseOn, Farm.Rackets[i], i); Hear(Farm.Rackets[i], 200f, true); }
                if (was > 0f && now <= 0f) { now = -Rules.NoiseWait; Say(Happening.NoiseOff, Farm.Rackets[i], i); }
                Noise[i] = now;
            }
        }

        void Herd(float dt)
        {
            for (int i = 0; i < Cows.Length; i++)
            {
                var c = Cows[i];
                if (c.Gone || Ship.Lifting == CowGrip(i)) continue;
                // They mind the light from above and anything with eyes like that.
                Vector2 scare = Vector2.zero;
                if (Ship.State != ShipPhase.Parked && Ship.Beam && (c.At - Ship.At).magnitude < 5f) scare = c.At - Ship.At;
                if (Alien.Out && (c.At - Alien.At).magnitude < 3.4f) scare = c.At - Alien.At;
                if (scare != Vector2.zero)
                {
                    if (c.Fear <= 0f) { Say(Happening.Startled, c.At, i); Hear(c.At, 14f, false); }
                    c.Fear = 2.2f;
                    c.Goal = c.At + (scare.sqrMagnitude > 0.01f ? scare.normalized : Heading(c.Yaw)) * 7f;
                }
                c.Fear = Mathf.Max(0f, c.Fear - dt);
                c.Moo -= dt;
                if (c.Moo <= 0f) { c.Moo = 14f + 22f * Roll(); Say(Happening.Cow, c.At, i); }
                var to = c.Goal - c.At;
                float want = to.magnitude < 0.6f ? 0f : c.Fear > 0f ? 4.6f : 0.75f;
                if (want == 0f && (c.Wait -= dt) <= 0f)
                {
                    c.Wait = 3f + 9f * Roll();
                    float a = 6.283f * Roll();
                    c.Goal = c.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (2f + 5f * Roll());
                    // Home is where they started.
                    if ((c.Goal - Farm.CowStarts[i]).magnitude > 8f) c.Goal = Vector2.Lerp(c.At, Farm.CowStarts[i], 0.6f);
                }
                c.Speed = Mathf.MoveTowards(c.Speed, want, 7f * dt);
                if (c.Speed < 0.02f) continue;
                if (to.sqrMagnitude > 0.01f) c.Yaw = Mathf.MoveTowardsAngle(c.Yaw, Bearing(to), (c.Fear > 0f ? 320f : 110f) * dt);
                var before = c.At;
                c.At = Farm.Settle(c.At + Heading(c.Yaw) * c.Speed * dt, 0.62f, Gone);
                if ((c.At - before).magnitude < c.Speed * dt * 0.3f) { c.Goal = c.At; c.Speed = 0f; }
            }
        }

        /// <summary>People walk round cows, and cows give way a little.</summary>
        Vector2 PastCows(Vector2 p)
        {
            for (int i = 0; i < Cows.Length; i++)
            {
                var c = Cows[i];
                if (c.Gone || Ship.Lifting == CowGrip(i)) continue;
                var d = p - c.At;
                float far = d.magnitude;
                if (far >= 0.95f || far < 1e-4f) continue;
                p = c.At + d / far * 0.95f;
                c.At = Farm.Settle(c.At - d / far * 0.012f, 0.62f, Gone);
            }
            return p;
        }

        /// <summary>The parked ship's three legs, which are in the way like anything else.</summary>
        Vector2 PastLegs(Vector2 p)
        {
            if (Ship.State != ShipPhase.Parked) return p;
            for (int i = 0; i < 3; i++)
            {
                var leg = Leg(Ship.At, Ship.Yaw, i);
                var d = p - leg;
                float far = d.magnitude, reach = Rules.Radius + 0.16f;
                // Whoever walks straight into one slips past it on one side.
                if (far < reach && far > 1e-4f) p = leg + (d / far + new Vector2(d.y, -d.x) / far * 0.05f).normalized * reach;
            }
            return p;
        }

        public static Vector2 Leg(Vector2 ship, float yaw, int i) => ship + Heading(yaw + 60f + 120f * i) * Rules.LegsOut;

        void Warmth(float dt)
        {
            for (int i = 0; i < Warm.Length; i++) Warm[i] = Mathf.MoveTowards(Warm[i], Farmer.Inside && Farmer.Hidden == i ? 1f : 0f, dt / Rules.WarmTime);
        }

        /// <summary>Something can be heard so many metres off. If the alien is near enough and nothing louder is in the way, they know from where.</summary>
        void Hear(Vector2 at, float reach, bool sure)
        {
            if (!Alien.Out || (at - Alien.At).magnitude > reach) return;
            if (!sure) for (int i = 0; i < Noise.Length; i++) if (Loud(i) && (Farm.Rackets[i] - at).magnitude < Rules.Cover) return;
            Say(Happening.Heard, at, Mathf.Clamp01(1.2f - (at - Alien.At).magnitude / reach));
        }

        void Track(float dt)
        {
            if (!Alien.Out || Farmer.Calls <= 0 || Farmer.Held) return;
            tracker -= dt;
            if (tracker > 0f) return;
            tracker = Rules.TrackerEvery;
            Farmer.Calls--;
            Say(Happening.Tracker, Farmer.At, Farmer.Calls);
        }

        // ---------------------------------------------------------------- the ship

        void Fly(Pad pad, float dt)
        {
            var s = Ship;
            s.View = Mathf.Repeat(s.View + pad.Look.x, 360f);
            if (s.State == ShipPhase.Flying) s.Yaw = s.View;
            s.Pitch = Mathf.Clamp(s.Pitch - pad.Look.y, Rules.PilotLow, Rules.PilotSteep);
            if (s.State == ShipPhase.Landing)
            {
                s.Beam = s.Heat = false;
                s.Yaw = Mathf.Repeat(Mathf.MoveTowardsAngle(s.Yaw, s.View + 120f, 90f * dt), 360f); // its wires and legs out of the pilot's way when they get out
                s.Landed = Mathf.Min(1f, s.Landed + dt / Rules.LandTime);
                s.At = Vector2.Lerp(s.From, s.Going, Mathf.SmoothStep(0f, 1f, s.Landed * 1.7f));
                if (s.Landed < 1f) return;
                s.At = s.Going; s.Going = Vector2.zero;
                s.State = ShipPhase.Parked;
                Alien.Out = true;
                Alien.At = Farm.Settle(s.At + Heading(s.View) * 0.4f, Rules.Radius, Gone);
                Alien.Yaw = s.View;
                Alien.PulseWait = 1.5f; Alien.RayWait = 1f;
                tracker = 2f;
                Say(Happening.Landed, s.At);
                return;
            }

            s.Heat = pad.Aim;
            s.Beam = pad.Fire;
            float top = s.Beam ? Rules.BeamSpeed : Rules.FlySpeed;
            Vector2 ahead = Heading(s.Yaw), right = new Vector2(ahead.y, -ahead.x), want = Vector2.ClampMagnitude(pad.Move, 1f);
            s.Going = Vector2.MoveTowards(s.Going, (right * want.x + ahead * want.y) * top, Rules.FlyPush * dt);
            s.At += s.Going * dt;
            var kept = new Vector2(Mathf.Clamp(s.At.x, -Farm.East, Farm.East), Mathf.Clamp(s.At.y, -Farm.North, Farm.North));
            if (kept.x != s.At.x) s.Going.x = 0f;
            if (kept.y != s.At.y) s.Going.y = 0f;
            s.At = kept;

            float was = s.Battery;
            s.Battery = Mathf.Max(0f, s.Battery - (Rules.FlyDrain + (s.Beam ? Rules.BeamDrain : 0f) + (s.Heat ? Rules.HeatDrain : 0f)) * dt);
            if (was > 20f && s.Battery <= 20f) Say(Happening.LowPower, s.At);
            Pull(dt);

            bool empty = s.Battery <= 0f;
            if (!empty && !(pad.Jump && !oldAlien.Jump)) return;
            if (!Spot(s.At, empty ? 99f : Rules.LandReach, out var spot)) { Say(Happening.NoRoom, s.At); return; }
            s.State = ShipPhase.Landing;
            s.From = s.At; s.Going = spot;
            s.Lifting = -1; s.Lift = 0f; s.Beam = s.Heat = false;
            Say(Happening.Landing, spot);
        }

        /// <summary>The nearest place the ship would fit.</summary>
        public bool Spot(Vector2 near, float reach, out Vector2 spot)
        {
            spot = near;
            for (float ring = 0f; ring <= Mathf.Min(reach, 40f); ring += 1f)
            {
                int n = ring == 0f ? 1 : Mathf.CeilToInt(ring * 5f);
                for (int i = 0; i < n; i++)
                {
                    float a = 6.2832f * i / n;
                    var p = near + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ring;
                    if (Mathf.Abs(p.x) > Farm.East - 2f || Mathf.Abs(p.y) > Farm.North - 2f || Roofed(p) || (Farm.Settle(p, Rules.ShipWide, Gone) - p).sqrMagnitude > 1e-6f) continue;
                    spot = p;
                    return true;
                }
            }
            return false;

            bool Roofed(Vector2 p)
            {
                foreach (var h in Farm.Houses) if (p.x > h.Low.x - Rules.ShipWide && p.x < h.High.x + Rules.ShipWide && p.y > h.Low.y - Rules.ShipWide && p.y < h.High.y + Rules.ShipWide) return true;
                return false;
            }
        }

        /// <summary>What the beam would take hold of here, or -1.</summary>
        public int Grip(Vector2 p)
        {
            int roof = Farm.RoofOver(p);
            if (roof >= 0 && !Ripped[roof]) return RoofGrip(roof);
            int best = -1;
            float gap = Rules.BeamReach;
            for (int i = 0; i < Cows.Length; i++) if (!Cows[i].Gone && !Covered(Cows[i].At)) Try(CowGrip(i), Cows[i].At, 0.3f);
            for (int i = 0; i < Gone.Length; i++) if (!Gone[i] && !Covered(Farm.Hideouts[i].At)) Try(HideoutGrip(i), Farm.Hideouts[i].At, 0f);
            return best;

            void Try(int what, Vector2 at, float eager) { float far = (at - p).magnitude - eager; if (far < gap) { gap = far; best = what; } }
        }

        void Pull(float dt)
        {
            var s = Ship;
            var f = Farmer;
            f.InBeam = 0f;
            if (!s.Beam) { Drop(dt); return; }

            // The farmer: too heavy when they struggle, but a tracker sticks.
            if (!f.Inside && !Covered(f.At) && (f.At - s.At).magnitude < Rules.BeamReach)
            {
                f.InBeam = 1f;
                if (f.Calls == 0 && (f.Tag += dt / Rules.TagTime) >= 1f) { f.Tag = 1f; f.Calls = Rules.TrackerTimes; Say(Happening.Tagged, f.At); }
            }

            // It keeps hold of what it has for as long as it's near enough.
            if (s.Lifting >= 0 && (Place(s.Lifting) - s.At).magnitude > (s.Lifting < Farm.Roofs.Length ? 4.6f : 3.2f)) { Drop(dt); return; }
            if (s.Lifting < 0) { s.Lifting = Grip(s.At); s.Lift = 0f; }
            if (s.Lifting < 0) return;
            int n = s.Lifting;
            bool roof = n < Farm.Roofs.Length, cow = n >= Farm.Roofs.Length + Farm.Hideouts.Length;
            s.Lift += dt / (roof ? Rules.RoofTime : cow ? Rules.CowTime : Rules.HideoutTime);
            if (s.Lift < 1f) return;
            s.Lifting = -1; s.Lift = 0f;
            if (roof) { Ripped[n] = true; Say(Happening.Ripped, Farm.Roofs[n].Middle, n); return; }
            n -= Farm.Roofs.Length;
            if (cow)
            {
                n -= Farm.Hideouts.Length;
                Cows[n].Gone = true;
                s.Battery = Mathf.Min(100f, s.Battery + Rules.CowGain);
                Say(Happening.Taken, Cows[n].At, HideoutGrip(0) + Farm.Hideouts.Length + n);
                return;
            }
            Gone[n] = true; Warm[n] = 0f;
            Say(Happening.Taken, Farm.Hideouts[n].At, HideoutGrip(n));
            if (f.Hidden != n) return;
            // Somebody falls out of it.
            f.Hidden = -1; f.In = 0f; f.Stun = Mathf.Max(f.Stun, 0.5f);
            if (f.Calls == 0) { f.Tag = 1f; f.Calls = Rules.TrackerTimes; }
            Say(Happening.Spilled, f.At);
        }

        void Drop(float dt)
        {
            if (Ship.Lifting < 0) return;
            Ship.Lift -= Rules.LiftSlack * dt;
            if (Ship.Lift <= 0f) { Ship.Lift = 0f; Ship.Lifting = -1; }
        }

        public Vector2 Place(int grip)
        {
            if (grip < Farm.Roofs.Length) return Farm.Roofs[grip].Middle;
            grip -= Farm.Roofs.Length;
            return grip < Farm.Hideouts.Length ? Farm.Hideouts[grip].At : Cows[grip - Farm.Hideouts.Length].At;
        }

        // ---------------------------------------------------------------- the farmer

        void Move(Pad pad, float dt)
        {
            var me = Farmer;
            me.Yaw = Mathf.Repeat(me.Yaw + pad.Look.x, 360f);
            me.Pitch = Mathf.Clamp(me.Pitch + pad.Look.y, -80f, 80f);
            me.Safe = Mathf.Max(0f, me.Safe - dt); me.Stun = Mathf.Max(0f, me.Stun - dt); me.Shown = Mathf.Max(0f, me.Shown - dt);
            me.In = Mathf.MoveTowards(me.In, me.Hidden >= 0 ? 1f : 0f, dt / Rules.OutTime);
            Shine(pad, dt);
            if (me.Hidden >= 0 || me.Held)
            {
                me.Going = Vector2.zero; me.Sprinting = false;
                me.Breath = Mathf.Min(1f, me.Breath + dt / Rules.SprintRest);
                if (me.Breath > 0.5f) me.Winded = false;
                me.Duck = Mathf.MoveTowards(me.Duck, me.Held ? 0f : 0.7f, dt / 0.2f);
                if (me.Held) Wriggle(pad, dt);
                return;
            }

            bool low = pad.Crouch, corn = Farm.InCorn(me.At);
            me.Duck = Mathf.MoveTowards(me.Duck, low ? 1f : 0f, dt / 0.18f);
            var want = Vector2.ClampMagnitude(pad.Move, 1f);
            me.Sprinting = pad.Jump && !low && !me.Winded && want.y > 0.3f && me.Stun <= 0f && me.Doing == Job.None;
            me.Breath = Mathf.Clamp01(me.Breath + (me.Sprinting ? -dt / Rules.SprintTime : dt / Rules.SprintRest));
            if (me.Breath <= 0f) me.Winded = true; else if (me.Breath > 0.5f) me.Winded = false;

            float speed = Mathf.Lerp(me.Sprinting ? Rules.SprintSpeed : Rules.RunSpeed, Rules.SneakSpeed, me.Duck);
            if (me.Safe > 0f) speed *= Rules.RushFactor;
            if (corn) speed *= Rules.CornSlow;
            if (me.InBeam > 0f && Ship.State == ShipPhase.Flying) speed *= Rules.BeamDrag;
            if (me.Stun > 0f) speed *= Rules.RayFactor;
            if (me.Doing != Job.None) speed = 0f;
            var ahead = Heading(me.Yaw);
            var going = (new Vector2(ahead.y, -ahead.x) * want.x + ahead * want.y) * speed;
            me.Going = Vector2.MoveTowards(me.Going, going, (going.sqrMagnitude > me.Going.sqrMagnitude ? 32f : 40f) * dt);

            var before = me.At;
            me.At = Farm.Settle(PastLegs(PastCows(me.At + me.Going * dt)), Rules.Radius, Gone);
            float moved = (me.At - before).magnitude;
            if (me.Going.sqrMagnitude > 0.01f && moved < me.Going.magnitude * dt * 0.3f) me.Going *= 0.8f;
            stride += moved; quiet -= dt;
            if (stride < (me.Duck > 0.5f ? 1f : me.Sprinting ? 1.9f : 1.55f)) return;
            stride = 0f;
            Say(corn ? Happening.Rustle : Happening.Step, me.At, me.Duck > 0.5f ? 1f : me.Sprinting ? 2f : 0f);
            float loud = me.Duck > 0.5f ? 0f : (me.Sprinting ? Rules.HearSprint : Rules.HearRun) + (corn ? Rules.HearCorn : 0f);
            if (loud > 0f && quiet <= 0f) { quiet = 0.55f; Hear(me.At, loud, false); }
        }

        void Shine(Pad pad, float dt)
        {
            var me = Farmer;
            var it = Alien;
            me.TorchOn = pad.Aim && !me.Flat && !me.Held && !me.Inside;
            me.Torch = Mathf.Clamp01(me.Torch + (me.TorchOn ? -dt / Rules.TorchTime : dt / Rules.TorchRest));
            if (me.Torch <= 0f) me.Flat = true; else if (me.Torch > 0.35f) me.Flat = false;
            var to = it.At - me.At;
            bool lit = me.TorchOn && it.Out && it.Tough <= 0f && it.Down <= 0f && to.magnitude < Rules.TorchRange && Off(me.Yaw, to) < Rules.TorchAngle + 20f / Mathf.Max(1f, to.magnitude)
                && Off(it.Yaw, -to) < 75f && Farm.Clear(me.At, it.At, 1.45f, Gone);
            it.Glare = Mathf.Clamp01(it.Glare + (lit ? dt / Rules.GlareTime : -dt * 1.5f));
            if (it.Glare < 1f) return;
            it.Glare = 0f; it.Dazzled = Rules.DazzleTime; it.Tough = Rules.DazzleRest; it.Leaping = 0f;
            Say(Happening.Dazzled, it.At);
        }

        void Wriggle(Pad pad, float dt)
        {
            var me = Farmer;
            float need = Rules.LooseFirst + Rules.LooseMore * (me.Grabs - 1);
            me.Loose = Mathf.Max(0f, me.Loose - Rules.LooseSlack / need * dt);
            bool tug = pad.Fire && !oldFarmer.Fire || pad.Jump && !oldFarmer.Jump;
            if (!tug) return;
            me.Loose += 1f / need;
            Say(Happening.Struggle, me.At, me.Loose);
            if (me.Loose < 1f) return;
            me.Held = false; me.Loose = 0f; me.Safe = Rules.SafeTime; me.Breath = Mathf.Max(me.Breath, 0.6f); me.Winded = false;
            me.At = Farm.Settle(Alien.At + Heading(Alien.Yaw + 180f) * 1f, Rules.Radius, Gone);
            Alien.Carrying = false; Alien.Dazzled = Mathf.Max(Alien.Dazzled, Rules.FreeStun); Alien.Tough = Mathf.Max(Alien.Tough, Rules.FreeStun + 3f);
            Say(Happening.Free, me.At);
        }

        /// <summary>What the farmer could get their hands on, nearest first.</summary>
        public Job InReach(out int which)
        {
            var me = Farmer;
            which = -1;
            if (me.Held) return Job.None;
            if (me.Hidden >= 0) { which = me.Hidden; return Job.Leave; }
            var ahead = Heading(me.Yaw);
            var best = Job.None;
            float gap = Rules.Reach;
            int found = -1;
            if (Ship.State == ShipPhase.Parked && (Ship.At - me.At).magnitude < Rules.WireReach) { which = 0; return Job.Wire; }
            for (int i = 0; i < Gone.Length; i++)
            {
                if (Gone[i]) continue;
                Try(Job.Hide, i, Farm.Hideouts[i].Door, 0f, Farm.Hideouts[i].At);
            }
            if (Gun >= 0) Try(Job.Gun, Gun, Farm.GunSpots[Gun], 0.35f, Farm.GunSpots[Gun]);
            for (int i = 0; i < Noise.Length; i++) if (Noise[i] == 0f) Try(Job.Racket, i, Farm.Rackets[i], Farm.RacketWide[i], Farm.Rackets[i]);
            which = found;
            return best;

            void Try(Job job, int i, Vector2 at, float wide, Vector2 look)
            {
                float far = Mathf.Max(0f, (at - me.At).magnitude - wide);
                var to = look - me.At;
                if (far >= gap || to.magnitude > 0.5f && Vector2.Dot(to.normalized, ahead) < 0.35f) return;
                gap = far; best = job; found = i;
            }
        }

        public static float Needs(Job job) => job == Job.Hide ? Rules.HideTime : job == Job.Wire ? Rules.WireTime : Rules.UseTime;

        void Work(Pad pad, float dt)
        {
            var me = Farmer;
            if (me.Held || me.Stun > 0f) { Stop(); return; }
            if (pad.Reload && !oldFarmer.Reload && me.Hidden < 0) Shoot();

            var job = InReach(out int which);
            if (job == Job.Leave)
            {
                me.Doing = Job.None; me.Progress = 0f;
                if (pad.Fire && !oldFarmer.Fire && me.In >= 1f) Leave();
                return;
            }
            if (!pad.Fire || job == Job.None) { Stop(); return; }
            if (job != me.Doing || which != me.Which)
            {
                // Holding the button down goes on to nothing new: it has to be pressed for each job.
                if (oldFarmer.Fire && me.Doing == Job.None) return;
                me.Doing = job; me.Which = which; me.Progress = job == Job.Wire ? Ship.Wired : 0f;
            }
            me.Progress += dt / Needs(job);
            if (job == Job.Wire)
            {
                Ship.Wired = Mathf.Min(1f, me.Progress);
                wireSay -= dt;
                if (wireSay <= 0f) { wireSay = 0.7f; Say(Happening.Wiring, Ship.At, Ship.Wired); Hear(Ship.At, Rules.HearWiring, true); }
            }
            if (me.Progress < 1f) return;
            Stop();
            switch (job)
            {
                case Job.Hide:
                    me.Hidden = which; me.At = Farm.Hideouts[which].Door; me.Yaw = Farm.Hideouts[which].Turn; me.Pitch = 0f;
                    Say(Happening.HideIn, me.At, which);
                    Hear(me.At, Rules.HearHide, false);
                    break;
                case Job.Gun: me.Shells = Rules.Shells; Gun = -1; Say(Happening.GotGun, me.At); break;
                case Job.Racket: Noise[which] = Rules.NoiseTime + Rules.NoiseDelay; Say(Happening.NoiseSet, me.At, which); break;
                case Job.Wire: Outcome = 2; Say(Happening.Stolen, Ship.At); break;
            }
        }

        void Stop() { Farmer.Doing = Job.None; Farmer.Which = -1; Farmer.Progress = 0f; }

        void Leave()
        {
            var me = Farmer;
            int from = me.Hidden;
            me.Hidden = -1;
            Say(Happening.HideOut, me.At, from);
            Hear(me.At, Rules.HearHide, false);
            // Bursting out in somebody's face puts them off their stride.
            if (!Alien.Out || (Alien.At - me.At).magnitude > 2.1f || Alien.Down > 0f) return;
            Alien.Dazzled = Mathf.Max(Alien.Dazzled, Rules.StartleTime);
            Alien.Searching = -1; Alien.Progress = 0f;
            me.Safe = Mathf.Max(me.Safe, Rules.StartleTime);
            Say(Happening.Startled, Alien.At, -1f);
        }

        void Shoot()
        {
            var me = Farmer;
            var it = Alien;
            if (me.Shells <= 0) { Say(Happening.Click, me.At); return; }
            me.Shells--;
            Say(Happening.Shot, me.At, me.Yaw);
            Hear(me.At, 200f, true);
            var to = it.At - me.At;
            if (!it.Out || it.Down > 0f || to.magnitude > Rules.GunRange || Off(me.Yaw, to) > Rules.GunAngle + 25f / Mathf.Max(1f, to.magnitude) || !Farm.Clear(me.At, it.At, 1.45f, Gone)) return;
            it.Down = Rules.DownTime; it.Leaping = it.Dazzled = 0f; it.Searching = -1; it.Progress = 0f;
            it.At = Farm.Settle(it.At + to.normalized * 1.2f, Rules.Radius, Gone);
            Say(Happening.Downed, it.At);
        }

        // ---------------------------------------------------------------- the alien

        void Walk(Pad pad, float dt)
        {
            var it = Alien;
            var f = Farmer;
            it.Yaw = Mathf.Repeat(it.Yaw + pad.Look.x * it.Turning, 360f);
            it.Pitch = Mathf.Clamp(it.Pitch + pad.Look.y * it.Turning, -80f, 80f);
            it.RayWait = Mathf.Max(0f, it.RayWait - dt); it.PulseWait = Mathf.Max(0f, it.PulseWait - dt); it.LeapWait = Mathf.Max(0f, it.LeapWait - dt);
            it.Stumbling = Mathf.Max(0f, it.Stumbling - dt); it.Dazzled = Mathf.Max(0f, it.Dazzled - dt); it.Down = Mathf.Max(0f, it.Down - dt); it.Tough = Mathf.Max(0f, it.Tough - dt);
            Heat(dt);
            Fire(dt);

            bool able = it.Down <= 0f && it.Dazzled <= 0f;
            var ahead = Heading(it.Yaw);
            var want = Vector2.ClampMagnitude(pad.Move, 1f);
            var going = (new Vector2(ahead.y, -ahead.x) * want.x + ahead * want.y) * Rules.AlienSpeed;
            if (it.Carrying) going *= Rules.DragSpeed / Rules.AlienSpeed;
            else if (Farm.InCorn(it.At)) going *= Rules.CornSlow;
            if (it.Stumbling > 0f) going *= Rules.StumbleFactor;
            if (it.Dazzled > 0f) going *= Rules.DazzleFactor;
            if (it.Down > 0f || it.Searching >= 0) going = Vector2.zero;
            if (it.Leaping > 0f)
            {
                going = it.LeapWay * Rules.LeapSpeed;
                it.Going = going;
                it.Leaping -= dt;
                if (Close(1.15f)) { Grab(Happening.Grabbed); it.Leaping = 0f; }
                else if (it.Leaping <= 0f) { it.Leaping = 0f; it.Stumbling = Rules.StumbleTime; Say(Happening.Stumble, it.At); }
            }
            it.Going = Vector2.MoveTowards(it.Going, going, 34f * dt);
            var before = it.At;
            it.At = Farm.Settle(PastLegs(PastCows(it.At + it.Going * dt)), Rules.Radius, Gone);
            alienStride += (it.At - before).magnitude;
            if (alienStride > 1.7f) { alienStride = 0f; Say(Happening.AlienStep, it.At, Farm.InCorn(it.At) ? 1f : 0f); }

            if (it.Carrying)
            {
                f.At = Farm.Settle(it.At - ahead * 0.85f, Rules.Radius, Gone);
                f.Safe = 0f;
                if ((it.At - Ship.At).magnitude < Rules.ShipReach) { Outcome = 1; Say(Happening.Abducted, Ship.At); }
                return;
            }
            if (!able) { it.Searching = -1; it.Progress = 0f; return; }

            if (pad.Jump && !oldAlien.Jump && it.LeapWait <= 0f && it.Searching < 0)
            {
                it.LeapWait = Rules.LeapWait; it.Leaping = Rules.LeapTime;
                it.LeapWay = want.sqrMagnitude > 0.1f ? (new Vector2(ahead.y, -ahead.x) * want.x + ahead * want.y).normalized : ahead;
                Say(Happening.Leap, it.At);
            }
            if (pad.Aim && !oldAlien.Aim)
            {
                if (it.PulseWait > 0f) Say(Happening.NotYet, it.At, 1f);
                else { it.PulseWait = Rules.PulseWait; it.PulseAge = 0f; it.PulseAt = it.At; Say(Happening.Pulse, it.At); }
            }

            bool fresh = pad.Fire && !oldAlien.Fire;
            if (fresh && Close(Rules.GrabReach)) { Grab(Happening.Grabbed); return; }
            int here = it.Leaping > 0f ? -1 : Searchable();
            if (pad.Fire && here >= 0 && (fresh || it.Searching == here))
            {
                if (it.Searching != here) { it.Searching = here; it.Progress = 0f; Say(Happening.Searching, Farm.Hideouts[here].At, here); }
                it.Progress += dt / Rules.SearchTime;
                if (it.Progress < 1f) return;
                it.Searching = -1; it.Progress = 0f;
                if (f.Hidden == here) { f.Hidden = -1; f.In = 0f; Grab(Happening.Found); }
                else Say(Happening.Empty, Farm.Hideouts[here].At, here);
                return;
            }
            it.Searching = -1; it.Progress = 0f;
            if (!fresh || it.Leaping > 0f) return;
            if (it.RayWait > 0f) { Say(Happening.NotYet, it.At, 0f); return; }
            it.RayWait = Rules.RayWait;
            it.RayOn = true; it.RayWay = ahead; it.RayAt = it.At + ahead * 0.5f; it.RayGone = 0f;
            Say(Happening.Ray, it.At);
        }

        /// <summary>Whether the farmer is there for the taking.</summary>
        bool Close(float reach)
        {
            var f = Farmer;
            var to = f.At - Alien.At;
            return f.Hidden < 0 && !f.Held && f.Safe <= 0f && to.magnitude < reach && (to.magnitude < 0.7f || Off(Alien.Yaw, to) < 65f) && Farm.Clear(Alien.At, f.At, 1.2f, Gone);
        }

        /// <summary>The hideout in front of the alien, or -1.</summary>
        public int Searchable()
        {
            int best = -1;
            float gap = Rules.SearchReach;
            var ahead = Heading(Alien.Yaw);
            for (int i = 0; i < Gone.Length; i++)
            {
                if (Gone[i]) continue;
                var h = Farm.Hideouts[i];
                var d = Alien.At - h.At;
                var near = h.At + new Vector2(Mathf.Clamp(d.x, -h.Half.x, h.Half.x), Mathf.Clamp(d.y, -h.Half.y, h.Half.y));
                float far = (near - Alien.At).magnitude;
                if (far >= gap || Vector2.Dot((h.At - Alien.At).normalized, ahead) < 0.45f || !Farm.Clear(Alien.At, Vector2.Lerp(Alien.At, near, 0.8f), 1.2f, Gone)) continue;
                gap = far; best = i;
            }
            return best;
        }

        void Grab(Happening how)
        {
            var f = Farmer;
            f.Held = true; f.Loose = 0f; f.Grabs++; f.Stun = 0f; f.TorchOn = false;
            Stop();
            Alien.Carrying = true; Alien.Stumbling = Alien.Leaping = 0f; Alien.Searching = -1;
            Say(how, f.At, f.Grabs);
        }

        void Heat(float dt)
        {
            var it = Alien;
            float was = it.PulseAge * Rules.PulseSpeed;
            it.PulseAge = Mathf.Min(99f, it.PulseAge + dt);
            float now = it.PulseAge * Rules.PulseSpeed, far = (Farmer.At - it.PulseAt).magnitude;
            if (far > Rules.PulseRange || far < was && was > 0f || far >= now) return;
            bool shows = Farmer.Inside ? Warm[Farmer.Hidden] >= Rules.WarmShows : true;
            if (shows) Farmer.Shown = Rules.PulseShows;
        }

        void Fire(float dt)
        {
            var it = Alien;
            if (!it.RayOn) return;
            var next = it.RayAt + it.RayWay * Rules.RaySpeed * dt;
            var f = Farmer;
            var to = f.At - it.RayAt;
            float along = Mathf.Clamp(Vector2.Dot(to, it.RayWay), 0f, Rules.RaySpeed * dt);
            if (f.Hidden < 0 && !f.Held && (it.RayAt + it.RayWay * along - f.At).magnitude < Rules.RayWide + Rules.Radius)
            {
                it.RayOn = false; f.Stun = Rules.RayStun;
                Say(Happening.RayHit, f.At);
                return;
            }
            it.RayGone += Rules.RaySpeed * dt;
            if (it.RayGone > Rules.RayRange || !Farm.Clear(it.RayAt, next, 1.3f, Gone)) { it.RayOn = false; Say(Happening.RayMiss, it.RayAt); return; }
            it.RayAt = next;
        }
    }
}
