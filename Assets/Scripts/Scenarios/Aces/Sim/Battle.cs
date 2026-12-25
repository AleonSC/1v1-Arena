using System.Collections.Generic;
using UnityEngine;

namespace Aces.Sim
{
    /// <summary>
    /// The dogfight itself: two planes, what they shoot and what floats about. No scene objects, no clock and no dice of its own,
    /// so the same sticks always lead to the same fight. That is what lets the joiner of an online game fly on by itself between
    /// two messages from the host.
    /// </summary>
    public sealed class Battle
    {
        public const int MaxBullets = 72, MaxRockets = 6, Balloons = 3;
        const float Dt = Rules.Frame, Rad = Mathf.PI / 180f;

        public readonly Plane[] P = { new Plane(), new Plane() };
        public readonly Bullet[] Bullets = new Bullet[MaxBullets];
        public readonly Rocket[] Shots = new Rocket[MaxRockets];
        public readonly Balloon[] Floats = new Balloon[Balloons];
        public readonly List<Event> Events = new List<Event>();
        public int Tick, Winner = -1;
        int dice;

        public bool Over => Winner >= 0;

        public Battle(int seed = 1)
        {
            dice = seed & 0xFFFFF;
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Face(P[i], new Vector3(side * 400f, 185f, side * 70f), new Vector3(-side, 0f, -side * 0.16f));
            }
            for (int k = 0; k < Balloons; k++) Floats[k] = new Balloon { Gift = (Gift)k, Spot = k == 0 ? 0 : Free() };
        }

        // ---------------------------------------------------------------- little helpers

        /// <summary>0 to 1.</summary>
        float Roll() { dice = (dice * 29 + 7919) % 1000003; return dice / 1000003f; }

        void Say(Ev kind, int who, Vector3 at) => Events.Add(new Event { Kind = kind, Who = who, At = at });

        public static Vector3 Unit(Vector3 v, Vector3 otherwise) { float m = v.magnitude; return m > 1e-5f ? v / m : otherwise; }

        /// <summary>v turned about an axis (one long), the same way round as Unity's own Quaternion.AngleAxis.</summary>
        public static Vector3 Spin(Vector3 v, Vector3 axis, float radians)
        {
            float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
            return v * c + Vector3.Cross(axis, v) * s + axis * (Vector3.Dot(axis, v) * (1f - c));
        }

        public static float Angle(Vector3 a, Vector3 b) => Mathf.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1f, 1f)) / Rad;

        /// <summary>a turned towards b by no more than so many degrees. Both one long.</summary>
        public static Vector3 Towards(Vector3 a, Vector3 b, float degrees)
        {
            float apart = Angle(a, b);
            if (apart <= degrees) return b;
            var axis = Vector3.Cross(a, b);
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.Cross(a, Mathf.Abs(a.y) < 0.9f ? Vector3.up : Vector3.right);
            return Spin(a, axis.normalized, degrees * Rad).normalized;
        }

        static void Face(Plane p, Vector3 at, Vector3 way)
        {
            p.Pos = at;
            p.Fwd = way.normalized;
            p.Up = Unit(Vector3.up - p.Fwd * p.Fwd.y, Vector3.forward);
        }

        /// <summary>Where to shoot from `from` to hit something that goes on as it is.</summary>
        public static Vector3 Lead(Vector3 from, Vector3 at, Vector3 vel, float speed)
        {
            var aim = at;
            for (int n = 0; n < 3; n++) aim = at + vel * ((aim - from).magnitude / speed);
            return aim;
        }

        public Vector3 LeadOn(int shooter) => Lead(P[shooter].Pos, P[1 - shooter].Pos, P[1 - shooter].Vel, Rules.GunSpeed);

        /// <summary>The stick that turns a plane towards a direction.</summary>
        public static Vector2 Steer(Plane p, Vector3 way, float sharp = 4f)
        {
            float x = Vector3.Dot(way, p.Right), y = Vector3.Dot(way, p.Up), z = Vector3.Dot(way, p.Fwd);
            float across = Mathf.Sqrt(x * x + y * y);
            if (across < 1e-4f) return z > 0f ? Vector2.zero : new Vector2(1f, 0f);
            float much = Mathf.Min(1f, Mathf.Atan2(across, z) * sharp) / across;
            return new Vector2(x * much, y * much);
        }

        public Vector3 Float(int k) => World.Moorings[Floats[k].Spot] + Vector3.up * (Mathf.Sin(Tick * Dt * 0.9f + k * 2f) * 2f);

        int Free()
        {
            for (int n = 0; n < 40; n++)
            {
                int spot = Mathf.Min(World.Moorings.Length - 1, (int)(Roll() * World.Moorings.Length));
                bool taken = false;
                for (int k = 0; k < Balloons; k++) if (Floats[k].Spot == spot) taken = true;
                if (!taken) return spot;
            }
            return 0;
        }

        // ---------------------------------------------------------------- one step

        public void Step(Stick a, Stick b)
        {
            Tick++;
            P[0].Held = a; P[1].Held = b;
            for (int i = 0; i < 2; i++)
            {
                var p = P[i];
                int down = p.Held.Buttons, fresh = down & ~p.Before;
                p.Before = down;
                if (p.Flying) { Fly(i, fresh); if (p.Flying) Arm(i, fresh); }
                else Fall(i);
            }
            Meet();
            Fire();
            Chase();
            Drift();
        }

        void Fly(int i, int fresh)
        {
            var p = P[i];
            var s = p.Held;

            // Speed
            p.Boosting = s.Boost && p.Energy > (p.Boosting ? 0f : 12f);
            p.Braking = s.Brake && !p.Boosting && p.Energy > (p.Braking ? 0f : 12f);
            p.Energy = Mathf.Clamp(p.Energy + (p.Boosting ? -Rules.BoostUse : p.Braking ? -Rules.BrakeUse : Rules.EnergyBack) * Dt, 0f, 100f);
            float want = (p.Boosting ? Rules.Boosted : p.Braking ? Rules.Braked : Rules.Cruise) - Rules.Dive * p.Fwd.y;
            p.Speed += (want - p.Speed) * Rules.SpeedUp * Dt * (p.Braking ? 1.8f : 1f);

            // Too far out, or too high: it turns back by itself, whatever the pilot wants
            float x = Mathf.Clamp(s.Fly.x, -1f, 1f), y = Mathf.Clamp(s.Fly.y, -1f, 1f);
            var flat = new Vector3(p.Pos.x, 0f, p.Pos.z);
            float outside = Mathf.Clamp01((flat.magnitude - Rules.Edge) / 40f), above = Mathf.Clamp01((p.Pos.y - Rules.Ceiling) / 25f);
            if (outside > 0f || above > 0f)
            {
                Vector3 home = (outside > 0f ? -flat.normalized : new Vector3(p.Fwd.x, 0f, p.Fwd.z).normalized) + Vector3.down * (above > 0f ? 0.5f : 0.05f);
                bool leaving = Vector3.Dot(p.Fwd, flat) > 0f || above > 0f && p.Fwd.y > -0.1f;
                if (leaving)
                {
                    var back = Steer(p, home.normalized);
                    float much = Mathf.Max(outside, above);
                    x = Mathf.Lerp(x, back.x, much); y = Mathf.Lerp(y, back.y, much);
                }
            }

            // Turning
            float quick = p.Braking ? Rules.BrakeTurn : p.Boosting ? Rules.BoostTurn : 1f;
            p.Turning += (new Vector2(x * Rules.Yaw, y * Rules.Pitch) * quick - p.Turning) * Mathf.Min(1f, Rules.Answer * Dt);
            var right = p.Right;
            float nose = -p.Turning.y * Rad * Dt;
            p.Fwd = Spin(p.Fwd, right, nose); p.Up = Spin(p.Up, right, nose);
            // Upright it turns level with the horizon; on its side or upside down, about its own middle.
            var post = Unit(Vector3.Lerp(p.Up, Vector3.up, Mathf.Clamp01(p.Up.y * 1.6f - 0.3f)), p.Up);
            float turn = p.Turning.x * Rad * Dt;
            p.Fwd = Spin(p.Fwd, post, turn); p.Up = Spin(p.Up, post, turn);

            // Levelling out: not while going over the top of a loop, and hardly at all when pointing straight up or down
            var sky = Vector3.up - p.Fwd * p.Fwd.y;
            float level = sky.magnitude;
            if (level > 0.05f && !(p.Up.y < 0.15f && Mathf.Abs(y) > 0.3f))
            {
                sky /= level;
                float tilt = Mathf.Atan2(Vector3.Dot(Vector3.Cross(p.Up, sky), p.Fwd), Vector3.Dot(p.Up, sky));
                p.Up = Spin(p.Up, p.Fwd, tilt * Mathf.Min(1f, Rules.Upright * level * level * Dt * (1f + 0.6f * Mathf.Abs(tilt))));
            }

            // Near the water it pulls itself up, as long as it isn't coming down too hard
            float low = Mathf.Clamp01((26f - p.Pos.y) / 20f);
            if (low > 0f && p.Fwd.y < 0f)
            {
                var hinge = Unit(Vector3.Cross(p.Fwd, Vector3.up), right);
                float up = low * 85f * Mathf.Min(1f, -p.Fwd.y * 5f) * Rad * Dt;
                p.Fwd = Spin(p.Fwd, hinge, up); p.Up = Spin(p.Up, hinge, up);
            }
            p.Fwd = Unit(p.Fwd, Vector3.forward);
            p.Up = Unit(p.Up - p.Fwd * Vector3.Dot(p.Up, p.Fwd), Vector3.up);
            p.Lean += (Mathf.Clamp(p.Turning.x / Rules.Yaw, -1.15f, 1.15f) * Rules.Bank - p.Lean) * Mathf.Min(1f, 5f * Dt);

            // The barrel roll
            p.RollIn = Mathf.Max(0f, p.RollIn - Dt);
            p.RollLeft = Mathf.Max(0f, p.RollLeft - Dt);
            if ((fresh & 16) != 0 && p.RollIn <= 0f)
            {
                p.RollLeft = Rules.RollTime; p.RollIn = Rules.RollEvery;
                p.RollWay = Mathf.Abs(s.Fly.x) > 0.15f ? (s.Fly.x > 0f ? 1 : -1) : -p.RollWay;
                Say(Ev.Roll, i, p.Pos);
            }

            p.Knock *= 1f - Mathf.Min(1f, 2.4f * Dt);
            p.Pos += p.Vel * Dt;
            if (p.Rolling) p.Pos += p.Right * (p.RollWay * Rules.RollSide * Mathf.PI / 2f * Mathf.Sin(p.RollLeft / Rules.RollTime * Mathf.PI) / Rules.RollTime * Dt);

            Touch(i);
        }

        /// <summary>Rock, the airship and the sea.</summary>
        void Touch(int i)
        {
            var p = P[i];
            p.ScrapeIn = Mathf.Max(0f, p.ScrapeIn - Dt);
            float room = World.Solid(Tick, p.Pos, out var away) - Rules.Radius;
            if (room < 0f)
            {
                float into = -Vector3.Dot(p.Fwd, away);
                if (into > Rules.HeadOn && p.Safe <= 0f) { Kill(i); return; }
                p.Pos -= away * room;
                p.Fwd = Unit(p.Fwd + away * (Mathf.Max(0f, into) + 0.22f), away);
                p.Up = Unit(p.Up - p.Fwd * Vector3.Dot(p.Up, p.Fwd), Vector3.up);
                p.Knock += away * 9f;
                p.Speed *= 0.86f;
                if (p.ScrapeIn <= 0f)
                {
                    p.ScrapeIn = Rules.ScrapeEvery;
                    Say(Ev.Scrape, i, p.Pos - away * Rules.Radius);
                    Hurt(i, Rules.ScrapeDamage);
                    if (!p.Flying) return;
                }
            }
            if (p.Pos.y < 2.4f)
            {
                if (-p.Vel.y > 24f && p.Safe <= 0f) { Kill(i); return; }
                p.Pos.y = 2.4f;
                if (p.Fwd.y < 0.03f)
                {
                    p.Fwd = Unit(new Vector3(p.Fwd.x, 0.03f, p.Fwd.z), Vector3.forward);
                    p.Up = Unit(p.Up - p.Fwd * Vector3.Dot(p.Up, p.Fwd), Vector3.up);
                }
            }
        }

        /// <summary>The two flying into each other.</summary>
        void Meet()
        {
            if (!P[0].Flying || !P[1].Flying) return;
            var off = P[1].Pos - P[0].Pos;
            if (off.sqrMagnitude > 7f * 7f || P[0].ScrapeIn > 0f || P[1].ScrapeIn > 0f || P[0].Safe > 0f || P[1].Safe > 0f) return;
            var away = Unit(off, Vector3.up);
            Say(Ev.Bump, 0, (P[0].Pos + P[1].Pos) * 0.5f);
            for (int i = 0; i < 2; i++) { P[i].Knock += away * (i == 0 ? -26f : 26f); P[i].ScrapeIn = Rules.ScrapeEvery * 1.6f; }
            for (int i = 0; i < 2; i++) if (P[i].Flying) Hurt(i, Mathf.Min(P[i].Hp - 1f, Rules.ScrapeDamage * 1.6f)); // it never kills: whose point would it be?
        }

        // ---------------------------------------------------------------- shooting

        /// <summary>Whether a player's guns and rockets can make out the other plane at all.</summary>
        public bool Sees(int i)
        {
            Plane p = P[i], o = P[1 - i];
            return p.Flying && o.Flying && World.Mist(o.Pos) < 0.5f && World.Mist(p.Pos) < 0.7f;
        }

        void Arm(int i, int fresh)
        {
            Plane p = P[i], o = P[1 - i];
            var s = p.Held;
            p.Safe = Mathf.Max(0f, p.Safe - Dt);
            p.Hot = Mathf.Max(0f, p.Hot - Dt);
            p.GunIn = Mathf.Max(0f, p.GunIn - Dt);
            p.RocketIn = Mathf.Max(0f, p.RocketIn - Dt);
            if (p.Rockets < Rules.Rockets && (p.RocketBack += Dt) >= Rules.RocketEvery) { p.Rockets++; p.RocketBack = 0f; Say(Ev.Restock, i, p.Pos); }

            // Guns
            bool firing = s.Guns && !p.Jammed && !p.Rolling;
            if (firing && p.GunIn <= 0f)
            {
                p.GunIn += Rules.GunEvery;
                p.Safe = 0f;
                p.Barrel ^= 1;
                var from = p.Pos + p.Fwd * 4f + p.Right * (p.Barrel == 0 ? -2.1f : 2.1f);
                Vector3 way = p.Fwd, lead = Unit(Lead(from, o.Pos, o.Vel, Rules.GunSpeed) - from, p.Fwd);
                if (Angle(way, lead) < Rules.Magnet && Sees(i)) way = Unit(Vector3.Lerp(way, lead, Rules.MagnetPull), way);
                float wide = Rules.GunSpread * Rad, a = Roll() * Mathf.PI * 2f, r = Mathf.Sqrt(Roll()) * wide;
                way = Unit(way + p.Right * (Mathf.Cos(a) * r) + p.Up * (Mathf.Sin(a) * r), way);
                Put(new Bullet { Pos = from, Way = way, Left = Rules.GunFor, Who = i, Hot = p.Hot > 0f });
                Say(Ev.Shot, i, from);
                if (p.Hot <= 0f && (p.Heat += Rules.HeatUp * Rules.GunEvery) >= 100f) { p.Heat = 100f; p.Jammed = true; Say(Ev.Jam, i, p.Pos); }
            }
            if (!firing) p.Heat = Mathf.Max(0f, p.Heat - (p.Jammed ? Rules.JamDown : Rules.HeatDown) * Dt);
            if (p.Heat <= 0f) p.Jammed = false;

            // Flares
            if (p.FlareIn > 0f && (p.FlareIn = Mathf.Max(0f, p.FlareIn - Dt)) <= 0f) Say(Ev.FlaresBack, i, p.Pos);
            if ((fresh & 32) != 0 && p.FlareIn <= 0f) { p.FlareIn = Rules.FlareEvery; Say(Ev.Flares, i, p.Pos); }

            // Rockets
            Vector3 to = o.Pos - p.Pos;
            float far = to.magnitude;
            bool held = p.Rockets > 0 && far < Rules.LockRange && far > 1f && o.Safe <= 0f && Angle(p.Fwd, to / far) < Rules.LockAngle && Sees(i) && !World.Blocked(p.Pos, o.Pos);
            float was = p.Lock;
            p.Lock = Mathf.Clamp01(p.Lock + (held ? Dt / Rules.LockTime : -Dt / Rules.LockLost));
            if (was < 1f && p.Lock >= 1f) Say(Ev.Locked, i, p.Pos);
            if ((fresh & 2) != 0 && p.RocketIn <= 0f)
            {
                if (p.Rockets <= 0) Say(Ev.Empty, i, p.Pos);
                else
                {
                    p.Rockets--;
                    p.RocketIn = Rules.RocketGap;
                    p.Safe = 0f;
                    var shot = new Rocket { Pos = p.Pos - p.Up * 1.6f + p.Fwd * 2f, Way = p.Fwd, Speed = Mathf.Max(Rules.RocketFrom, p.Speed + 15f), Left = Rules.RocketFor, Who = i, Homing = p.Lock >= 1f };
                    int slot = 0;
                    for (int k = 0; k < MaxRockets; k++) { if (Shots[k].Left <= 0f) { slot = k; break; } if (Shots[k].Left < Shots[slot].Left) slot = k; }
                    Shots[slot] = shot;
                    p.Lock = Mathf.Min(p.Lock, 0.45f);
                    Say(Ev.Rocket, i, shot.Pos);
                }
            }
        }

        void Put(Bullet b)
        {
            int slot = 0;
            for (int k = 0; k < MaxBullets; k++) { if (Bullets[k].Left <= 0f) { slot = k; break; } if (Bullets[k].Left < Bullets[slot].Left) slot = k; }
            Bullets[slot] = b;
        }

        static float Miss(Vector3 a, Vector3 way, float length, Vector3 p, out Vector3 at)
        {
            at = a + way * Mathf.Clamp(Vector3.Dot(p - a, way), 0f, length);
            return (p - at).magnitude;
        }

        void Fire()
        {
            const float step = Rules.GunSpeed * Dt;
            for (int k = 0; k < MaxBullets; k++)
            {
                ref var b = ref Bullets[k];
                if (b.Left <= 0f) continue;
                int target = 1 - b.Who;
                var o = P[target];
                if (o.Flying && Miss(b.Pos, b.Way, step, o.Pos, out var at) < Rules.GunSize)
                {
                    b.Left = 0f;
                    if (o.Rolling || o.Safe > 0f) { Say(Ev.Deflect, target, at); continue; }
                    Say(Ev.Hit, target, at);
                    Hurt(target, b.Hot ? Rules.HotDamage : Rules.GunDamage);
                    continue;
                }
                bool gone = false;
                for (int f = 0; f < Balloons && !gone; f++)
                    if (Floats[f].Back <= 0f && Miss(b.Pos, b.Way, step, Float(f), out _) < Rules.SupplySize * 0.75f) { Pop(f, b.Who); gone = true; }
                b.Pos += b.Way * step;
                b.Left -= Dt;
                if (gone) { b.Left = 0f; continue; }
                if (b.Pos.y < 0f) { b.Left = 0f; Say(Ev.Spray, b.Who, new Vector3(b.Pos.x, 0f, b.Pos.z)); }
                else if (World.Solid(Tick, b.Pos, out var away) is var room && room < 0f) { b.Left = 0f; Say(Ev.Chip, b.Who, b.Pos - away * room); }
            }
        }

        /// <summary>The rocket coming for a player that is nearest, or -1.</summary>
        public int Coming(int player, out float far)
        {
            int which = -1;
            far = 1e9f;
            for (int k = 0; k < MaxRockets; k++)
            {
                if (Shots[k].Left <= 0f || Shots[k].Who == player || !Shots[k].Homing) continue;
                float d = (Shots[k].Pos - P[player].Pos).magnitude;
                if (d < far) { far = d; which = k; }
            }
            return which;
        }

        /// <summary>Near enough for a barrel roll to shake it.</summary>
        public const float ShakeRange = 190f;

        void Chase()
        {
            for (int k = 0; k < MaxRockets; k++)
            {
                ref var r = ref Shots[k];
                if (r.Left <= 0f) continue;
                int target = 1 - r.Who;
                var o = P[target];
                var to = o.Pos - r.Pos;
                float far = to.magnitude;
                if (r.Homing)
                {
                    if (!o.Flying) r.Homing = false;
                    else if (o.Flaring) { r.Left = 0f; Say(Ev.Lured, target, r.Pos); continue; }
                    else if (o.Rolling && far < ShakeRange || o.Safe > 0f) { r.Homing = false; Say(Ev.Shaken, target, o.Pos); }
                    else if (World.Mist(o.Pos) < 0.6f) r.Way = Towards(r.Way, Unit(Lead(r.Pos, o.Pos, o.Vel, r.Speed) - r.Pos, r.Way), Rules.RocketTurn * Dt);
                }
                r.Speed = Mathf.Min(Rules.RocketTo, r.Speed + 75f * Dt);
                float step = r.Speed * Dt;
                if (o.Flying && o.Safe <= 0f && !o.Rolling && Miss(r.Pos, r.Way, step, o.Pos, out var at) < Rules.RocketNear)
                {
                    r.Left = 0f;
                    Say(Ev.RocketHit, target, at);
                    o.Knock += r.Way * 16f;
                    Hurt(target, Rules.RocketDamage);
                    continue;
                }
                for (int f = 0; f < Balloons; f++)
                    if (Floats[f].Back <= 0f && Miss(r.Pos, r.Way, step, Float(f), out _) < Rules.SupplySize) Pop(f, r.Who);
                r.Pos += r.Way * step;
                r.Left -= Dt;
                if (r.Left <= 0f || r.Pos.y < 0f || World.Solid(Tick, r.Pos, out _) < 0f) { r.Left = 0f; Say(Ev.RocketMiss, r.Who, r.Pos); }
            }
        }

        // ---------------------------------------------------------------- balloons

        void Drift()
        {
            for (int k = 0; k < Balloons; k++)
            {
                if (Floats[k].Back > 0f)
                {
                    Floats[k].Back -= Dt;
                    if (Floats[k].Back <= 0f) { Floats[k].Back = 0f; Floats[k].Spot = Free(); Floats[k].Gift = (Gift)Mathf.Min(2, (int)(Roll() * 3f)); }
                    continue;
                }
                for (int i = 0; i < 2; i++)
                    if (P[i].Flying && Floats[k].Back <= 0f && (P[i].Pos - Float(k)).sqrMagnitude < Rules.SupplySize * Rules.SupplySize) Pop(k, i);
            }
        }

        void Pop(int k, int who)
        {
            Say(Ev.Pop, who, Float(k));
            Floats[k].Back = Rules.SupplyEvery;
            var p = P[who];
            if (!p.Flying) return;
            switch (Floats[k].Gift)
            {
                case Gift.Repair: p.Hp = Mathf.Min(Rules.Health, p.Hp + Rules.Repair); break;
                case Gift.Rockets: p.Rockets = Mathf.Min(Rules.Rockets + 1, p.Rockets + 2); p.RocketBack = 0f; break;
                case Gift.Guns: p.Hot = Rules.HotFor; p.Heat = 0f; p.Jammed = false; break;
            }
        }

        // ---------------------------------------------------------------- being hit

        void Hurt(int i, float much)
        {
            var p = P[i];
            if (!p.Flying || Over) return;
            p.Hp -= much;
            if (p.Hp <= 0f) Kill(i);
        }

        void Kill(int i)
        {
            var p = P[i];
            if (!p.Flying || Over) return;
            p.Knock = p.Fwd * p.Speed * 0.9f + Vector3.up * 4f;
            p.Hp = 0f;
            p.Down = Rules.DownFor;
            p.Burst = false;
            p.Lock = p.RollLeft = 0f;
            p.Boosting = p.Braking = false;
            Say(Ev.Down, i, p.Pos);
            if (++P[1 - i].Kills >= Rules.Goal) Winner = 1 - i;
        }

        /// <summary>Shot down: it tumbles, burns and goes off, and then there is a new one.</summary>
        void Fall(int i)
        {
            var p = P[i];
            p.Down = Mathf.Max(0f, p.Down - Dt);
            if (!p.Burst)
            {
                p.Knock += (Vector3.down * 26f - p.Knock * 0.25f) * Dt;
                p.Pos += p.Knock * Dt;
                var way = Unit(p.Knock, p.Fwd);
                p.Fwd = Towards(p.Fwd, way, 60f * Dt);
                p.Up = Spin(p.Up, p.Fwd, p.RollWay * 7f * Dt);
                p.Up = Unit(p.Up - p.Fwd * Vector3.Dot(p.Up, p.Fwd), Vector3.up);
                bool hit = p.Pos.y < 1.5f || World.Solid(Tick, p.Pos, out _) < Rules.Radius * 0.6f;
                if (hit || p.Down < Rules.DownFor - 1.35f)
                {
                    p.Burst = true;
                    p.Pos.y = Mathf.Max(p.Pos.y, 1.5f);
                    Say(Ev.Boom, i, p.Pos);
                }
            }
            if (p.Down <= 0f)
            {
                if (Over) p.Down = Dt; // nobody comes back once it is decided
                else Again(i);
            }
        }

        void Again(int i)
        {
            Plane p = P[i], o = P[1 - i];
            // Far from the other one, with nothing in the way, and facing them
            float best = -1e9f;
            var at = new Vector3(0f, 230f, 0f);
            for (int n = 0; n < 12; n++)
            {
                float a = n * Mathf.PI / 6f;
                var spot = new Vector3(Mathf.Sin(a) * 500f, 200f, Mathf.Cos(a) * 500f);
                float room = World.Solid(Tick, spot, out _), good = -Mathf.Abs((spot - o.Pos).magnitude - 640f) - (room < 60f ? 1000f : 0f) - 60f * Mathf.Max(0f, Vector3.Dot(Unit(spot - o.Pos, o.Fwd), o.Fwd));
                if (good > best) { best = good; at = spot; }
            }
            int kills = p.Kills, way = p.RollWay;
            var fresh = new Plane { Kills = kills, RollWay = way, Held = p.Held, Before = p.Before, Safe = Rules.SafeFor };
            var to = o.Pos - at;
            Face(fresh, at, Unit(new Vector3(to.x, 0f, to.z), new Vector3(-at.x, 0f, -at.z)));
            P[i] = fresh;
            Say(Ev.Back, i, at);
        }

        // ---------------------------------------------------------------- sending it

        const int Header = 4, RocketSize = 9, BulletSize = 8;
        /// <summary>Bullets are sent in handfuls of so many, so that the length doesn't change all the time.</summary>
        public const int Handful = 12;
        public const int Fixed = Header + 2 * Plane.Size + MaxRockets * RocketSize + Balloons * 3;

        public int Handfuls()
        {
            int n = 0;
            for (int k = 0; k < MaxBullets; k++) if (Bullets[k].Left > 0f) n++;
            return (n + Handful - 1) / Handful;
        }

        public static int Size(int handfuls) => Fixed + handfuls * Handful * BulletSize;

        /// <summary>Everything, into an array at least Size(handfuls) longer than `at`.</summary>
        public void Save(float[] d, int at, int handfuls)
        {
            d[at++] = Tick; d[at++] = Winner; d[at++] = dice; d[at++] = handfuls;
            for (int i = 0; i < 2; i++) at = P[i].Save(d, at);
            for (int k = 0; k < MaxRockets; k++)
            {
                var r = Shots[k];
                d[at++] = r.Pos.x; d[at++] = r.Pos.y; d[at++] = r.Pos.z; d[at++] = r.Way.x; d[at++] = r.Way.y; d[at++] = r.Way.z;
                d[at++] = r.Speed; d[at++] = r.Left; d[at++] = r.Who + (r.Homing ? 2 : 0);
            }
            for (int k = 0; k < Balloons; k++) { d[at++] = (int)Floats[k].Gift; d[at++] = Floats[k].Spot; d[at++] = Floats[k].Back; }
            int end = at + handfuls * Handful * BulletSize;
            for (int k = 0; k < MaxBullets && at < end; k++)
            {
                var b = Bullets[k];
                if (b.Left <= 0f) continue;
                d[at++] = b.Pos.x; d[at++] = b.Pos.y; d[at++] = b.Pos.z; d[at++] = b.Way.x; d[at++] = b.Way.y; d[at++] = b.Way.z; d[at++] = b.Left; d[at++] = b.Who + (b.Hot ? 2 : 0);
            }
            while (at < end) d[at++] = 0f;
        }

        /// <summary>The same back again. False if it can't be: too short for what it says it holds.</summary>
        public bool Load(float[] d, int at)
        {
            if (d.Length < at + Fixed) return false;
            int handfuls = (int)d[at + 3];
            if (handfuls < 0 || handfuls * Handful > MaxBullets || d.Length < at + Size(handfuls)) return false;
            Tick = (int)d[at++]; Winner = (int)d[at++]; dice = (int)d[at++]; at++;
            for (int i = 0; i < 2; i++) at = P[i].Load(d, at);
            for (int k = 0; k < MaxRockets; k++, at += RocketSize)
                Shots[k] = new Rocket { Pos = new Vector3(d[at], d[at + 1], d[at + 2]), Way = new Vector3(d[at + 3], d[at + 4], d[at + 5]), Speed = d[at + 6], Left = d[at + 7], Who = (int)d[at + 8] & 1, Homing = d[at + 8] >= 2f };
            for (int k = 0; k < Balloons; k++, at += 3)
                Floats[k] = new Balloon { Gift = (Gift)(int)d[at], Spot = Mathf.Clamp((int)d[at + 1], 0, World.Moorings.Length - 1), Back = d[at + 2] };
            for (int k = 0; k < MaxBullets; k++)
            {
                if (k >= handfuls * Handful) { Bullets[k].Left = 0f; continue; }
                Bullets[k] = new Bullet { Pos = new Vector3(d[at], d[at + 1], d[at + 2]), Way = new Vector3(d[at + 3], d[at + 4], d[at + 5]), Left = d[at + 6], Who = (int)d[at + 7] & 1, Hot = d[at + 7] >= 2f };
                at += BulletSize;
            }
            return true;
        }
    }
}
