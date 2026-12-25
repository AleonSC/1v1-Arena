using System.Collections.Generic;
using UnityEngine;

namespace Ships.Sim
{
    /// <summary>
    /// The shape of a ship, in its own metres: x to starboard, y up from the waterline, z ahead. Art/Broadside/base.py builds the
    /// model from the same numbers, and Ships.cginc keeps the sea out of it by them: change all three.
    /// </summary>
    public static class Hull
    {
        public const float Stern = -7f, Beam = 2.42f, Keel = -1.25f, Skin = 0.12f;
        /// <summary>The open part in the middle, where the guns are and the water gathers. Its floor is at 0.</summary>
        public const float WaistAft = -3.4f, WaistFore = 3.6f;
        public const float QuarterDeck = 1f, ForeDeck = 0.8f;
        public const float StairTop = -3.45f, StairFoot = -2.45f, StairHalf = 0.72f;
        /// <summary>How high the water stands on the floor of the waist when the ship is full.</summary>
        public const float FullDepth = 1.08f;
        public const float MastZ = 0.85f, MastRadius = 0.2f;
        /// <summary>The square sail when it's all the way down: half its width, foot and head.</summary>
        public const float SailHalf = 3f, SailFoot = 3.9f, SailHead = 8.7f;

        public static readonly Vector2 WheelStand = new Vector2(0f, -4.95f);
        public const float WheelZ = -4.3f;
        /// <summary>Port aft, port fore, starboard aft, starboard fore: as in Post.</summary>
        public static readonly Vector3[] Guns = { new Vector3(-1.62f, 0.72f, -0.75f), new Vector3(-1.62f, 0.72f, 2.35f), new Vector3(1.62f, 0.72f, -0.75f), new Vector3(1.62f, 0.72f, 2.35f) };
        public const float Muzzle = 0.95f, GunStand = 0.62f;
        /// <summary>How far ahead of its middle a gun turns: there, in its port, the barrel stays where it is.</summary>
        public const float GunPivot = 0.35f;
        /// <summary>The gaps in the rail that the guns look out of: half their width, and how high their sill is.</summary>
        public const float PortHalf = 0.62f, PortSill = 0.42f;

        /// <summary>How far ahead the stem is at a height: it leans forward.</summary>
        public static float Bow(float y) => 6.56f + 0.56f * y;

        /// <summary>Half the ship's width at a spot along it and up it. 0 where there is no ship.</summary>
        public static float Half(float z, float y)
        {
            float bow = Bow(y);
            if (z <= Stern || z >= bow || y <= Keel) return 0f;
            float plan = z > 0f ? Mathf.Pow(1f - Mathf.Pow(z / bow, 2.4f), 0.78f) : 1f - 0.28f * Mathf.Pow(z / Stern, 2.2f);
            float up = y >= 0f ? 1f + 0.03f * y : Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(y / Keel, 2.2f)));
            return Beam * plan * up;
        }

        /// <summary>The top of the ship's side.</summary>
        public static float Rail(float z)
        {
            if (z < WaistAft) return 1.85f;
            if (z > WaistFore) return 1.5f + 0.1f * (z - WaistFore);
            return Mathf.Abs(z - Guns[0].z) < PortHalf || Mathf.Abs(z - Guns[1].z) < PortHalf ? PortSill : 1.2f;
        }
        public static float Deck(float z) => z < WaistAft ? QuarterDeck : z > WaistFore ? ForeDeck : 0f;

        /// <summary>Whether there is wood at a spot: the sides, the decks and all that is under them.</summary>
        public static bool Solid(Vector3 p)
        {
            float half = Half(p.z, p.y);
            if (half <= 0f || Mathf.Abs(p.x) > half || p.y > Rail(p.z)) return false;
            return p.y < Deck(p.z) || Mathf.Abs(p.x) > half - Skin || p.z < Stern + Skin || p.z > Bow(p.y) - 0.5f;
        }

        /// <summary>The floor under a sailor's feet.</summary>
        public static float Floor(Vector2 spot)
        {
            if (spot.y <= StairTop) return QuarterDeck;
            if (spot.y >= StairFoot || Mathf.Abs(spot.x) > StairHalf + 0.05f) return 0f;
            return QuarterDeck * Mathf.InverseLerp(StairFoot, StairTop, spot.y);
        }

        /// <summary>Whether a sailor fits at a spot on deck (x across, y along).</summary>
        public static bool Room(Vector2 at)
        {
            const float body = Rules.Body;
            float x = Mathf.Abs(at.x), z = at.y;
            if (z < -6.45f || z > 3.15f) return false;
            if (z < StairFoot && z > StairTop - 0.2f) return x < StairHalf - body * 0.5f; // on the stairs, between the rails
            bool up = z <= StairTop - 0.2f;
            if (x > Half(z, up ? 1.5f : 0.6f) - Skin - body - 0.06f) return false;
            if (up) return !(x < 0.5f + body && Mathf.Abs(z - WheelZ) < 0.22f + body);
            if (new Vector2(at.x, z - MastZ).sqrMagnitude < (MastRadius + body) * (MastRadius + body)) return false;
            foreach (var g in Guns)
                if (at.x * g.x > 0f && x > 0.9f - body && Mathf.Abs(z - g.z) < 0.4f + body) return false;
            return true;
        }

        public static Vector2 Stand(Post post)
        {
            if (post == Post.Wheel) return WheelStand;
            var g = Guns[post - Post.PortAft];
            return new Vector2(Mathf.Sign(g.x) * GunStand, g.z);
        }

        /// <summary>The middle of a gun that has swung: its muzzle stays in the port, and the rest goes round behind it.</summary>
        public static Vector3 GunAt(int gun, float swing) => Guns[gun] + (Geo.Way(Abeam(gun), 0f) - Geo.Way(Abeam(gun) + swing, 0f)) * GunPivot;

        /// <summary>The corners on the way from one spot on deck to another: round the wheel, over the stairs and past the mast.</summary>
        public static void Route(Vector2 from, Vector2 to, List<Vector2> into)
        {
            into.Clear();
            var at = from;
            bool ahead = to.y > from.y;
            for (int i = 0; i < corners.Length; i++)
            {
                var c = corners[ahead ? i : corners.Length - 1 - i];
                if (ahead ? c.y <= from.y || c.y >= to.y : c.y >= from.y || c.y <= to.y) continue;
                // Keeps to the side it's on, or to the side it's going to if it's in the middle.
                c.x *= Mathf.Abs(at.x) > 0.05f ? Mathf.Sign(at.x) : to.x < 0f ? -1f : 1f;
                into.Add(at = c);
            }
            into.Add(to);
        }
        static readonly Vector2[] corners =
        {
            new Vector2(1f, WheelZ - 0.55f), new Vector2(1f, WheelZ + 0.5f), new Vector2(0.42f, StairTop - 0.1f), new Vector2(0.42f, StairFoot + 0.05f),
            new Vector2(0.58f, MastZ - 0.5f), new Vector2(0.58f, MastZ + 0.5f),
        };

        /// <summary>What a sailor could take hold of from where they stand. Post.Deck: nothing.</summary>
        public static Post Near(Vector2 spot)
        {
            var best = Post.Deck;
            float reach = Rules.Reach;
            for (var p = Post.Wheel; p <= Post.StarboardFore; p++)
            {
                float d = (Stand(p) - spot).magnitude;
                // Down in the waist the wheel is out of reach, and the other way round.
                if (p == Post.Wheel != spot.y < StairTop + 0.3f || d >= reach) continue;
                reach = d; best = p;
            }
            return best;
        }

        public static bool IsGun(Post p) => p >= Post.PortAft;
        public static Post GunPost(int gun) => (Post)((int)Post.PortAft + gun);
        /// <summary>Which way a gun points when it points straight out, from the bow round to starboard.</summary>
        public static float Abeam(int gun) => gun < 2 ? -90f : 90f;
    }
}
