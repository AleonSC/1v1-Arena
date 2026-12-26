using UnityEngine;

namespace Loops.Sim
{
    /// <summary>
    /// Plays Again with the same two buttons as everybody else. It remembers the last loop: which door was open when. So it runs
    /// as far as that will take it, holds the next thing for whoever it will be, and spends what is left of the loop on the other
    /// one's selves. The worse it is, the later it starts, the sooner it lets go, and the less it thinks of rubbing anybody out.
    /// </summary>
    public sealed class Brain
    {
        const float dt = Rules.Frame;
        static readonly float[] before = { Deck.DoorZ - 0.75f, Deck.GapFrom - 0.35f, Deck.ShutterZ - 0.75f }, behind = { Deck.DoorZ + 0.75f, Deck.GapTo + 0.4f, Deck.ShutterZ + 0.75f }, station = { Deck.LeverZ, Deck.PlateZ, Deck.HoldZ };

        readonly float skill;
        readonly System.Random dice;
        int loop = -1, target = -1, targetLoop;
        float start, think, yaw, until, late, patience, sway, swayAt, pushAt;
        // For each of door, bridge and shutter: did it hold that one already, has it found it shut, and which side it goes through
        readonly bool[] held = new bool[3], broken = new bool[3];
        readonly int[] side = new int[3];
        readonly float[] when = new float[3];
        int stuck;
        bool mean, lazy, down;
        // Where and when somebody from an earlier loop has hit it: that will happen again
        readonly System.Collections.Generic.List<Vector3> hurt = new System.Collections.Generic.List<Vector3>();

        public Brain(float skill, int seed) { this.skill = Mathf.Clamp01(skill); dice = new System.Random(seed); }

        float Any(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        bool Chance(float c) => dice.NextDouble() < c;
        float By(float easy, float hard) => Mathf.Lerp(easy, hard, skill);

        public Stick Think(Voyage v, int who)
        {
            var me = v.Live[who]; var foe = v.Live[1 - who];
            if (v.Phase != Phase.Run) { loop = -1; return Stick.From(Vector2.zero, me.Yaw, 0); }
            if (loop != v.Loop)
            {
                loop = v.Loop; target = -1; think = 0f; until = -1f; yaw = me.Yaw; late = 0f; pushAt = 0f;
                start = Any(0.05f, By(1.3f, 0.25f)); mean = Chance(By(0.35f, 0.85f)); lazy = Chance(By(0.45f, 0.05f));
                for (int i = 0; i < 3; i++) { held[i] = broken[i] = false; side[i] = who; }
            }
            float now = v.Time;
            if (me.Act == Act.Down && !down && (foe.At - me.At).magnitude > 2.2f && hurt.Count < 24) hurt.Add(new Vector3(me.At.x, me.At.y, now));
            down = me.Act == Act.Down;
            start -= dt; think -= dt; pushAt -= dt;
            if ((swayAt -= dt) <= 0f) { swayAt = Any(0.4f, 1.4f); sway = Any(-0.35f, 0.35f); }
            if (start > 0f || me.Act == Act.Down || me.Act == Act.Fall || me.Act == Act.Shove) { if (me.Act == Act.Down) until = -1f; return Stick.From(Vector2.zero, yaw, 0); }

            // The end of the ship: whichever hatch is open will do
            int hatch = -1;
            for (int s = 0; s < 2; s++) if (v.Open[Deck.Station(Kind.Wheel, s)] >= Rules.Enough && (hatch < 0 || Deck.Side(me.At.x) == s)) hatch = s;
            if (hatch >= 0 && me.At.y > Deck.ShutterZ)
            {
                float x = Deck.DoorX(2, hatch);
                return Push(v, me, foe, 0.05f) ?? Go(v, me, new Vector2(x, me.At.y > Deck.EndZ - 1.3f && Mathf.Abs(me.At.x - x) < 0.45f ? Deck.EndZ + 1.5f : Deck.EndZ - 0.9f), 0);
            }

            // Somebody right in front of it
            var push = Push(v, me, foe, By(0.012f, 0.10f));
            if (push.HasValue) return push.Value;

            if (think <= 0f) { think = By(0.5f, 0.15f); stuck = Plan(v, me, now); if (target >= 0 && !Worth(v, me, who)) target = -1; }

            // Hands on something: hold it until whoever comes next has got past it
            if (me.Act == Act.Hold)
            {
                var kind = Deck.KindOf(me.Station);
                if (kind == Kind.Wheel) return Stick.From(Vector2.zero, yaw, 2);
                int gate = kind == Kind.Lever ? 0 : 2;
                if (until < 0f) until = Enough(gate, me, now);
                if (now < until) return Stick.From(Vector2.zero, yaw, 2);
                held[gate] = true; until = -1f; think = 0f;
                return Stick.From(Vector2.zero, yaw, 0);
            }

            if (stuck == 3)
            {
                // All the way: to the wheel, or to theirs if they are further with it
                int w = v.Crank[1 - who] > v.Crank[who] + 0.25f && Chance(0.5f) ? 1 - who : who;
                return To(v, me, Deck.At(Deck.Station(Kind.Wheel, w), 0), 2, now);
            }
            if (!held[stuck])
            {
                if (stuck == 1)
                {
                    var plate = Deck.At(Deck.Station(Kind.Plate, who), 0);
                    if ((me.At - plate).magnitude < 0.35f)
                    {
                        if (until < 0f) until = Enough(1, me, now);
                        if (now >= until) { held[1] = true; until = -1f; think = 0f; }
                        return Stick.From(Vector2.zero, yaw, 0);
                    }
                    return To(v, me, plate, 0, now);
                }
                return To(v, me, Deck.At(Deck.Station(stuck == 0 ? Kind.Lever : Kind.Shutter, who), 0), 2, now);
            }

            // That's as far as it gets this time
            if (target < 0 && mean && now < Rules.Loop - 1.5f) Choose(v, me, who);
            if (target >= 0)
            {
                var it = Target(v, who);
                Vector2 to = it.At + it.Speed * 0.12f - me.At;
                if (to.magnitude < 1.15f && me.Wait <= 0f)
                {
                    float at = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
                    yaw = Mathf.MoveTowardsAngle(yaw, at, By(300f, 720f) * dt);
                    bool aimed = Mathf.Abs(Mathf.DeltaAngle(yaw, at)) < 14f;
                    return Stick.From(Vector2.zero, yaw, aimed && pushAt <= 0f ? 1 : 0);
                }
                return Go(v, me, it.At, 0, now);
            }
            if (Mathf.Abs(Mathf.DeltaAngle(yaw, 180f)) > 1f) yaw = Mathf.MoveTowardsAngle(yaw, 180f, 240f * dt); // looks back at them all
            return v.Near(me) >= 0 ? Go(v, me, new Vector2(Deck.Sign(who) * 1.1f, me.At.y - 1.5f), 0, now) : Stick.From(Vector2.zero, yaw, 2);
        }

        /// <summary>Until when to hold it, for somebody who sets out right away in the next loop.</summary>
        float Enough(int gate, Self me, float now)
        {
            float far = behind[gate] - (gate == 0 ? Deck.LeverZ : gate == 1 ? Deck.PlateZ : Deck.HoldZ);
            return now + 0.35f + far / Rules.Speed + (lazy ? Any(-0.6f, 0.3f) : Any(0.5f, By(2.6f, 1.2f)));
        }

        // ---------------------------------------------------------------- how far it will get

        /// <summary>The first of door, bridge and shutter that it won't get past in this loop; 3 if it'll reach the wheel.</summary>
        int Plan(Voyage v, Self me, float now)
        {
            float t = now, z = me.At.y, fast = Rules.Speed * 0.93f;
            for (int g = 0; g < 3; g++)
            {
                if (me.At.y > before[g] + 0.4f && (g != 1 || me.At.y > behind[g] - 0.5f)) { when[g] = -1f; continue; }
                // If it went to hold that one itself now: from when on would it be open?
                float mine = t + Mathf.Max(0f, station[g] - z) / fast + 0.6f;
                t += Mathf.Max(0f, before[g] - z) / fast; z = behind[g];
                float best = 99f;
                for (int s = 0; s < 2; s++)
                {
                    float at = First(v, g, s, t, now);
                    if (s != me.Who) at += 0.25f; // its own side is nearer
                    if (at < best - 0.01f) { best = at; side[g] = s; }
                }
                if (broken[g] && !Passable(v, g, side[g])) best = 99f;
                if (best > Rules.Loop - 1f || !held[g] && best - Mathf.Max(t, mine) > By(5f, 1.1f)) return g; // later selves shouldn't have to wait so long
                when[g] = best;
                t = best + (behind[g] - before[g]) / fast;
            }
            return 3;
        }

        static Kind Of(int gate) => gate == 0 ? Kind.Lever : gate == 1 ? Kind.Plate : Kind.Shutter;
        static bool Passable(Voyage v, int gate, int side) => v.Open[Deck.Station(Of(gate), side)] >= (gate == 1 ? 0.3f : Rules.Enough);

        /// <summary>When a gate can be passed, from then on, going by the last loop. A long time if never.</summary>
        float First(Voyage v, int gate, int side, float from, float now)
        {
            var log = v.Was[Deck.Station(Of(gate), side)];
            if (from - now < 0.3f && Passable(v, gate, side) && v.Held[Deck.Station(Of(gate), side)] > 0) return from;
            int through = gate == 1 ? 58 : 14;
            for (int t = Mathf.Max(0, (int)(from * 60f)); t < Rules.Ticks - through; t += 3)
            {
                if (gate == 1 && skill > 0.6f && v.Trouble.Floats(t * dt) && v.Trouble.Floats(t * dt + 1.2f)) return t * dt; // who needs a bridge?
                if (log[t] >= (gate == 1 ? 80 : 170) && log[t + through] >= (gate == 1 ? 245 : 170)) return t * dt;
            }
            return 99f;
        }

        // ---------------------------------------------------------------- getting there

        /// <summary>To a spot, and hold on to what is there.</summary>
        Stick To(Voyage v, Self me, Vector2 spot, int buttons, float now) => Go(v, me, spot, (spot - me.At).magnitude < 1.6f ? buttons : 0, now);

        /// <summary>One gate at a time, and not into the fire.</summary>
        Stick Go(Voyage v, Self me, Vector2 spot, int buttons, float now = -1f)
        {
            bool on = spot.y > me.At.y;
            Vector2 to = spot;
            bool wait = false;
            for (int i = 0; i < 3; i++)
            {
                int g = on ? i : 2 - i;
                float near = on ? before[g] : behind[g], far = on ? behind[g] : before[g];
                bool ahead = on ? me.At.y < far - 0.05f && spot.y > near : me.At.y > far + 0.05f && spot.y < near;
                if (!ahead) continue;
                int s = side[g];
                if (!Passable(v, g, s) && Passable(v, g, 1 - s)) s = 1 - s;
                float x = Deck.Sign(s) * Deck.LaneX + sway * 0.4f;
                bool inside = on ? me.At.y > near : me.At.y < near, floats = g == 1 && v.Trouble.Floats(v.Time) && v.Trouble.Floats(v.Time + (inside ? 0f : 0.9f)) && skill > 0.6f;
                if (inside || (Passable(v, g, s) || floats) && Mathf.Abs(me.At.x - x) < 0.5f) to = new Vector2(x, far + (on ? 0.4f : -0.4f));
                else
                {
                    to = new Vector2(x, near);
                    if (Mathf.Abs(me.At.y - near) < 0.5f && !Passable(v, g, s))
                    {
                        wait = Mathf.Abs(me.At.x - x) < 0.3f;
                        // It was open last time
                        if (now > when[g] + By(1.2f, 0.6f)) { late += dt; if (late > 0.3f) { broken[g] = true; late = 0f; think = 0f; if (target >= 0) target = -1; } }
                    }
                }
                break;
            }
            Vector2 way = to - me.At;
            float far_ = way.magnitude;
            if (far_ > 0.02f) way /= far_;
            if (!wait && far_ > 0.1f)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, By(360f, 620f) * dt);
                way = Mind(v, me, way);
            }
            else way = Vector2.zero;
            way *= Mathf.Clamp01(far_ * 5f) * By(0.90f, 1f);
            float a = yaw * Mathf.Deg2Rad, sn = Mathf.Sin(a), c = Mathf.Cos(a);
            return Stick.From(new Vector2(way.x * c - way.y * sn, way.x * sn + way.y * c), yaw, buttons);
        }

        /// <summary>Looks out for what is about to burn or roll over it.</summary>
        Vector2 Mind(Voyage v, Self me, Vector2 way)
        {
            if (skill < 0.3f && lazy) return way;
            float now = v.Time;
            foreach (var h in hurt)
            {
                float soon = h.z - now;
                if (soon < -0.15f || soon > 0.7f) continue;
                Vector2 off = me.At + way * (Rules.Speed * Mathf.Max(0f, soon)) - new Vector2(h.x, h.y), here = me.At - new Vector2(h.x, h.y);
                if (off.magnitude < 1.7f || here.magnitude < 1.7f) return here.magnitude < 1.9f ? new Vector2(here.x * 0.3f, here.y > 0f ? 1f : -1f).normalized : Vector2.zero;
            }
            for (int f = 0; f < 2; f++)
            {
                float to = Trouble.FireZ(f) - me.At.y, gap = Mathf.Abs(to);
                if (to * way.y <= 0f || gap > 2.2f || gap < Rules.FireWide) continue;
                float there = (gap - Rules.FireWide) / Rules.Speed, gone = (gap + Rules.FireWide + 0.2f) / Rules.Speed;
                if (v.Trouble.Burns(f, now + there) || v.Trouble.Burns(f, now + gone) || v.Trouble.Burns(f, now + 0.5f * (there + gone))) return gap < Rules.FireWide + 0.5f ? new Vector2(0f, -0.4f * Mathf.Sign(way.y)) : gap < Rules.FireWide + 0.9f ? Vector2.zero : way * 0.7f;
            }
            float past = Deck.TankZ - me.At.y;
            if (Mathf.Abs(past) < 4f && past * way.y > -Rules.TankLong * 1.2f * Mathf.Abs(way.y))
            {
                for (float t = 0f; t < 0.9f; t += 0.1f)
                {
                    Vector2 at = me.At + way * (Rules.Speed * t);
                    if (Mathf.Abs(at.y - Deck.TankZ) > Rules.TankLong + 0.5f || Mathf.Abs(at.x - v.Trouble.Tank(now + t)) > Rules.TankThick + Rules.Radius + 0.15f) continue;
                    if (Mathf.Abs(past) > Rules.TankLong + 0.7f) { if (Mathf.Abs(v.Trouble.TankSpeed(now + t)) > 0.5f) return Vector2.zero; return new Vector2(-Mathf.Sign(v.Trouble.Tank(now + t)), way.y * 0.5f).normalized; }
                    return new Vector2(Mathf.Sign(at.x - v.Trouble.Tank(now + t)) * 0.8f, way.y).normalized;
                }
            }
            return way;
        }

        // ---------------------------------------------------------------- the other one

        /// <summary>The other player, right in front of it, and not on the floor already.</summary>
        Stick? Push(Voyage v, Self me, Self foe, float chance)
        {
            if (me.Wait > 0f || foe.Safe > 0f || foe.Act == Act.Down || foe.Act == Act.Fall || foe.Act == Act.Out || me.Act == Act.Hold && Deck.KindOf(me.Station) != Kind.Wheel) { return null; }
            Vector2 to = foe.At - me.At;
            if (to.magnitude > 1.7f || !Deck.Sees(me.At, foe.At)) return null;
            float at = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
            if (pushAt < -0.5f) { if (!Chance(chance)) return null; pushAt = By(0.35f, 0.12f); } // makes up its mind
            yaw = Mathf.MoveTowardsAngle(yaw, at, By(400f, 900f) * dt);
            return Stick.From(new Vector2(0f, 0.3f), yaw, pushAt <= 0f && Mathf.Abs(Mathf.DeltaAngle(yaw, at)) < 15f ? 1 : 0);
        }

        Self Target(Voyage v, int who) => targetLoop >= v.Loop ? v.Live[1 - who] : v.Past[1 - who][targetLoop - 1];

        bool Worth(Voyage v, Self me, int who)
        {
            var it = Target(v, who);
            return it.On && it.Act != Act.Out && it.Act != Act.Fall && Reachable(v, me, it.At) && (patience -= think) > 0f;
        }

        /// <summary>No closed gate in between.</summary>
        static bool Reachable(Voyage v, Self me, Vector2 at)
        {
            for (int g = 0; g < 3; g++) if ((me.At.y - before[g]) * (at.y - behind[g]) < 0f && !Passable(v, g, 0) && !Passable(v, g, 1)) return false;
            return true;
        }

        /// <summary>Somebody of theirs to rub out: best of all one who has hold of something.</summary>
        void Choose(Voyage v, Self me, int who)
        {
            float best = 0f;
            for (int i = 0; i < v.Loop; i++)
            {
                var s = i < v.Loop - 1 ? v.Past[1 - who][i] : v.Live[1 - who];
                if (!s.On || s.Act == Act.Fall || s.Act == Act.Out || !Reachable(v, me, s.At)) continue;
                float worth = (s.Act == Act.Hold ? 3f : s.Live ? 0.5f : 0.8f) / (3f + (s.At - me.At).magnitude);
                if (worth > best) { best = worth; target = i; targetLoop = i + 1; }
            }
            if (best < 0.09f) target = -1; else patience = By(2f, 5f);
        }
    }
}
