using UnityEngine;

namespace Wizardry
{
    /// <summary>In the order they are on the bar, and of the bits in FpsInput.Spells.</summary>
    public enum Spell { Spark, Fireball, Freeze, Barrier, Lightning, Levitation, Vortex, Blink }

    /// <summary>What a spell costs its caster. Times are in ticks: 60 a second.</summary>
    public struct SpellBook
    {
        public string Name, Short;
        /// <summary>Until it can be cast again; from the moment it leaves the wand.</summary>
        public int Cooldown;
        /// <summary>Of raising the wand before it goes off, and of lowering it before the next one.</summary>
        public int Windup, Rest;
        /// <summary>How fast its caster still walks meanwhile.</summary>
        public float Pace;

        static SpellBook S(string name, string brief, float cooldown, int windup, int rest, float pace) =>
            new SpellBook { Name = name, Short = brief, Cooldown = Mathf.RoundToInt(cooldown * 60f), Windup = windup, Rest = rest, Pace = pace };

        public const int Count = 8;

        public static readonly SpellBook[] All =
        {
            S("Spark", "Spark", 0.38f, 5, 7, 0.9f),
            S("Fireball", "Fire", 4.5f, 18, 12, 0.6f),
            S("Freeze", "Freeze", 8f, 14, 12, 0.7f),
            S("Barrier", "Barrier", 8f, 4, 12, 0.7f),
            S("Lightning", "Lightning", 8.5f, 30, 16, 0.35f),
            S("Levitation", "Levitate", 9f, 14, 12, 0.6f),
            S("Vortex", "Vortex", 12f, 20, 14, 0.5f),
            S("Blink", "Blink", 5f, 2, 8, 1f),
        };

        public static SpellBook Of(Spell s) => All[(int)s];
    }

    /// <summary>The numbers of the duel. Metres, seconds and health points; a player has 100.</summary>
    public static class Rules
    {
        public const float Full = 100f, Seconds = 120f;
        public const float Speed = 4.4f, Radius = 0.36f, Height = 1.78f;

        // What flies: how fast, how thick, how many degrees a second it turns after the rival, what it does.
        public const float SparkSpeed = 25f, SparkSize = 0.12f, SparkTurn = 38f, SparkHurt = 3f;
        public const float FireSpeed = 15f, FireSize = 0.24f, FireTurn = 12f, FireHurt = 15f, Splash = 2.5f, SplashHurt = 9f, FireShove = 7.5f, Burn = 3f;
        public const float FrostSpeed = 20f, FrostSize = 0.18f, FrostTurn = 22f, FrostHurt = 3f, Shatter = 9f;
        public const float OrbSpeed = 7.5f, OrbSize = 0.3f, OrbTurn = 14f;
        public const int OrbFlight = 72;

        public const int FrozenFor = 100, FreezeRest = 110, ThawPerTap = 7;

        public const float BoltHurt = 12f, BoltWidth = 0.42f, BoltReach = 30f;
        /// <summary>Two bolts of lightning lock when they go off within so many ticks of each other.</summary>
        public const int LockWindow = 15, LockLasts = 315;
        /// <summary>Hammering counts from this tick on: first both have to see what's going on.</summary>
        public const int LockReady = 45;
        public const float LockHurt = 18f, LockPush = 0.07f;

        public const float WardRadius = 1.45f, WardBend = 62f, WardHeight = 2.5f, WardHealth = 45f;
        public const int WardLife = 270, WardPerfect = 22;

        public const float RuneRadius = 1.5f, RuneReach = 15f, LiftHeight = 2.7f, DropHurt = 5f;
        public const int RuneArm = 30, RuneLife = 330, LiftFor = 130, LiftRest = 75;

        public const float HoleReach = 4.8f, HolePull = 26f, HoleHurt = 12f, HoleEdge = 2.7f;
        public const int HoleLife = 160;

        public const float BlinkFar = 5f;
        public const int BlinkFor = 10;
    }

    /// <summary>The room they fight in. Built in Blender to these measures: see Art/WizardDuel/hall.py.</summary>
    public static class Hall
    {
        /// <summary>How far they can walk, and where the walls are.</summary>
        public const float WalkX = 6.3f, WalkZ = 9.6f, WallX = 7.2f, WallZ = 11.6f, Top = 9f;
        public const float PillarRadius = 0.58f, Start = 7.6f;
        /// <summary>Bookcases and half columns stick out of the walls: cameras stay on this side of them.</summary>
        const float SightX = 6.38f, SightZ = 10.62f;

        public static readonly Vector2[] Pillars =
        {
            new Vector2(-3.7f, -6f), new Vector2(3.7f, -6f), new Vector2(-3.7f, -2f), new Vector2(3.7f, -2f),
            new Vector2(-3.7f, 2f), new Vector2(3.7f, 2f), new Vector2(-3.7f, 6f), new Vector2(3.7f, 6f),
        };

        /// <summary>How far a thing `thick` metres in radius gets before it meets stone. way: length 1.</summary>
        public static float Free(Vector3 from, Vector3 way, float far, float thick, bool floor = true)
        {
            float best = far;
            void Plane(float gap, float speed) { if (speed > 1e-5f) best = Mathf.Min(best, Mathf.Max(0f, gap / speed)); }
            Plane(WallX - thick - from.x, way.x); Plane(WallX - thick + from.x, -way.x);
            Plane(WallZ - thick - from.z, way.z); Plane(WallZ - thick + from.z, -way.z);
            Plane(Top - thick - from.y, way.y);
            if (floor) Plane(from.y - thick, -way.y);
            foreach (var p in Pillars) best = Mathf.Min(best, Round(from, way, p, PillarRadius + thick, best));
            return best;
        }

        /// <summary>The same for a camera.</summary>
        public static float Clear(Vector3 from, Vector3 way, float far, bool floor = true)
        {
            far = Free(from, way, far, 0.16f, floor);
            float x = SightX - from.x * Mathf.Sign(way.x), z = SightZ - from.z * Mathf.Sign(way.z);
            if (Mathf.Abs(way.x) > 1e-5f) far = Mathf.Min(far, Mathf.Max(0f, x / Mathf.Abs(way.x)));
            if (Mathf.Abs(way.z) > 1e-5f) far = Mathf.Min(far, Mathf.Max(0f, z / Mathf.Abs(way.z)));
            return far;
        }

        /// <summary>The same for one upright column. From inside it, only the way out is free.</summary>
        public static float Round(Vector3 from, Vector3 way, Vector2 middle, float radius, float far)
        {
            float x = from.x - middle.x, z = from.z - middle.y, a = way.x * way.x + way.z * way.z, b = x * way.x + z * way.z, c = x * x + z * z - radius * radius;
            float d = b * b - a * c;
            if (a < 1e-6f || d < 0f || b >= 0f) return far;
            float t = (-b - Mathf.Sqrt(d)) / a;
            return t < 0f ? (c < 0f ? 0f : far) : Mathf.Min(far, t);
        }

        /// <summary>Keeps somebody on the floor and out of the pillars.</summary>
        public static Vector2 Inside(Vector2 p, float radius)
        {
            for (int round = 0; round < 2; round++)
            {
                foreach (var c in Pillars)
                {
                    var off = p - c;
                    float far = off.magnitude, least = PillarRadius + radius;
                    if (far < least) p = c + (far > 1e-4f ? off / far : Vector2.right) * least;
                }
                p.x = Mathf.Clamp(p.x, -WalkX, WalkX); p.y = Mathf.Clamp(p.y, -WalkZ, WalkZ);
            }
            return p;
        }
    }
}
