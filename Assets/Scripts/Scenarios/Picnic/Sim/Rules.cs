using UnityEngine;

namespace Picnic.Sim
{
    /// <summary>What can be built, in the order of the keys.</summary>
    public enum Tool { Juice, Ketchup, Salt, Soda, Swatter, Glass }
    /// <summary>What can be sent, in the order of the keys.</summary>
    public enum Pest { Ant, Beetle, Hopper, Wasp, Snail, Raccoon }
    public enum Snack { Sandwich, Apple, Donut, Melon, Cheese, Cupcake, Hotdog, Cherry, Egg, Cookie, Banana, Pie }

    public sealed class Gun
    {
        public string Name, Says;
        public int Cost;
        /// <summary>Seconds from one shot to the next, and how far it reaches.</summary>
        public float Hurts, Every, Range;
        /// <summary>It also reaches whoever is in the air, and hurts them so much more.</summary>
        public float Air;
        /// <summary>How far round the one it aims at it hurts the others too.</summary>
        public float Splash;
    }

    public sealed class Breed
    {
        public string Name, Says;
        /// <summary>How many come at once, what they cost, and what they add to one's income.</summary>
        public int Many, Cost, Pays;
        public float Health, Speed, Armor;
        /// <summary>Sugar for whoever squashes one.</summary>
        public int Tip;
        public bool Hops, Flies;
        /// <summary>How much lunch it can carry, and from which second on it can be sent.</summary>
        public int Takes = 1, From;
        /// <summary>Nobody on foot walks through a maze if it can go over it.</summary>
        public bool Over => Hops || Flies;
    }

    /// <summary>
    /// Every number of No Picnic. A lawn is seen from the anthill between the two: u goes from the hill (0) to the blanket (Cols),
    /// v from the back (0) to the front (Rows).
    /// </summary>
    public static class Rules
    {
        public const int Cols = 8, Rows = 9, Gate = 4;
        public const float Step = 1f / 30f;
        /// <summary>How long it lasts, when more and more begin to come, and how long it goes on if both have as much left.</summary>
        public const float Seconds = 240f, Late = 165f, Extra = 45f;
        /// <summary>Lunch for each, and the places on a blanket.</summary>
        public const int Lunch = 12, Spots = 24;
        public const int StartSugar = 100, StartIncome = 18;
        public const float PayEvery = 8f;
        public const float SlapHurts = 14f, SlapReach = 0.75f, SlapWait = 0.9f;
        /// <summary>How much of what a tower has cost one gets back.</summary>
        public const float Back = 0.7f;

        static readonly Gun[] guns =
        {
            new Gun { Name = "Juice Box", Cost = 5, Says = "Only in the way. Cheap." },
            new Gun { Name = "Ketchup", Cost = 20, Hurts = 7f, Every = 0.5f, Range = 2.6f, Air = 1f, Says = "Quick squirts at one bug." },
            new Gun { Name = "Salt Shaker", Cost = 30, Hurts = 2f, Every = 0.4f, Range = 1.9f, Says = "Slows everyone around it. Snails hate it." },
            new Gun { Name = "Shaken Soda", Cost = 45, Hurts = 20f, Every = 2f, Range = 3.2f, Splash = 1.3f, Says = "Goes off in a whole crowd. Not at fliers." },
            new Gun { Name = "Fly Swatter", Cost = 40, Hurts = 34f, Every = 1.3f, Range = 1.6f, Splash = 0.8f, Air = 2.2f, Says = "Hits hard, right next to it. Made for wasps." },
            new Gun { Name = "Magnifying Glass", Cost = 65, Hurts = 12f, Range = 3.6f, Air = 1f, Says = "Burns hotter the longer it stays on one bug. Needs sun." },
        };
        /// <summary>How much the salt slows, how much worse it is for a snail; and how hot the magnifying glass gets, and how fast.</summary>
        public const float SaltSlow = 0.5f, SaltSnail = 9f, GlassMost = 75f, GlassHeats = 2.2f;

        static readonly Breed[] breeds =
        {
            new Breed { Name = "Ants", Many = 6, Cost = 12, Pays = 1, Health = 19f, Speed = 1.2f, Tip = 1, Says = "Six of them. They add up." },
            new Breed { Name = "Beetle", Many = 1, Cost = 25, Pays = 2, Health = 150f, Speed = 0.7f, Tip = 5, Armor = 2f, Says = "Shrugs off the small stuff." },
            new Breed { Name = "Grasshoppers", Many = 2, Cost = 30, Pays = 2, Health = 50f, Speed = 1.3f, Tip = 4, Hops = true, Says = "Jump right over the maze." },
            new Breed { Name = "Wasps", Many = 3, Cost = 42, Pays = 3, Health = 42f, Speed = 1.25f, Tip = 4, Flies = true, Says = "Fly straight for the food." },
            new Breed { Name = "Snail", Many = 1, Cost = 60, Pays = 5, Health = 560f, Speed = 0.42f, Tip = 12, Says = "Everyone behind it slides along on its slime." },
            new Breed { Name = "The Raccoon", Many = 1, Cost = 160, Health = 1600f, Speed = 0.65f, Tip = 40, Takes = 3, From = 100, Says = "Takes three things, and knocks over what it passes." },
        };
        public const int Guns = 6, Breeds = 6;

        public static Gun Of(Tool t) => guns[(int)t];
        public static Breed Of(Pest p) => breeds[(int)p];

        static readonly float[] more = { 1f, 1.75f, 2.9f }, price = { 0f, 1f, 1.7f };
        public const int MostLevel = 2;
        /// <summary>How much harder it hits once it's stronger.</summary>
        public static float More(int level) => more[level];
        public static int Price(Tool t, int level) => Mathf.RoundToInt(Of(t).Cost * price[level] / 5f + 0.001f) * 5;
        public static float Range(Tool t, int level) => Of(t).Range + level * 0.18f;

        /// <summary>Everybody gets tougher as the afternoon goes on.</summary>
        public static float Grown(float t) => 1f + 0.06f * t + t / 75f * (t / 75f);

        public static int Cell(int c, int r) => c * Rows + r;
        public static bool Inside(int c, int r) => c >= 0 && r >= 0 && c < Cols && r < Rows;
        /// <summary>Where the things on a blanket lie, three in a row.</summary>
        public static Vector2 Spot(int i) => new Vector2(Cols + 0.62f + i % 3 * 0.92f, 0.72f + i / 3 * 1.04f + i % 3 % 2 * 0.26f);

        // A cloud's shadow goes over both lawns from left to right, and a magnifying glass in it is of no use.
        public const float CloudWide = 3.6f;
        /// <summary>Where it is on the ground: x to the right of the anthill, y to the front of it.</summary>
        public static Vector2 Cloud(float t)
        {
            float x = -24f + 0.95f * t;
            if (x > 24f) x = -30f + (x - 24f) % 54f;
            return new Vector2(x, Mathf.Sin(t * 0.05f) * 2.2f);
        }

        /// <summary>From a lawn to the ground both are on: x to the right of the anthill, y to the front of it.</summary>
        public static Vector2 Ground(int side, Vector2 at) => new Vector2((side == 1 ? 1f : -1f) * (1f + at.x), at.y - Rows * 0.5f);
        public static Vector2 Lawn(Vector2 ground, out int side) { side = ground.x < 0f ? 0 : 1; return new Vector2(Mathf.Abs(ground.x) - 1f, ground.y + Rows * 0.5f); }
    }

    /// <summary>Chance that comes out the same on every computer.</summary>
    public struct Luck
    {
        uint s;
        public Luck(int seed) { s = (uint)seed; }
        public float Next()
        {
            unchecked
            {
                s += 0x6D2B79F5u;
                uint t = (s ^ s >> 15) * (1u | s);
                t = t + (t ^ t >> 7) * (61u | t) ^ t;
                return ((t ^ t >> 14) >> 8) / 16777216f;
            }
        }
    }
}
