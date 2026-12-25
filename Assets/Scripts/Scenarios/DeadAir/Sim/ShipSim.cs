using System;
using System.Collections.Generic;
using UnityEngine;

namespace Derelict.Sim
{
    public sealed class Boarder
    {
        public Vector2 At, Going;
        /// <summary>The wind that has hold of them.</summary>
        public Vector2 Drag;
        public float Yaw, Pitch;
        /// <summary>0 upright, 1 crawling.</summary>
        public float Duck;
        public float Health = Rules.Health;
        /// <summary>Boots locked to the deck: slow, but nothing can pull them off it.</summary>
        public bool Boots;
        /// <summary>What is left in the boots, 0 to 1. Empty, they have to charge halfway before they hold again.</summary>
        public float Grip = 1f;
        public bool Spent;
        public int Decoys = Rules.Decoys;
        /// <summary>What they have their hands on: see ShipSim.InReach. -1 = nothing.</summary>
        public int Working = -1;
        /// <summary>Seconds since something last hurt them.</summary>
        public float Hurt = 99f;
        public float Tall => Mathf.Lerp(Rules.StandTall, Rules.DuckTall, Duck);
        public float Eye => Mathf.Lerp(Rules.StandEye, Rules.DuckEye, Duck);
    }

    /// <summary>
    /// The whole game without any scene objects: Ship is the place, this is what happens in it. The host runs it and
    /// DeadAirState copies out what both machines need to draw it.
    /// </summary>
    public sealed class ShipSim
    {
        public readonly Boarder Runner = new Boarder();
        public readonly System.Random Luck;

        public float Clock = Rules.Seconds, Time;
        /// <summary>The control room the operator is in.</summary>
        public readonly int Lair;

        // The doors and vents: how far shut each is (0 to 1), whether it's meant to be, how long it's jammed open, and how far it has been prised.
        public readonly float[] Shut = new float[Ship.Gaps], Jam = new float[Ship.Gaps], Pried = new float[Ship.Gaps];
        public readonly bool[] Want = new bool[Ship.Gaps];

        // The rooms: how much air is left (0 to 1), and seconds left of each thing.
        public readonly float[] Air = new float[Ship.Rooms], Dark = new float[Ship.Rooms], Steam = new float[Ship.Rooms], Wait = new float[Ship.Rooms], Klaxon = new float[Ship.Rooms], Blow = new float[Ship.Rooms];
        /// <summary>How far open each airlock is, 0 to 1.</summary>
        public readonly float[] Outer = new float[Ship.Rooms];

        // The control rooms, and the emergency lockers.
        public readonly float[] Cranked = new float[Ship.Booths], Patching = new float[Ship.Lockers];
        public readonly bool[] Opened = new bool[Ship.Booths], Used = new bool[Ship.Lockers];

        // The operator.
        public float Power = 70f, Blackout;
        public Vector2 Cursor = Scope.Middle;
        float cursorSpeed;
        /// <summary>What the last sweep showed, and seconds since. Fake: it was a decoy.</summary>
        public Vector2 DotAt;
        public float SweepAge = 99f;
        public int Sweeps;

        public Vector2 DecoyAt;
        public float Decoy;

        /// <summary>The latest things that happened: number n is at [n % Kept].</summary>
        public const int Kept = 16;
        public readonly Moment[] Moments = new Moment[Kept];
        public int MomentCount;

        /// <summary>0 = still going, 1 = the operator was found, 2 = lost in space, 3 = killed aboard, 4 = time ran out.</summary>
        public int Outcome;

        Pad oldRunner, oldOperator;
        float stride, prying;
        readonly float[] flow = new float[Ship.Gaps];

        public ShipSim(int seed)
        {
            Luck = new System.Random(seed);
            for (int i = 0; i < Ship.Rooms; i++) Air[i] = 1f;
            int start = Luck.Next(Ship.Starts.Length);
            Runner.At = Ship.Starts[start];
            Runner.Yaw = start == 0 ? 180f : 0f;
            Lair = Luck.Next(Ship.Booths - 1);
            if (Lair >= Ship.TooNear[start]) Lair++;
            DotAt = Runner.At;
        }

        public static Vector2 Heading(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
        public static float Bearing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;

        void Say(Happening kind, Vector2 at, float what = 0f) => Moments[MomentCount++ % Kept] = new Moment { Kind = kind, At = at, What = what };

        public bool Blocked(int gap) => Shut[gap] > 0.55f;
        public bool Venting(int room) => Outer[room] > 0f;
        public bool Steaming(int room) => Steam[room] > 0f && Steam[room] <= Rules.SteamTime;

        /// <summary>How far the operator is from a control room, as its dead terminal gives it away: to the nearest 10 metres.</summary>
        public int Signal(int booth) => Mathf.RoundToInt((Ship.AllBooths[booth].Middle - Ship.AllBooths[Lair].Middle).magnitude / 10f) * 10;

        public void Step(Pad runner, Pad op, float dt)
        {
            if (Outcome != 0) return;
            Time += dt;
            Clock -= dt;
            Command(op, dt);
            Machinery(dt);
            Breathe(dt);
            Move(runner, dt);
            Work(runner, dt);
            Suffer(dt);
            Sweep(dt);
            oldRunner = runner; oldOperator = op;
            if (Outcome == 0 && Clock <= 0f) { Outcome = 4; Say(Happening.TimeUp, Runner.At); }
        }

        // ---------------------------------------------------------------- the operator

        void Command(Pad pad, float dt)
        {
            // The mouse moves the cursor by hand; keys and sticks push it along, faster the longer they're held.
            cursorSpeed = pad.Move.sqrMagnitude > 0.02f ? Mathf.MoveTowards(cursorSpeed, Rules.CursorFast, 400f * dt) : Rules.CursorSlow;
            Cursor += new Vector2(pad.Look.x, -pad.Look.y) * Rules.CursorPerDegree + new Vector2(pad.Move.x, -pad.Move.y) * cursorSpeed * dt;
            Cursor = new Vector2(Mathf.Clamp(Cursor.x, 4f, Scope.Wide - 4f), Mathf.Clamp(Cursor.y, 4f, Scope.High - 4f));

            if (Blackout > 0f)
            {
                if ((Blackout -= dt) > 0f) return;
                Blackout = 0f; Power = Rules.PowerAfter;
                Say(Happening.PowerBack, Ship.AllBooths[Lair].Middle);
            }
            int shut = 0;
            foreach (bool w in Want) if (w) shut++;
            Power = Mathf.Min(100f, Power + (Rules.PowerGain - shut * Rules.ShutDrain) * dt);
            if (Power <= 0f)
            {
                Power = 0f; Blackout = Rules.BlackoutTime;
                for (int i = 0; i < Ship.Gaps; i++) if (Want[i]) { Want[i] = false; Say(Happening.DoorOpen, Ship.AllGaps[i].At, i); }
                Say(Happening.Blackout, Ship.AllBooths[Lair].Middle);
                return;
            }

            if (pad.Fire && !oldOperator.Fire)
            {
                int device = Scope.Under(Cursor);
                if (device >= 0 && !Throw(device)) Say(Happening.Denied, Ship.DeviceAt(device), device);
            }
            if (pad.Aim && !oldOperator.Aim)
            {
                int room = Scope.RoomUnder(Cursor);
                if (room >= 0 && Dark[room] <= 0f && Spend(Rules.DarkCost)) { Dark[room] = Rules.DarkTime; Say(Happening.LightsOut, Ship.AllRooms[room].Middle, room); }
                else if (room >= 0) Say(Happening.Denied, Ship.AllRooms[room].Middle, Ship.Gaps + room);
            }
            if (pad.Reload && !oldOperator.Reload && SweepAge > 0.6f)
            {
                if (Spend(Rules.SweepCost)) Look(); else Say(Happening.Denied, Runner.At, -1f);
            }
        }

        bool Spend(float cost)
        {
            if (Power < cost) return false;
            Power -= cost;
            return true;
        }

        /// <summary>The operator's switch for a door, vent, steam line or airlock. False if it can't be thrown now.</summary>
        public bool Throw(int device)
        {
            if (Blackout > 0f) return false;
            if (device < Ship.Gaps)
            {
                if (Jam[device] > 0f || !Want[device] && !Spend(Rules.DoorCost)) return false;
                Want[device] = !Want[device];
                Pried[device] = 0f;
                Say(Want[device] ? Happening.DoorShut : Happening.DoorOpen, Ship.AllGaps[device].At, device);
                return true;
            }
            int room = device - Ship.Gaps;
            bool airlock = Ship.AllRooms[room].Airlock;
            if (Wait[room] > 0f || !Spend(airlock ? Rules.AirlockCost : Rules.SteamCost)) return false;
            if (airlock) { Klaxon[room] = Rules.KlaxonTime; Wait[room] = Rules.AirlockWait; Say(Happening.Klaxon, Ship.AllRooms[room].Trap, device); }
            else { Steam[room] = Rules.SteamTime + Rules.SteamWarn; Wait[room] = Rules.SteamWait; Say(Happening.Steam, Ship.AllRooms[room].Trap, device); }
            return true;
        }

        void Sweep(float dt)
        {
            SweepAge += dt;
            if (Blackout <= 0f && SweepAge >= Rules.SweepSeconds) Look();
        }

        void Look()
        {
            DotAt = Decoy > 0f ? DecoyAt : Runner.At;
            SweepAge = 0f;
            Sweeps++;
            Say(Happening.Sweep, DotAt);
        }

        // ---------------------------------------------------------------- the ship

        void Machinery(float dt)
        {
            for (int i = 0; i < Ship.Gaps; i++)
            {
                Jam[i] = Mathf.Max(0f, Jam[i] - dt);
                float was = Shut[i];
                Shut[i] = Mathf.MoveTowards(was, Want[i] ? 1f : 0f, dt / Rules.DoorMove);
                if (was > 0.55f || Shut[i] <= 0.55f) continue;
                var g = Ship.AllGaps[i];
                var d = Runner.At - g.At;
                if (g.Across) d = new Vector2(d.y, d.x);
                if (Mathf.Abs(d.x) > g.Half || Mathf.Abs(d.y) > 0.36f) continue;
                Say(Happening.Crushed, Runner.At, i);
                Hit(Rules.CrushHurt, 3);
            }
            for (int r = 0; r < Ship.Rooms; r++)
            {
                if (Dark[r] > 0f && (Dark[r] -= dt) <= 0f) { Dark[r] = 0f; Say(Happening.LightsOn, Ship.AllRooms[r].Middle, r); }
                Steam[r] = Mathf.Max(0f, Steam[r] - dt);
                Wait[r] = Mathf.Max(0f, Wait[r] - dt);
                if (Klaxon[r] > 0f && (Klaxon[r] -= dt) <= 0f) { Klaxon[r] = 0f; Blow[r] = Rules.BlowTime; Say(Happening.Blown, Ship.AllRooms[r].Trap, r); }
                if (Blow[r] > 0f && (Blow[r] -= dt) <= 0f) { Blow[r] = 0f; Say(Happening.Sealed, Ship.AllRooms[r].Trap, r); }
                Outer[r] = Mathf.MoveTowards(Outer[r], Blow[r] > 0f ? 1f : 0f, dt / Rules.AirlockMove);
            }
            for (int b = 0; b < Ship.Booths; b++) if (!Opened[b] && Runner.Working != Ship.Gaps + b) Cranked[b] = Mathf.Max(0f, Cranked[b] - Rules.HatchSlack * dt);
            for (int i = 0; i < Ship.Gaps; i++) if (Runner.Working != i) Pried[i] = Mathf.Max(0f, Pried[i] - 0.5f * dt);
            Decoy = Mathf.Max(0f, Decoy - dt);
        }

        /// <summary>Air runs from full rooms to empty ones through whatever is open, and out of the airlocks for good.</summary>
        void Breathe(float dt)
        {
            for (int i = 0; i < Ship.Gaps; i++)
            {
                var g = Ship.AllGaps[i];
                float wide = Mathf.Clamp01(1f - Shut[i]) * g.Half * (g.Vent ? 1f : 2f);
                flow[i] = (Air[g.A] - Air[g.B]) * wide * Rules.Flow;
                Air[g.A] -= flow[i] * dt / Ship.AllRooms[g.A].Area;
                Air[g.B] += flow[i] * dt / Ship.AllRooms[g.B].Area;
            }
            for (int r = 0; r < Ship.Rooms; r++)
            {
                if (Outer[r] > 0f) Air[r] -= Leak(r) * dt / Ship.AllRooms[r].Area;
                else Air[r] = Mathf.Min(1f, Air[r] + Rules.Refill * dt);
                Air[r] = Mathf.Clamp01(Air[r]);
            }
        }

        float Leak(int room) => Air[room] * Outer[room] * Ship.AirlockHalf * 2f * Rules.Flow;

        /// <summary>The wind at a point: towards every opening the air is leaving by, harder the nearer it is.</summary>
        public Vector2 Wind(Vector2 p)
        {
            int room = Ship.RoomAt(p);
            var wind = Vector2.zero;
            for (int i = 0; i < Ship.Gaps; i++)
            {
                var g = Ship.AllGaps[i];
                if (g.A != room && g.B != room || Mathf.Abs(flow[i]) < 0.05f) continue;
                Add(g.At, g.Across, g.A == room ? flow[i] : -flow[i]);
            }
            if (Outer[room] > 0f)
            {
                var to = Ship.AllRooms[room].Trap - p;
                float leaving = Leak(room), far = to.magnitude;
                wind += (far > 1f ? to / far : new Vector2(0f, Mathf.Sign(Ship.AllRooms[room].Trap.y))) * leaving / (Mathf.PI * Mathf.Max(far, 0.8f));
            }
            return wind * Rules.Pull;

            void Add(Vector2 at, bool across, float leaving)
            {
                var to = at - p;
                float far = to.magnitude;
                // Right in the opening it blows straight through.
                var way = far > 0.9f ? to / far : (across ? new Vector2(1f, 0f) : new Vector2(0f, 1f)) * Through(at, across, room);
                wind += way * leaving / (Mathf.PI * Mathf.Max(far, 0.8f));
            }
        }

        /// <summary>Which way is out of a room through an opening in its wall: 1 or -1.</summary>
        static float Through(Vector2 at, bool across, int room)
        {
            var middle = Ship.AllRooms[room].Middle;
            return Mathf.Sign(across ? at.x - middle.x : at.y - middle.y);
        }

        // ---------------------------------------------------------------- the intruder

        void Move(Pad pad, float dt)
        {
            var me = Runner;
            me.Yaw = Mathf.Repeat(me.Yaw + pad.Look.x, 360f);
            me.Pitch = Mathf.Clamp(me.Pitch + pad.Look.y, -80f, 80f);
            me.Boots = pad.Hold && !me.Spent;
            me.Grip = Mathf.Clamp01(me.Grip + (me.Boots ? -dt / Rules.GripTime * Mathf.Clamp01(Wind(me.At).magnitude / 2f) : dt / Rules.GripCharge));
            if (me.Grip <= 0f) me.Spent = true; else if (me.Grip >= 0.5f) me.Spent = false;
            bool low = pad.Crouch || Ship.VentAt(me.At) >= 0;
            me.Duck = Mathf.MoveTowards(me.Duck, low ? 1f : 0f, dt / 0.18f);

            float speed = me.Boots ? Rules.BootSpeed : Mathf.Lerp(Rules.RunSpeed, Rules.CrawlSpeed, me.Duck);
            if (me.Working >= 0) speed = 0f;
            var ahead = Heading(me.Yaw);
            var want = Vector2.ClampMagnitude(pad.Move, 1f);
            var going = (new Vector2(ahead.y, -ahead.x) * want.x + ahead * want.y) * speed;
            me.Going = Vector2.MoveTowards(me.Going, going, (going.sqrMagnitude > me.Going.sqrMagnitude ? 34f : 42f) * dt);

            // Hands on a door hold as well as boots do.
            bool held = me.Boots || me.Working >= 0;
            me.Drag = Vector2.Lerp(me.Drag, held ? Vector2.zero : Vector2.ClampMagnitude(Wind(me.At), 11f), 1f - Mathf.Exp(-(held ? 14f : 7f) * dt));

            var before = me.At;
            var step = (me.Going + me.Drag) * dt;
            int parts = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / 0.1f)); // even standing still: a door can push
            for (int i = 0; i < parts; i++) me.At = Ship.Settle(me.At + step / parts, Rules.Radius, me.Tall, this);
            if (dt > 0f)
            {
                // Don't build up speed against a wall.
                var moved = (me.At - before) / dt - me.Drag;
                if (me.Going.sqrMagnitude > 0.01f && Vector2.Dot(moved, me.Going) < me.Going.sqrMagnitude * 0.3f) me.Going *= 0.8f;
            }

            stride += me.Going.magnitude * dt;
            if (stride > (me.Boots ? 0.7f : me.Duck > 0.5f ? 1f : Rules.StepLength)) { stride = 0f; Say(Happening.Footstep, me.At, me.Boots ? 2f : me.Duck > 0.5f ? 1f : 0f); }

            foreach (var r in Ship.AllRooms)
            {
                if (!r.Airlock || Mathf.Abs(me.At.y) < Ship.Beam + 0.3f || Mathf.Abs(me.At.x - r.Trap.x) > Ship.AirlockHalf || Mathf.Sign(me.At.y) != Mathf.Sign(r.Trap.y)) continue;
                Outcome = 2;
                Say(Happening.Spaced, me.At);
            }
        }

        /// <summary>What the intruder could get their hands on: a shut door or vent, then Ship.Gaps + a hatch, then Ship.Gaps + Ship.Booths + a locker. Or -1.</summary>
        public int InReach()
        {
            int best = -1;
            float gap = Rules.Reach;
            var ahead = Heading(Runner.Yaw);
            for (int i = 0; i < Ship.Gaps; i++) if (Want[i] && Shut[i] > 0.4f) Try(i, Ship.AllGaps[i].At);
            for (int i = 0; i < Ship.Booths; i++) if (!Opened[i]) Try(Ship.Gaps + i, Ship.AllBooths[i].Hatch);
            for (int i = 0; i < Ship.Lockers; i++) if (!Used[i]) Try(Ship.Gaps + Ship.Booths + i, Ship.AllLockers[i].At);
            return best;

            void Try(int what, Vector2 at)
            {
                var to = at - Runner.At;
                float far = to.magnitude;
                if (far >= gap || far > 0.4f && Vector2.Dot(to / far, ahead) < 0.45f) return;
                gap = far; best = what;
            }
        }

        /// <summary>How far along the job in their hands is, 0 to 1.</summary>
        public float Progress(int what) => what < 0 ? 0f : what < Ship.Gaps ? Pried[what] : what < Ship.Gaps + Ship.Booths ? Cranked[what - Ship.Gaps] : Patching[what - Ship.Gaps - Ship.Booths];

        void Work(Pad pad, float dt)
        {
            var me = Runner;
            if (Outcome != 0) return;
            if (pad.Reload && !oldRunner.Reload && me.Decoys > 0 && Decoy <= 0f)
            {
                me.Decoys--;
                Decoy = Rules.DecoyTime;
                DecoyAt = Ship.Settle(me.At + Heading(me.Yaw) * 0.5f, 0.2f, 0.5f, this);
                Say(Happening.Decoy, DecoyAt);
            }

            int what = pad.Fire ? InReach() : -1;
            if (what >= Ship.Gaps + Ship.Booths && me.Health >= Rules.Health) what = -1;
            if (what != me.Working) { if (what < 0 || what >= Ship.Gaps + Ship.Booths) Array.Clear(Patching, 0, Patching.Length); prying = 0f; }
            me.Working = what;
            if (what < 0) return;
            prying -= dt;
            if (what < Ship.Gaps)
            {
                var g = Ship.AllGaps[what];
                if (prying <= 0f) { prying = 0.55f; Say(Happening.Prying, g.At, what); }
                if ((Pried[what] += dt / (g.Vent ? Rules.VentTime : Rules.DoorTime)) < 1f) return;
                Pried[what] = 0f; Want[what] = false; Jam[what] = Rules.JamTime;
                Say(Happening.Forced, g.At, what);
            }
            else if (what < Ship.Gaps + Ship.Booths)
            {
                int b = what - Ship.Gaps;
                var o = Ship.AllBooths[b];
                if (prying <= 0f) { prying = 0.6f; Say(Happening.Cranking, o.Hatch, b); }
                if ((Cranked[b] += dt / Rules.HatchTime) < 1f) return;
                Cranked[b] = 1f; Opened[b] = true;
                if (b == Lair) { Outcome = 1; Say(Happening.Found, o.Hatch, b); }
                else Say(Happening.WrongRoom, o.Hatch, b);
            }
            else
            {
                int k = what - Ship.Gaps - Ship.Booths;
                if ((Patching[k] += dt / Rules.PatchTime) < 1f) return;
                Used[k] = true;
                me.Health = Mathf.Min(Rules.Health, me.Health + Rules.PatchHealth);
                Say(Happening.Patched, Ship.AllLockers[k].At, k);
            }
            me.Working = -1;
        }

        float cough;

        void Suffer(float dt)
        {
            var me = Runner;
            me.Hurt += dt;
            if (Outcome != 0) return;
            int room = Ship.RoomAt(me.At);
            cough -= dt;
            if (Steaming(room))
            {
                if (cough <= 0f) { cough = 0.5f; Say(Happening.Scalded, me.At); }
                Hit(Rules.SteamHurt * dt, 3);
            }
            float thin = Mathf.InverseLerp(Rules.ThinAir, Rules.NoAir, Air[room]);
            if (thin <= 0f) return;
            if (cough <= 0f) { cough = 0.9f; Say(Happening.Choking, me.At, thin); }
            Hit(Rules.ChokeHurt * thin * dt, 3);
        }

        void Hit(float hurt, int how)
        {
            Runner.Health -= hurt;
            Runner.Hurt = 0f;
            if (Runner.Health > 0f || Outcome != 0) return;
            Runner.Health = 0f;
            Outcome = how;
            Say(Happening.Killed, Runner.At);
        }
    }
}
