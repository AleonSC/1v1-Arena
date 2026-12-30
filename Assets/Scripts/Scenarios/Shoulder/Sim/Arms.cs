using UnityEngine;

namespace Shoulder.Sim
{
    public sealed partial class Match
    {
        void Arms(Fighter p, Stick s, float dt)
        {
            p.Cool = Mathf.Max(0f, p.Cool - dt);
            bool rolls = p.Roll > 0f, helpless = p.Stun > 0f || rolls;

            // The clipboard, or an arm with a knife in it
            bool can = !helpless && p.Healing <= 0f && p.Wind <= 0f && p.Loading <= 0f && s.Guard && (p.Drives ? p.Shield > 0f : !Rules.Shoots(p.Arm));
            p.Raised = can ? Mathf.Min(9f, p.Raised + dt) : 0f;

            // A bandage: on the truck only on the roof, and nobody moves meanwhile
            bool place = p.Place != Place.Truck || p.OnRoof, still = !helpless && place && !s.Fire && !s.Dodge && p.Wind <= 0f && p.At.y <= 0f;
            if (s.Heal && still && p.Bandages > 0 && p.Hp < Rules.Health - 0.5f && Phase != Phase.Over)
            {
                if (p.Healing <= 0f) Say(Ev.Heal, p.Who);
                p.Healing += dt; p.Loading = 0f;
                if (p.Healing >= Rules.PatchFor)
                {
                    p.Healing = 0f; p.Bandages--;
                    if (!Led) p.Hp = Mathf.Min(Rules.Health, p.Hp + Rules.Patch);
                    Say(Ev.Healed, p.Who);
                }
                return;
            }
            if (p.Healing > 0f) { p.Healing = 0f; Say(Ev.Stopped, p.Who); }
            if (p.Stun > 0f) { p.Wind = 0f; p.Loading = 0f; return; }

            if (s.Slot > 0 && s.Slot - 1 != p.Slot && p.Wind <= 0f) { p.Slot = s.Slot - 1; p.Loading = 0f; p.Cool = Mathf.Max(p.Cool, 0.28f); Say(Ev.Swap, p.Who, default, default, p.Slot); }

            if (p.Wind > 0f)
            {
                if ((p.Wind -= dt) <= 0f) { p.Wind = 0f; Strike(p); }
                return;
            }
            var arm = p.Arm;
            if (p.Loading > 0f)
            {
                var g = Rules.Guns[(int)arm];
                if ((p.Loading -= dt) <= 0f)
                {
                    int i = p.Slot, more = Mathf.Min(g.One ? 1 : g.Mag - p.Mag[i], p.Spare[i]);
                    p.Mag[i] += more; p.Spare[i] -= more; p.Loading = 0f;
                    if (g.One && p.Mag[i] < g.Mag && p.Spare[i] > 0) { p.Loading = g.Load; Say(Ev.Load, p.Who, default, default, i, g.Load); }
                }
                else if (!(g.One && s.Fire && p.Mag[p.Slot] > 0)) return;
                else p.Loading = 0f;
            }
            if (rolls || p.Cool > 0f || Phase == Phase.Over) return;

            if (s.Punch) { Begin(p, Arm.Fists); return; }
            if (!p.Drives && p.Place == Place.Truck)
            {
                int w = p.Window;
                if (s.Gas && p.Gas > 0 && w >= 0 && (w != Truck.Hatch || Open[w]))
                {
                    p.Gas--; Gas = Rules.GasFor; p.Cool = 0.6f;
                    if (!Open[w]) Break(w, p.Who);
                    Say(Ev.Gas, p.Who, p.Reach, default, w);
                    return;
                }
                if (s.Charge && p.Charges > 0 && w == Truck.Hatch && !Open[w] && Fuse <= 0f)
                {
                    p.Charges--; Fuse = Rules.FuseFor; p.Cool = 0.5f;
                    Say(Ev.Charge, p.Who, new Vector3(0f, Truck.CabHigh, Truck.HatchZ));
                    return;
                }
            }
            if (Rules.Shoots(arm))
            {
                var g = Rules.Guns[(int)arm];
                int i = p.Slot;
                if (s.Load && p.Mag[i] < g.Mag && p.Spare[i] > 0) { p.Loading = g.Load; Say(Ev.Load, p.Who, default, default, i, g.Load); return; }
                if (!s.Fire || p.Raised > 0f && p.Drives) return;
                if (p.Mag[i] <= 0)
                {
                    p.Cool = 0.4f;
                    if (p.Spare[i] > 0) { p.Loading = g.Load; Say(Ev.Load, p.Who, default, default, i, g.Load); } else Say(Ev.Dry, p.Who);
                    return;
                }
                p.Mag[i]--; p.Cool = g.Wait;
                Shoot(p, s, arm, g);
                return;
            }
            if (s.Fire && p.Raised <= 0f) Begin(p, arm);
        }

        void Begin(Fighter p, Arm arm)
        {
            var b = Rules.Of(arm);
            p.Punching = arm == Arm.Fists; p.Wind = b.Wind; p.Cool = b.Wait; p.Raised = 0f; p.Loading = 0f;
            if (p.Punching) p.Fist = 1 - p.Fist;
            Say(Ev.Swing, p.Who, p.Chest, default, (int)arm);
        }

        // ---------------------------------------------------------------- shots

        static float Noise(int n) { uint z = (uint)n * 0x9E3779B9u; z = (z ^ z >> 16) * 0x85EBCA6Bu; z = (z ^ z >> 13) * 0xC2B2AE35u; return ((z ^ z >> 16) & 0xFFFFFF) / 16777216f; }

        /// <summary>From where it goes and which way: at whatever their crosshair is on.</summary>
        public void Aim(Fighter p, float yaw, float pitch, out Vector3 from, out Vector3 way)
        {
            float y = p.Yaw, x = p.Pitch;
            p.Yaw = yaw; p.Pitch = pitch;
            var eye = p.Camera(out var pivot);
            p.Yaw = y; p.Pitch = x;
            var look = Fighter.Look(yaw, pitch);
            if (p.Place == Place.Seat) { from = eye; way = look; return; }
            // Not at what is between them and the camera
            float skip = Mathf.Max(0f, Vector3.Dot(pivot - eye, look)) + 0.3f;
            var start = eye + look * skip;
            float far = Reaches(start, look, 80f, true, out _, null);
            Hits(Foe(p), start, look, far, 0.05f, ref far);
            from = p.Muzzle + look * 0.12f;
            way = (start + look * far - from).normalized;
        }

        /// <summary>How far a bullet gets, and how much of it is left once it has gone through glass or a tin roof.</summary>
        float Reaches(Vector3 from, Vector3 way, float far, bool pierces, out float left, bool[] broken)
        {
            left = 1f;
            far = Truck.Metal(from, way, far);
            if (way.y < -1e-4f) far = Mathf.Min(far, from.y / -way.y);
            if (!Moving) foreach (var c in Parked) far = Mathf.Min(far, Car(c, from, way, far));
            if (!Truck.Box(Truck.CabLow, Truck.CabTop, from, way, out float a, out float b)) return far;
            for (int i = 0; i < 2; i++)
            {
                float t = i == 0 ? a : b;
                if (t < 0f || t > far) continue;
                int w = Truck.Window(from + way * t);
                if (w == Truck.Hatch && !Open[w]) w = -1;
                if (w < 0)
                {
                    if (!pierces || Mathf.Abs((from + way * t).y - Truck.CabTop.y) > 0.01f) return t;
                    left *= Rules.Metal;
                }
                else if (!Open[w]) { left *= Rules.Glass; if (broken != null) broken[w] = true; }
            }
            return far;
        }

        /// <summary>Would a bullet get from one to the other? Glass doesn't count.</summary>
        public bool Sees(Fighter p, Fighter q)
        {
            Vector3 from = p.Place == Place.Seat ? p.Eye : p.Muzzle, d = q.Chest + (q.Eye - q.Chest) * 0.7f - from;
            float far = d.magnitude;
            if (far < 0.05f) return true;
            return Reaches(from, d / far, far, p.Arm == Arm.Shotgun && p.Place == Place.Seat, out _, null) > far - 0.25f;
        }

        static float Car(Vector3 c, Vector3 from, Vector3 way, float far)
        {
            var turn = Quaternion.Euler(0f, -c.z, 0f);
            return Truck.Box(new Vector3(-CarHalf, 0f, -CarLong), new Vector3(CarHalf, CarHigh, CarLong), turn * (from - new Vector3(c.x, 0f, c.y)), turn * way, out float a, out _) && a > 0f && a < far ? a : far;
        }

        /// <summary>Does it hit them before it has gone so far? 0: no, 1: the body, 2: the head.</summary>
        static int Hits(Fighter q, Vector3 from, Vector3 way, float far, float wide, ref float at)
        {
            if (q.Dead) return 0;
            q.Body(out var hips, out var chest, out var head);
            int hit = 0;
            if (Near(from, way, head, head + (head - chest).normalized * 0.06f, 0.145f + wide, ref far)) hit = 2;
            if (Near(from, way, hips, chest, 0.215f + wide, ref far)) hit = 1;
            if (hit > 0) at = far;
            return hit;
        }

        /// <summary>A ray and a thick line.</summary>
        static bool Near(Vector3 from, Vector3 way, Vector3 a, Vector3 b, float wide, ref float far)
        {
            Vector3 u = b - a, w = from - a;
            float uu = Vector3.Dot(u, u), ud = Vector3.Dot(u, way), dw = Vector3.Dot(way, w), uw = Vector3.Dot(u, w), k = uu - ud * ud;
            float s = k < 1e-6f ? 0f : Mathf.Clamp01((uw - ud * dw) / k), t = ud * s - dw;
            if (t < 0f) return false;
            s = Mathf.Clamp01((uw + ud * t) / Mathf.Max(uu, 1e-6f)); t = ud * s - dw;
            if (t < 0f || t > far || (from + way * t - a - u * s).sqrMagnitude > wide * wide) return false;
            far = Mathf.Max(0f, t - wide * 0.5f);
            return true;
        }

        void Shoot(Fighter p, Stick s, Arm arm, Gun g)
        {
            var broken = new bool[4];
            int hits = Fly(p, s.Yaw, s.Pitch, arm, g, broken, out var from, out var to, out float harm, out bool head, out bool metal);
            Say(Ev.Shot, p.Who, from, to, (int)arm + (metal && hits == 0 ? 8 : 0));
            for (int w = 0; w < 4; w++) if (broken[w] && !Open[w]) Break(w, p.Who);
            if (Trust && p.Who == 1)
            {
                // What they saw is what counts
                int sure = s.Sure & 7, there = Mathf.Min(hits, 7);
                if (sure != there) { harm = hits > 0 ? harm * sure / Mathf.Max(1, there) : g.Harm * (g.Pellets > 1 ? Mathf.Min(sure, g.Pellets) : Mathf.Min(sure, 1)) * Rules.Glass; hits = sure; }
                head = (s.Sure & 8) != 0;
            }
            var q = Foe(p);
            if (hits <= 0) return;
            if (q.Roll > Rules.RollFor - Rules.RollSafe) return;
            var way = (to - from).normalized;
            if (q.Drives && q.Blocks && Vector3.Dot(q.Ahead, -way) > 0.55f)
            {
                q.Shield -= harm;
                Say(Ev.Block, q.Who, q.Chest);
                if (q.Shield <= 0f) { q.Shield = 0f; Say(Ev.Broke, q.Who, q.Chest); }
                return;
            }
            Wound(q, harm, p, from, head, to, How.Gun);
        }

        /// <summary>All pellets of a shot: how many hit the other one, and where the first of those, or of all of them, ends.</summary>
        int Fly(Fighter p, float yaw, float pitch, Arm arm, in Gun g, bool[] broken, out Vector3 from, out Vector3 to, out float harm, out bool head, out bool metal)
        {
            Aim(p, yaw, pitch, out from, out var way);
            var q = Foe(p);
            float wide = g.Wide;
            if (p.Place == Place.Foot && p.Speed.sqrMagnitude > 4f) wide += 1.6f;
            if (p.Place == Place.Truck && p.Pace.sqrMagnitude > 0.05f) wide += 2f;
            if (p.Place == Place.Seat && Moving && Mathf.Abs(p.Lean.x) > 0.6f) wide += 1.5f * Wind; // out in the wind
            if (p.Held.Guard && !p.Drives) wide *= 0.45f;
            Vector3 side = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, side);
            harm = 0f; head = metal = false; to = from + way * 60f;
            int hits = 0;
            float turn = Noise(tick) * 6.283f;
            for (int i = 0; i < g.Pellets; i++)
            {
                float a = turn + i * 2.4f, r = Mathf.Tan(wide * Mathf.Deg2Rad) * (g.Pellets > 1 ? Mathf.Sqrt((i + 0.3f) / g.Pellets) : Noise(tick * 7 + 1));
                var d = (way + side * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r)).normalized;
                float far = Reaches(from, d, 60f, arm == Arm.Shotgun, out float left, broken), at = far;
                int hit = Hits(q, from, d, far, 0f, ref at);
                if (i == 0 || hit > 0 && hits == 0) { to = from + d * at; metal = far < 59f; }
                if (hit == 0) continue;
                hits++; harm += g.Harm * left * (hit == 2 ? g.Head : 1f); head |= hit == 2;
            }
            return hits;
        }

        /// <summary>For Stick.Sure: what a shot that is fired now hits here.</summary>
        public int Finds(int who, in Stick s)
        {
            var p = P[who]; var arm = p.Arm;
            if (!s.Fire || p.Dead || !Rules.Shoots(arm) || p.Mag[p.Slot] <= 0 || p.Cool > Rules.Frame * 1.5f) return 0;
            tick++;
            int hits = Fly(p, s.Yaw, s.Pitch, arm, Rules.Guns[(int)arm], new bool[4], out _, out _, out _, out bool head, out _);
            tick--;
            return Mathf.Min(hits, 7) | (head ? 8 : 0);
        }

        void Break(int w, int who)
        {
            Open[w] = true;
            Say(Ev.Glass, who, w == Truck.Left ? new Vector3(-Truck.CabHalf, 2.6f, 0.7f) : w == Truck.Right ? new Vector3(Truck.CabHalf, 2.6f, 0.7f) : w == Truck.Shield ? new Vector3(0f, 2.6f, 1.6f) : new Vector3(0f, Truck.CabHigh, Truck.HatchZ), default, w);
        }

        // ---------------------------------------------------------------- blows

        /// <summary>How far apart two of them are for a blow, or something out of reach if metal is in the way.</summary>
        float Apart(Fighter p, Fighter q)
        {
            if (p.Place == Place.Foot && q.Place == Place.Foot) { var d = q.At - p.At; return d.magnitude; }
            var outside = p.Place == Place.Truck ? p : q; var inside = p.Place == Place.Seat ? p : q;
            if (inside.Place != Place.Seat || outside.Place != Place.Truck) return p.Place == Place.Truck && q.Place == Place.Truck ? 99f : outside.Place == Place.Truck && outside.S * inside.Chest.x > 0f && !outside.OnRoof ? (outside.Chest - inside.Chest).magnitude : 99f;
            int w = outside.Window;
            if (w < 0 || w == Truck.Hatch && !Open[w]) return 99f;
            // Whoever hangs as low as they can is below the sill
            return (outside.Reach - inside.Eye).magnitude + (outside.OnRoof ? 0f : Mathf.Max(0f, -outside.Lean.y - 0.3f));
        }

        void Strike(Fighter p)
        {
            var q = Foe(p);
            var arm = p.Punching ? Arm.Fists : p.Arm; var b = Rules.Of(arm);
            bool cab = p.Place != Place.Foot;
            float reach = cab ? p.Drives ? Rules.BatThrough + (arm == Arm.Bat ? 0f : -0.12f) : Rules.Through[Mathf.Max(0, p.Window)] : b.Reach, apart = Apart(p, q);
            Fighter outside = p.Place == Place.Truck ? p : q.Place == Place.Truck ? q : null;
            int w = outside?.Window ?? -1;
            if (cab && w >= 0 && w != Truck.Hatch && !Open[w] && apart < reach + 0.4f) { Break(w, p.Who); if (!p.Drives) return; } // the first one goes into the glass
            if (apart > reach || q.Dead) return;
            Vector3 to = q.Chest - p.Chest, look = p.Place == Place.Truck ? to : Fighter.Look(p.Yaw, p.Place == Place.Seat ? p.Pitch : 0f);
            if (p.Place == Place.Seat) to = q.Reach - p.Eye; else to.y = 0f;
            if (p.Place != Place.Truck && Vector3.Dot(look.normalized, to.normalized) < 0.35f) return;
            if (q.Roll > Rules.RollFor - Rules.RollSafe) return;
            var back = q.Place == Place.Truck ? p.Eye - q.Reach : q.Place == Place.Seat ? p.Reach - q.Eye : p.Chest - q.Chest;
            if (q.Blocks && Vector3.Dot(q.Place == Place.Truck ? back.normalized : q.Ahead, back.normalized) > 0.3f)
            {
                if (q.Raised < Rules.Counter)
                {
                    Say(Ev.Counter, q.Who, q.Chest);
                    p.Stun = Rules.CounterStun; Throw(p, back.normalized * 4f, 1.3f);
                    Wound(p, Rules.CounterHarm, q, q.Chest, false, p.Chest, How.Fist);
                    return;
                }
                if (q.Drives) q.Shield = Mathf.Max(0f, q.Shield - b.Harm * 0.5f);
                Say(Ev.Block, q.Who, q.Chest);
                if (q.Shield <= 0f) Say(Ev.Broke, q.Who, q.Chest);
                return;
            }
            Say(Ev.Land, p.Who, q.Chest, default, (int)arm, b.Harm);
            Throw(q, -back.normalized * b.Push, arm == Arm.Bat ? 1.2f : arm == Arm.Fists ? 0.7f : 0f);
            if (arm == Arm.Bat) q.Stun = Mathf.Max(q.Stun, 0.6f);
            else if (arm == Arm.Fists) q.Stun = Mathf.Max(q.Stun, 0.16f);
            Wound(q, b.Harm, p, p.Chest, false, q.Chest, arm == Arm.Knife ? How.Blade : How.Fist);
        }

        /// <summary>back: how far along the truck, if that's where they are.</summary>
        void Throw(Fighter q, Vector3 speed, float back)
        {
            if (q.Place == Place.Truck) q.Z = Mathf.Max(Truck.Tail, q.Z - back);
            else if (q.Place == Place.Foot) q.Speed += new Vector3(speed.x, 0f, speed.z);
        }

        // ---------------------------------------------------------------- gadgets

        void Gadgets(float dt)
        {
            var h = Hero;
            if (Gas > 0f)
            {
                Gas = Mathf.Max(0f, Gas - dt);
                // With their head out of the window there's air
                if (h.Place == Place.Seat && h.Lean.x > -0.6f && tick % 30 == 0) Wound(h, Rules.GasHarm * 0.5f, Killer, h.Eye + Vector3.down, false, h.Eye, How.Gas);
            }
            if (Fuse <= 0f || (Fuse -= dt) > 0f) return;
            Fuse = 0f;
            var at = new Vector3(0f, Truck.CabHigh, Truck.HatchZ);
            Say(Ev.Boom, Killer.Who, at);
            Open[Truck.Hatch] = true;
            if (h.Place == Place.Seat && h.Lean.y > -0.6f && h.Lean.x > -0.6f) Wound(h, Rules.ChargeHarm, Killer, at, false, h.Eye, How.Blast);
            if (Killer.Place == Place.Truck && Killer.OnRoof && (Truck.Spot(Killer.Z, Killer.S, out _) - at).magnitude < Rules.ChargeNear) { Wound(Killer, Rules.ChargeHarm, Killer, at, false, Killer.Chest, How.Blast); Killer.Stun = 0.8f; }
        }

        // ---------------------------------------------------------------- harm

        void Stop(Fighter q) { if (q.Healing > 0f) { q.Healing = 0f; Say(Ev.Stopped, q.Who, default, default, 1); } }

        void Wound(Fighter q, float harm, Fighter by, Vector3 from, bool head, Vector3 at, How how)
        {
            if (q.Dead || Phase == Phase.Over) return;
            if (Led) return; // only the host knows
            q.Hp -= harm;
            if (how != How.Gas) Stop(q);
            Say(Ev.Hurt, q.Who, from, at, (int)how | (head ? 8 : 0), harm);
            if (q.Hp > 0f) return;
            q.Hp = 0f; q.Wind = q.Loading = q.Raised = q.Roll = 0f;
        }
    }
}
