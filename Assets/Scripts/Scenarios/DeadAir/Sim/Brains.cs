using System;
using System.Collections.Generic;
using UnityEngine;

namespace Derelict.Sim
{
    /// <summary>
    /// The computer players. They press the same buttons as a person, and only act on what someone in their place could see or hear:
    /// the operator knows the map and the last sweep, the intruder knows the rooms they have been in.
    /// </summary>
    public abstract class Brain
    {
        protected readonly ShipSim sim;
        /// <summary>0 = easy, 1 = hard.</summary>
        protected readonly float skill;
        protected readonly System.Random luck;

        protected Brain(ShipSim sim, float skill, int seed) { this.sim = sim; this.skill = Mathf.Clamp01(skill); luck = new System.Random(seed); }

        public abstract Pad Think(float dt);

        protected float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);
        protected float Roll() => (float)luck.NextDouble();
        protected float Roll(float a, float b) => a + (b - a) * Roll();
    }

    /// <summary>Plays the intruder: tries the control rooms one by one, follows the lights in the cables, and runs from trouble.</summary>
    public sealed class BoarderBrain : Brain
    {
        readonly Paths route = new Paths(), far = new Paths();
        /// <summary>Which control rooms could still be the one, and which doors were shut when last seen.</summary>
        readonly bool[] could = new bool[Ship.Booths], shut = new bool[Ship.Gaps];
        readonly float[] cost = new float[Ship.Gaps + Ship.Booths], fear = new float[Ship.Rooms];
        readonly List<Vector2> cable = new List<Vector2>();
        int heard, goal = -1, locker = -1;
        float think, notice, stuckFor, sidestep, sideways, decoyWait = 6f;
        Vector2 stuckAt, flee;
        bool fleeing;

        public BoarderBrain(ShipSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            for (int i = 0; i < could.Length; i++) could[i] = true;
            stuckAt = sim.Runner.At;
        }

        public override Pad Think(float dt)
        {
            var me = sim.Runner;
            int room = Ship.RoomAt(me.At);
            Watch(room);
            decoyWait -= dt;

            // Trouble in here takes a moment to sink in.
            bool alarm = sim.Klaxon[room] > 0f || sim.Outer[room] > 0f, steam = sim.Steam[room] > 0f, thin = sim.Air[room] < 0.5f;
            notice = alarm || steam || thin ? notice + dt : 0f;
            bool knows = notice > By(0.75f, 0.35f);

            think -= dt;
            if (think <= 0f) { think = By(0.4f, 0.15f); Decide(room, knows && (alarm || steam || thin)); }

            var pad = new Pad();
            var next = route.Next(me.At);
            Vector2 look = next;
            Vector2? walk = next;
            int reach = sim.InReach();

            // A shut door on the way, the right hatch, or a locker: get hold of it.
            int hatch = goal >= 0 ? Ship.Gaps + goal : -1, kit = locker >= 0 ? Ship.Gaps + Ship.Booths + locker : -1;
            Vector2? hands = null;
            if (!fleeing && hatch >= 0 && locker < 0 && (Ship.AllBooths[goal].Hatch - me.At).magnitude < 1.1f) hands = Ship.AllBooths[goal].Hatch;
            else if (kit >= 0 && (Ship.AllLockers[locker].At - me.At).magnitude < 1.1f) hands = Ship.AllLockers[locker].At;
            else
                for (int i = 0; i < Ship.Gaps; i++)
                {
                    var to = Ship.AllGaps[i].At - me.At;
                    if (sim.Shut[i] < 0.4f || !sim.Want[i] || to.magnitude > 1.05f || Vector2.Dot(to, next - me.At) < 0f) continue;
                    hands = Ship.AllGaps[i].At;
                }
            if (hands.HasValue)
            {
                look = hands.Value;
                pad.Fire = reach >= 0 && (reach == hatch || reach == kit || reach < Ship.Gaps);
                if (pad.Fire) walk = null;
                else walk = hands;
            }

            // Turn like a person.
            var aim = look - me.At;
            float turn = By(260f, 480f);
            if (aim.sqrMagnitude > 0.01f) pad.Look.x = Mathf.Clamp(Mathf.DeltaAngle(me.Yaw, ShipSim.Bearing(aim)) * Mathf.Min(1f, dt * 14f), -turn * dt, turn * dt);
            pad.Look.y = Mathf.Clamp((hands.HasValue ? -12f : -2f) - me.Pitch, -60f * dt, 60f * dt);

            if (walk.HasValue && (walk.Value - me.At).sqrMagnitude > 0.02f)
            {
                var way = (walk.Value - me.At).normalized;
                stuckFor += dt;
                if ((me.At - stuckAt).sqrMagnitude > 0.16f) { stuckFor = 0f; stuckAt = me.At; }
                if (stuckFor > 0.6f && !me.Boots) { stuckFor = 0f; sidestep = 0.35f; sideways = Roll() < 0.5f ? -1f : 1f; }
                if (sidestep > 0f) { sidestep -= dt; way = (way * 0.2f + new Vector2(way.y, -way.x) * sideways).normalized; }
                Vector2 ahead = ShipSim.Heading(me.Yaw + pad.Look.x), right = new Vector2(ahead.y, -ahead.x);
                pad.Move = new Vector2(Vector2.Dot(way, right), Vector2.Dot(way, ahead));
            }
            else stuckFor = 0f;

            // Down on hands and knees for a vent.
            for (int i = 0; i < Ship.Gaps; i++)
            {
                if (!Ship.AllGaps[i].Vent) continue;
                var d = me.At - Ship.AllGaps[i].At;
                if (Mathf.Abs(d.y) < 0.9f && Mathf.Abs(d.x) < 1.7f && (Mathf.Abs(next.x - me.At.x) > 0.3f)) pad.Crouch = true;
            }

            // Lock the boots when the wind is winning.
            var wind = sim.Wind(me.At);
            if (wind.magnitude > By(4.2f, 2.8f) && knows)
            {
                var out_ = next - me.At;
                bool against = out_.sqrMagnitude < 0.01f || Vector2.Dot(wind, out_.normalized) < 0.3f;
                pad.Hold = against || sim.Outer[room] > 0f && (Ship.AllRooms[room].Trap - me.At).magnitude < 4f;
            }

            // A decoy when it would lead them wrong: just before trying a hatch, or when the traps start.
            if (me.Decoys > 0 && decoyWait <= 0f && sim.Decoy <= 0f && skill > 0.15f && (hands.HasValue && reach == hatch && hatch >= 0 && Roll() < By(0.1f, 1.5f) * dt || knows && steam && Roll() < 0.4f * dt))
            {
                pad.Reload = true;
                decoyWait = 14f;
            }
            return pad;
        }

        /// <summary>Look round the room: which doors are shut, and which way the light in the cable went when something was switched.</summary>
        void Watch(int room)
        {
            for (int i = 0; i < Ship.Gaps; i++) if (Ship.AllGaps[i].A == room || Ship.AllGaps[i].B == room) shut[i] = sim.Want[i];
            for (int b = 0; b < Ship.Booths; b++) if (sim.Opened[b]) could[b] = false;
            for (; heard < sim.MomentCount; heard++)
            {
                if (heard < sim.MomentCount - ShipSim.Kept) continue;
                var m = sim.Moments[heard % ShipSim.Kept];
                if (m.Kind == Happening.WrongRoom)
                {
                    // Its terminal says how far off the signal is.
                    int signal = sim.Signal((int)m.What);
                    for (int b = 0; b < Ship.Booths; b++)
                        if (could[b] && Mathf.Abs((Ship.AllBooths[b].Middle - Ship.AllBooths[(int)m.What].Middle).magnitude - signal) > 5.1f && Roll() < By(0.4f, 0.8f)) could[b] = false;
                }
                if (m.Kind != Happening.DoorShut && m.Kind != Happening.DoorOpen && m.Kind != Happening.Steam && m.Kind != Happening.Klaxon || sim.Runner.Working >= 0 || Roll() > By(0.04f, 0.2f)) continue;
                if (!Glimpse(sim.Lair, (int)m.What, room, out var a, out var z)) continue;
                for (int b = 0; b < Ship.Booths; b++)
                    if (could[b] && b != sim.Lair && (!Glimpse(b, (int)m.What, room, out var c, out var d) || (c - a).magnitude > 1.5f || (d - z).magnitude > 1.5f)) could[b] = false;
            }
        }

        /// <summary>The stretch of a cable that can be seen from inside a room: where the light comes in, and where it goes.</summary>
        bool Glimpse(int booth, int device, int room, out Vector2 first, out Vector2 last)
        {
            first = last = Vector2.zero;
            bool any = false;
            Ship.Cable(booth, device, cable);
            for (int i = 1; i < cable.Count; i++)
                for (float t = 0f; t <= 1f; t += 0.1f)
                {
                    var p = Vector2.Lerp(cable[i - 1], cable[i], t);
                    if (!Ship.AllRooms[room].Holds(p)) continue;
                    if (!any) first = p;
                    any = true; last = p;
                }
            return any && (last - first).magnitude > 1f;
        }

        void Decide(int room, bool trouble)
        {
            var me = sim.Runner;
            for (int i = 0; i < Ship.Gaps; i++) cost[i] = (shut[i] ? (Ship.AllGaps[i].Vent ? Rules.VentTime : Rules.DoorTime) * Rules.RunSpeed + 1f : 0f) + (Ship.AllGaps[i].Vent ? 4f : 0f);
            for (int b = 0; b < Ship.Booths; b++) cost[Ship.Gaps + b] = sim.Opened[b] ? 0f : Paths.Far;
            for (int r = 0; r < Ship.Rooms; r++) fear[r] = 0f;
            if (trouble) fear[room] = 2f;
            for (int i = 0; i < Ship.Gaps; i++)
            {
                // Through an open door they can see what is going on next door.
                if (shut[i]) continue;
                int other = Ship.AllGaps[i].A == room ? Ship.AllGaps[i].B : Ship.AllGaps[i].B == room ? Ship.AllGaps[i].A : -1;
                if (other >= 0 && (sim.Steam[other] > 0f || sim.Klaxon[other] > 0f || sim.Outer[other] > 0f || sim.Air[other] < 0.45f)) fear[other] = 4f;
            }

            // Hurt: patch the suit, if a locker isn't far.
            locker = -1;
            far.Measure(me.At, cost, fear);
            if (me.Health < By(35f, 58f))
            {
                float best = By(12f, 22f);
                for (int i = 0; i < Ship.Lockers; i++) if (!sim.Used[i] && far.To(Front(i)) < best) { best = far.To(Front(i)); locker = i; }
            }

            // The nearest control room that could be the one. Stick with it once chosen.
            float nearest = float.MaxValue;
            int was = goal;
            goal = -1;
            for (int b = 0; b < Ship.Booths; b++)
            {
                if (!could[b] || sim.Opened[b]) continue;
                float way = far.To(Before(b)) - (b == was ? 6f : 0f) - sim.Cranked[b] * 18f;
                if (way < nearest) { nearest = way; goal = b; }
            }
            if (goal < 0) for (int b = 0; b < Ship.Booths; b++) if (!sim.Opened[b]) could[b] = true; // talked themselves out of all of them

            // Get out of a room that's trying to kill them, unless the hatch is nearly open.
            fleeing = false;
            bool almost = goal >= 0 && me.Working == Ship.Gaps + goal && sim.Cranked[goal] > 1f - Mathf.Min(0.9f, me.Health / 100f * By(0.4f, 0.75f));
            if (trouble && !almost)
            {
                float best = float.MaxValue;
                for (int i = 0; i < Ship.Gaps; i++)
                {
                    int other = Ship.AllGaps[i].A == room ? Ship.AllGaps[i].B : Ship.AllGaps[i].B == room ? Ship.AllGaps[i].A : -1;
                    if (other < 0 || fear[other] > 0f) continue;
                    var over = Ship.AllGaps[i].At + (Ship.AllGaps[i].At - Inwards(i, room)) ;
                    float way = far.To(over);
                    if (way < best) { best = way; flee = over; fleeing = true; }
                }
            }
            route.Measure(fleeing ? flee : locker >= 0 ? Front(locker) : goal >= 0 ? Before(goal) : me.At, cost, fear);
        }

        /// <summary>A point a step inside the room from one of its doors.</summary>
        static Vector2 Inwards(int gap, int room)
        {
            var g = Ship.AllGaps[gap];
            var middle = Ship.AllRooms[room].Middle;
            float step = g.Vent ? 1.5f : 1f;
            return g.At + (g.Across ? new Vector2(Mathf.Sign(middle.x - g.At.x) * step, 0f) : new Vector2(0f, Mathf.Sign(middle.y - g.At.y) * step));
        }

        static Vector2 Before(int booth) => Ship.AllBooths[booth].Hatch - new Vector2(0f, Ship.AllBooths[booth].Way * 0.7f);
        static Vector2 Front(int locker) => Ship.AllLockers[locker].At + ShipSim.Heading(Ship.AllLockers[locker].Turn) * 0.7f;
    }

    /// <summary>Plays the operator: guesses where the dot is by now, shuts it in and lets the room do the rest.</summary>
    public sealed class OperatorBrain : Brain
    {
        readonly List<int> plan = new List<int>();
        readonly Paths route = new Paths();
        readonly float[] cost = new float[Ship.Gaps + Ship.Booths];
        Vector2 dot, last, speed;
        float dotAge = 99f, lastGap = 1f, wait, dwell, think;
        int seen, heard;
        bool pressed;

        public OperatorBrain(ShipSim sim, float skill, int seed) : base(sim, skill, seed)
        {
            wait = 1f;
            dot = last = sim.Runner.At; // they came aboard with a bang
        }

        public override Pad Think(float dt)
        {
            var pad = new Pad();
            dotAge += dt;
            if (sim.Sweeps != seen)
            {
                seen = sim.Sweeps;
                last = dot; dot = sim.DotAt; lastGap = Mathf.Max(0.5f, dotAge); dotAge = 0f;
                speed = Vector2.ClampMagnitude((dot - last) / lastGap, Rules.RunSpeed);
                think = Mathf.Min(think, By(0.7f, 0.12f));
            }
            for (; heard < sim.MomentCount; heard++)
            {
                if (heard < sim.MomentCount - ShipSim.Kept) continue;
                var m = sim.Moments[heard % ShipSim.Kept];
                // A door that has been forced shows up on the map at once, and so does whoever is at the operator's own hatch.
                if (m.Kind == Happening.Forced || m.Kind == Happening.Cranking && (int)m.What == sim.Lair) { dot = m.At; speed = Vector2.zero; dotAge = 0f; think = Mathf.Min(think, By(0.6f, 0.15f)); }
            }
            if (sim.Blackout > 0f) { plan.Clear(); return pad; }

            think -= dt;
            if (think <= 0f) { think = By(1.5f, 0.45f); Decide(); }

            // Work through the switches, one at a time.
            if (pressed) { pressed = false; return pad; }
            wait -= dt;
            if (plan.Count == 0) return pad;
            var to = Scope.Pixel(Ship.DeviceAt(plan[0])) - sim.Cursor;
            float reach = By(140f, 420f) * dt;
            if (to.magnitude > 3f)
            {
                var step = to.magnitude > reach ? to.normalized * reach : to;
                pad.Look = new Vector2(step.x, -step.y) / Rules.CursorPerDegree;
                dwell = 0f;
                return pad;
            }
            dwell += dt;
            if (dwell < By(0.3f, 0.07f) || wait > 0f) return pad;
            pad.Fire = pressed = true;
            wait = By(0.25f, 0.06f);
            dwell = 0f;
            plan.RemoveAt(0);
            return pad;
        }

        void Decide()
        {
            // Where they are by the time the switches are thrown.
            var guess = dot + speed * Mathf.Min(dotAge + By(0f, 0.5f), 1.4f);
            int room = Ship.RoomAt(dot), then = Ship.RoomAt(guess);
            if (then != room && Joined(room, then) && Roll() < By(0.4f, 1f)) room = then;
            float power = sim.Power;

            if (plan.Count > 0 && Relevant(plan[plan.Count - 1], room)) return; // still at it
            plan.Clear();
            if (dotAge > Rules.SweepSeconds + 1f) return;

            // Their way to the operator, for shutting doors in their face.
            for (int i = 0; i < Ship.Gaps; i++) cost[i] = sim.Want[i] ? 9f : 0f;
            route.Measure(Ship.AllBooths[sim.Lair].Hatch, cost);
            float left = route.To(dot);

            // Let go of doors that no longer do anything.
            int shut = 0;
            foreach (bool w in sim.Want) if (w) shut++;
            if (shut > 2 || power < 45f)
                for (int i = 0; i < Ship.Gaps && plan.Count < (power < 20f ? 4 : 2); i++)
                    if (sim.Want[i] && Ship.AllGaps[i].A != room && Ship.AllGaps[i].B != room) plan.Add(i);

            var ways = new List<int>();
            for (int i = 0; i < Ship.Gaps; i++)
                if ((Ship.AllGaps[i].A == room || Ship.AllGaps[i].B == room) && !sim.Want[i] && sim.Jam[i] <= 0f) ways.Add(i);
            ways.Sort((a, b) => (Ship.AllGaps[a].At - guess).sqrMagnitude.CompareTo((Ship.AllGaps[b].At - guess).sqrMagnitude));

            bool trap = sim.Wait[room] <= By(0f, 0.8f), airlock = Ship.AllRooms[room].Airlock;
            float price = airlock ? Rules.AirlockCost : Rules.SteamCost;
            bool urgent = left < 7f;
            // Shut them in, then throw the switch. A better player shuts more of the ways out, but doesn't wait to shut them all.
            int most = urgent ? 1 : Mathf.RoundToInt(By(1f, 3f));
            // Far from the operator there's time to be choosy: keep enough back for when they get close.
            float keep = left > 12f ? By(0f, 26f) : 0f;
            if (trap && power > price + Rules.DoorCost + 2f + keep && (urgent || Roll() < By(0.55f, 0.95f)))
            {
                for (int i = 0; i < ways.Count && i < most && power - price > Rules.DoorCost * (i + 1); i++) plan.Add(ways[i]);
                int at = airlock || urgent ? plan.Count - Mathf.Min(ways.Count, most) : plan.Count;
                plan.Insert(Mathf.Clamp(at, 0, plan.Count), Ship.Gaps + room);
                return;
            }
            // An airlock next door pulls through an open door too.
            if (power > Rules.AirlockCost + 4f + keep * 0.5f && skill > 0.2f && Roll() < By(0.3f, 0.9f))
                foreach (int i in ways)
                {
                    int other = Ship.AllGaps[i].A == room ? Ship.AllGaps[i].B : Ship.AllGaps[i].A;
                    if (!Ship.AllRooms[other].Airlock || sim.Wait[other] > 0f || (Ship.AllGaps[i].At - guess).magnitude > 3.5f) continue;
                    plan.Add(Ship.Gaps + other);
                    return;
                }
            // Nothing to hit them with: get in the way instead.
            var next = route.Next(dot, 9f);
            int ahead = -1;
            float gap = float.MaxValue;
            foreach (int i in ways)
            {
                float off = route.To(Ship.AllGaps[i].At);
                if (off < left && off < gap) { gap = off; ahead = i; }
            }
            if (ahead >= 0 && power > 12f && left < By(14f, 40f)) plan.Add(ahead);
        }

        static bool Relevant(int device, int room) => device >= Ship.Gaps ? device - Ship.Gaps == room : Ship.AllGaps[device].A == room || Ship.AllGaps[device].B == room;

        bool Joined(int a, int b)
        {
            for (int i = 0; i < Ship.Gaps; i++) if (!sim.Want[i] && (Ship.AllGaps[i].A == a && Ship.AllGaps[i].B == b || Ship.AllGaps[i].A == b && Ship.AllGaps[i].B == a)) return true;
            return false;
        }
    }
}
