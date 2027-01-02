using UnityEngine;

namespace Siege.Sim
{
    /// <summary>Firing, flying and hitting.</summary>
    public sealed partial class Battle
    {
        /// <summary>Half the thickness of a wall.</summary>
        const float Thick = 0.35f;

        /// <summary>Where the shots of a machine leave from.</summary>
        public static Vector2 Muzzle(Kind kind, int side, Vector2 at, float angle)
        {
            float a = angle * Mathf.Deg2Rad, way = Field.Way(side);
            var ahead = new Vector2(Mathf.Cos(a) * way, Mathf.Sin(a));
            switch (kind)
            {
                case Kind.Cannon: return at + new Vector2(0f, 1f) + ahead * 1.5f;
                case Kind.Ballista: return at + new Vector2(0f, 1.3f) + ahead * 1.1f;
                case Kind.Archers: return at + new Vector2(0.4f * way, 1.5f);
                default: return at + new Vector2(0.2f * way, 2.5f); // the top of the swing of an arm
            }
        }

        /// <summary>Which way a shot goes off at this angle.</summary>
        public static Vector2 Launch(int side, float angle, float speed)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a) * Field.Way(side), Mathf.Sin(a)) * speed;
        }

        /// <summary>What pulls on a shot in the air.</summary>
        public static Vector2 Pull(Shot kind, float wind) => new Vector2(wind * Rules.Of(kind).Wind, -Rules.Gravity);

        Trouble Shoot(Machine m, float angle)
        {
            var spec = Rules.Of(m.Kind);
            if (!spec.Aimed) return Trouble.Nothing;
            if (!AtWar) return Trouble.Truce;
            if (!m.Ready) return Trouble.NotReady;
            m.Aim = Mathf.Clamp(angle, spec.Low, spec.High);
            m.Reload = spec.Reload;
            Loose(m, spec.Shot, Launch(m.Side, m.Aim, spec.Speed));
            if (m.Floor != null) Push(m.Floor, new Vector2(-Field.Way(m.Side), -0.3f), m.Kind == Kind.Cannon ? 12f : 5f);
            Say(Happening.Fired, m.Muzzle, m.Side, (float)m.Kind);
            return Trouble.None;
        }

        void Loose(Machine m, Shot shot, Vector2 speed) =>
            Missiles.Add(new Missile { Id = NewId(), Side = m.Side, Kind = shot, At = m.Muzzle, Speed = speed });

        /// <summary>Archers pick the closest enemy on foot and lead the target.</summary>
        internal void Volley(Machine m)
        {
            Soldier best = null;
            float near = Rules.ArrowRange;
            foreach (var s in Soldiers)
            {
                float d = (s.At - m.At).magnitude;
                if (s.Side == m.Side || s.Health <= 0f || d >= near) continue;
                near = d;
                best = s;
            }
            if (best == null) { m.Reload = 0.2f; return; }
            m.Reload = Rules.Of(m.Kind).Reload * Range(0.9f, 1.1f);
            var from = m.Muzzle;
            var to = best.At + new Vector2(0f, 0.9f);
            float time = (to - from).magnitude / Rules.ArrowSpeed;
            to += best.Speed * time;
            var speed = (to - from) / time + new Vector2(0f, Rules.Gravity * time / 2f);
            float off = Range(-1f, 1f) * 0.035f;
            speed = new Vector2(speed.x - speed.y * off, speed.y + speed.x * off);
            m.Aim = Mathf.Atan2(speed.y, speed.x * Field.Way(m.Side)) * Mathf.Rad2Deg;
            Loose(m, Shot.Arrow, speed);
            Say(Happening.Fired, from, m.Side, (float)m.Kind);
        }

        /// <summary>Boiling oil, for whoever is right below.</summary>
        internal void Pour(Machine m)
        {
            float x = m.At.x + Field.Way(m.Side) * 1.6f;
            bool any = false;
            foreach (var s in Soldiers) any |= s.Side != m.Side && s.Health > 0f && s.At.y < m.At.y + 1f && Mathf.Abs(s.At.x - x) < Rules.OilReach;
            if (!any) { m.Reload = 0.15f; return; }
            m.Reload = Rules.Of(m.Kind).Reload;
            foreach (var s in Soldiers)
                if (s.Side != m.Side && s.At.y < m.At.y + 1f && Mathf.Abs(s.At.x - x) < Rules.OilReach) Hurt(s, Rules.OilDamage);
            Say(Happening.Pour, new Vector2(x, m.At.y), m.Side, m.At.y);
        }

        // ---------------------------------------------------------------- in the air

        void Fly(float dt)
        {
            for (int i = 0; i < Missiles.Count; i++)
            {
                var s = Missiles[i];
                s.Speed += Pull(s.Kind, Wind) * dt;
                var next = s.At + s.Speed * dt;
                s.age += dt;
                for (int hits = 0; hits < 6 && !s.Gone && Hit(s, s.At, next); hits++) { }
                if (!s.Gone) s.At = next;
                if (Mathf.Abs(s.At.x) > Field.Edge + 12f || s.age > 20f) s.Gone = true;
            }
            Missiles.RemoveAll(s => s.Gone);
        }

        /// <summary>Whether it hits anything on the way from one point to the next. True if it goes on afterwards.</summary>
        bool Hit(Missile s, Vector2 from, Vector2 to)
        {
            var enemy = Castles[1 - s.Side];
            var spec = Rules.Of(s.Kind);
            float first = 2f;
            Beam wall = null; Machine machine = null; Soldier soldier = null;
            foreach (var b in enemy.Truss.Beams)
                if (Crosses(from, to, b.A.At, b.B.At, Thick, out float t) && t < first && !s.through.Contains(b)) { first = t; wall = b; }
            foreach (var m in enemy.Machines)
                if (!m.Gone && Enters(from, to, m.Middle, m.Kind == Kind.King ? 1.3f : 1.05f, out float t) && t < first && !s.through.Contains(m)) { first = t; machine = m; wall = null; }
            foreach (var x in Soldiers)
                if (x.Side != s.Side && x.Health > 0f && Enters(from, to, x.At + new Vector2(0f, 0.9f), x.Kind == Troop.Ram ? 1.3f : 0.7f, out float t) && t < first && !s.through.Contains(x)) { first = t; soldier = x; machine = null; wall = null; }

            float ground = Field.Ground(Map, to.x);
            if (first > 1f)
            {
                if (to.y > ground) return false;
                // Into the ground.
                float above = from.y - Field.Ground(Map, from.x), t = above / Mathf.Max(0.001f, above + ground - to.y);
                s.At = Vector2.Lerp(from, to, t);
                s.Gone = true;
                Land(s, spec, 0);
                return false;
            }

            var at = Vector2.Lerp(from, to, first);
            s.At = at;
            float damage = spec.Damage * s.Power;
            if (spec.Radius > 1.5f)
            {
                s.Gone = true;
                Land(s, spec, wall == null ? 3 : wall.Stuff == Stuff.Stone ? 1 : 2);
                return false;
            }
            Say(Happening.Struck, at, s.Side, Code(s.Kind, wall == null ? soldier != null ? 4 : 3 : wall.Stuff == Stuff.Stone ? 1 : 2));
            if (wall != null)
            {
                s.through.Add(wall);
                float share = wall.Stuff == Stuff.Stone ? spec.Stone : s.Kind == Shot.Arrow ? 0.15f : 1f, worth = damage * share;
                Push(wall, s.Speed, s.Kind == Shot.Ball ? 26f * s.Power : 3f);
                float taken = enemy.Hurt(wall, worth);
                bool pierces = s.Kind == Shot.Bolt && wall.Stuff == Stuff.Timber;
                s.Power *= wall.Gone ? 1f - 0.85f * taken / worth : pierces ? 0.6f : 0f;
            }
            else if (machine != null)
            {
                s.through.Add(machine);
                float taken = enemy.Hurt(machine, damage);
                s.Power *= machine.Gone ? 1f - 0.85f * taken / damage : 0f;
            }
            else
            {
                s.through.Add(soldier);
                Hurt(soldier, damage * (s.Kind == Shot.Arrow && soldier.Kind == Troop.Ram ? 0.35f : 1f));
                s.Power *= s.Kind == Shot.Arrow ? 0f : 0.75f;
            }
            if (s.Power > 0.12f) return true;
            s.Gone = true;
            return false;
        }

        /// <summary>A shot and what it hit, in one number: ground, stone, timber, a machine or a soldier.</summary>
        static float Code(Shot s, int what) => (int)s * 8 + what;

        void Land(Missile s, ShotSpec spec, int what)
        {
            Say(what == 0 ? Happening.Struck : Happening.Shatter, s.At, s.Side, Code(s.Kind, what));
            if (spec.Radius <= 0f) return;
            Splash(s.At, s.Side, spec.Damage * s.Power, spec.Radius, spec.Stone, s.Kind == Shot.Boulder ? 22f : 6f);
            foreach (var x in Soldiers)
            {
                float d = (x.At + new Vector2(0f, 0.7f) - s.At).magnitude;
                if (x.Side != s.Side && d < spec.Radius + 0.4f) Hurt(x, spec.Damage * (1f - 0.5f * d / (spec.Radius + 0.4f)));
            }
            if (s.Kind != Shot.Pot) return;
            var c = Castles[1 - s.Side];
            foreach (var b in c.Truss.Beams)
                if (Distance(s.At, b.A.At, b.B.At) < spec.Radius) c.Ignite(b);
            if (s.At.y < Field.Ground(Map, s.At.x) + 1.5f)
                Blazes.Add(new Blaze { Id = NewId(), X = s.At.x, Left = Rules.GroundFireTime });
        }

        /// <summary>Where a path runs into a wall, as a share of the path.</summary>
        internal static bool Crosses(Vector2 p, Vector2 q, Vector2 a, Vector2 b, float thick, out float t)
        {
            t = 0f;
            Vector2 r = q - p, w = b - a;
            float across = r.x * w.y - r.y * w.x;
            if (Mathf.Abs(across) < 1e-5f) return false;
            var d = a - p;
            float length = w.magnitude, u = (d.x * r.y - d.y * r.x) / across, spare = 0.15f / length;
            if (u < -spare || u > 1f + spare) return false;
            float middle = (d.x * w.y - d.y * w.x) / across;
            t = middle - Mathf.Min(20f, thick * length / Mathf.Abs(across));
            if (middle < 0f || t > 1f) return false;
            t = Mathf.Max(0f, t);
            return true;
        }

        static bool Enters(Vector2 p, Vector2 q, Vector2 middle, float radius, out float t)
        {
            t = 0f;
            Vector2 d = q - p, m = p - middle;
            float a = d.sqrMagnitude, b = Vector2.Dot(m, d), c = m.sqrMagnitude - radius * radius;
            if (a < 1e-8f || c > 0f && b > 0f) return false;
            float disc = b * b - a * c;
            if (disc < 0f) return false;
            t = Mathf.Max(0f, (-b - Mathf.Sqrt(disc)) / a);
            return t <= 1f;
        }
    }
}
