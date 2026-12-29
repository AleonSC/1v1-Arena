using System;
using UnityEngine;

namespace Gap.Sim
{
    /// <summary>Everything somebody has dumped at the canyon. The models of the same names are made in Art/Stopgap/junk.py.</summary>
    public enum Kind : byte
    {
        Plank, Ladder, Log, Pole, Lamp,
        Door, Surfboard, Boat, Sofa, Bench, Fridge, Bathtub, Mattress, Bookshelf, Cart, Barrel, Tyre, Crate, Cone, Whiteboard, Fence, Sign, Toilet, Vending,
        /// <summary>What is left of a plank and of a ladder. They come in twos.</summary>
        HalfPlank, HalfLadder,
    }

    /// <summary>
    /// What the rules know about a kind of junk. Its longest side runs along z, its flattest is up (y), and (0, 0, 0) is where
    /// it balances; the models are exported that way too.
    /// </summary>
    public sealed class Junk
    {
        public static readonly int Kinds = Enum.GetValues(typeof(Kind)).Length;
        /// <summary>Long enough to reach over a gap on its own.</summary>
        public const int Long = 5;

        public string Name;
        public float Mass;
        public Hull[] Hulls;
        /// <summary>To each side of the middle.</summary>
        public Vector3 Half;
        public float Rough = 0.6f, Bounce = 0.05f;
        /// <summary>How often it turns up among the rest.</summary>
        public float Often = 1f;
        /// <summary>For how many seconds it bears somebody walking over the middle of a gap before it snaps. 0: it never does.</summary>
        public float Life;
        /// <summary>What it snaps into, twice.</summary>
        public Kind Bits;
        /// <summary>It is as good this way up as that: 1 only as it is, 2 also upside down, 4 on every side.</summary>
        public int Ways = 1;
        /// <summary>Degrees it is rolled over to be walked on: a boat and a bathtub are best upside down.</summary>
        public float Roll;
        /// <summary>Lying like that, how high above its middle people walk.</summary>
        public float Deck;
        /// <summary>How much farther it throws whoever jumps off it. 1: it doesn't.</summary>
        public float Spring = 1f;
        /// <summary>How it lies about at the start.</summary>
        public Quaternion Stands = Quaternion.identity;
        /// <summary>One over how hard it is to turn round each of its axes.</summary>
        public Vector3 Nimble { get; private set; }
        public float Length => Half.z * 2f;
        /// <summary>Long enough to make a good half of a bridge.</summary>
        public bool Decent => Length >= 1.8f;

        public static Junk Of(Kind k) => all[(int)k];
        public static Junk Of(int k) => all[k];
        static readonly Junk[] all = new Junk[Kinds];

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Hull Box(float x, float y, float z, float hx, float hy, float hz) => Hull.Box(V(x, y, z), V(hx, hy, hz));

        static Junk New(Kind k, string name, float mass, Vector3 half, params Hull[] hulls)
        {
            // As heavy to turn as a box of that size: near enough for a sofa.
            Vector3 s = V(half.x * half.x, half.y * half.y, half.z * half.z);
            float third = mass / 3f;
            return all[(int)k] = new Junk
            {
                Name = name, Mass = mass, Half = half, Deck = half.y, Hulls = hulls.Length > 0 ? hulls : new[] { Hull.Box(Vector3.zero, half) },
                Nimble = V(1f / (third * (s.y + s.z)), 1f / (third * (s.x + s.z)), 1f / (third * Mathf.Max(0.004f, s.x + s.y))),
            };
        }

        static readonly Quaternion upright = Geo.Turn(Vector3.right, -90f);

        static Junk()
        {
            Junk j;
            j = New(Kind.Plank, "PLANK", 18f, V(0.15f, 0.03f, 2.2f)); j.Rough = 0.75f; j.Ways = 2; j.Life = 9f; j.Bits = Kind.HalfPlank;
            j = New(Kind.Ladder, "LADDER", 12f, V(0.24f, 0.04f, 2.1f)); j.Rough = 0.55f; j.Ways = 2; j.Life = 7.5f; j.Bits = Kind.HalfLadder;
            j = New(Kind.Log, "LOG", 58f, V(0.17f, 0.17f, 2.25f), Hull.Drum(Vector3.zero, 2, 0.17f, 2.25f, 10)); j.Rough = 0.85f; j.Ways = 4;
            j = New(Kind.Pole, "TELEPHONE POLE", 50f, V(0.13f, 0.13f, 2.75f),
                Hull.Drum(Vector3.zero, 2, 0.13f, 2.75f, 8), Box(0f, 0.17f, 2.2f, 0.75f, 0.05f, 0.06f)); j.Rough = 0.65f; j.Ways = 2;
            j = New(Kind.Lamp, "STREET LAMP", 34f, V(0.2f, 0.12f, 2.1f),
                Hull.Drum(V(0f, 0f, -0.05f), 2, 0.075f, 1.75f, 8), Hull.Drum(V(0f, 0f, -1.95f), 2, 0.2f, 0.15f, 8), Hull.Drum(V(0f, 0f, 1.9f), 2, 0.17f, 0.2f, 8)); j.Rough = 0.5f; j.Ways = 4; j.Deck = 0.075f;

            j = New(Kind.Door, "DOOR", 22f, V(0.46f, 0.035f, 1.02f)); j.Ways = 2;
            j = New(Kind.Surfboard, "SURFBOARD", 7f, V(0.27f, 0.045f, 1.3f),
                Box(0f, 0f, -0.2f, 0.27f, 0.045f, 0.75f), Hull.Slab(new[] { new Vector2(-0.27f, 0.55f), new Vector2(-0.16f, 1.05f), new Vector2(0f, 1.3f), new Vector2(0.16f, 1.05f), new Vector2(0.27f, 0.55f) }, -0.045f, 0.045f),
                Hull.Slab(new[] { new Vector2(0.27f, -0.95f), new Vector2(0.15f, -1.3f), new Vector2(-0.15f, -1.3f), new Vector2(-0.27f, -0.95f) }, -0.045f, 0.045f)); j.Rough = 0.2f; j.Ways = 2;
            j = New(Kind.Boat, "ROWING BOAT", 48f, V(0.62f, 0.27f, 1.65f),
                Box(0f, -0.21f, 0f, 0.40f, 0.06f, 1.35f),
                Hull.Box(V(0.50f, 0.02f, -0.15f), V(0.05f, 0.25f, 1.25f), Geo.Turn(Vector3.forward, -14f)), Hull.Box(V(-0.50f, 0.02f, -0.15f), V(0.05f, 0.25f, 1.25f), Geo.Turn(Vector3.forward, 14f)),
                Box(0f, 0.02f, -1.45f, 0.5f, 0.22f, 0.05f), Hull.Slab(new[] { new Vector2(-0.52f, 1.05f), new Vector2(-0.28f, 1.45f), new Vector2(0f, 1.65f), new Vector2(0.28f, 1.45f), new Vector2(0.52f, 1.05f) }, -0.12f, 0.27f, 0.9f)); j.Roll = 180f; j.Deck = 0.27f;
            j = New(Kind.Sofa, "SOFA", 42f, V(0.47f, 0.45f, 1.08f),
                Box(0.06f, -0.2f, 0f, 0.41f, 0.22f, 1.05f), Box(-0.36f, 0.06f, 0f, 0.12f, 0.40f, 1.05f), Box(0.05f, 0.08f, 0.97f, 0.38f, 0.16f, 0.11f), Box(0.05f, 0.08f, -0.97f, 0.38f, 0.16f, 0.11f)); j.Rough = 0.8f; j.Often = 1.2f; j.Deck = 0.02f;
            j = New(Kind.Bench, "PARK BENCH", 26f, V(0.3f, 0.45f, 0.8f),
                Box(0.05f, -0.03f, 0f, 0.25f, 0.035f, 0.8f), Hull.Box(V(-0.25f, 0.24f, 0f), V(0.03f, 0.22f, 0.8f), Geo.Turn(Vector3.forward, 10f)), Box(0f, -0.26f, 0.6f, 0.25f, 0.20f, 0.05f), Box(0f, -0.26f, -0.6f, 0.25f, 0.20f, 0.05f)); j.Deck = 0.005f;
            j = New(Kind.Fridge, "FRIDGE", 62f, V(0.38f, 0.36f, 0.92f)); j.Rough = 0.45f; j.Stands = upright; j.Ways = 4;
            j = New(Kind.Bathtub, "BATHTUB", 66f, V(0.42f, 0.32f, 0.9f),
                Box(0f, -0.24f, 0f, 0.33f, 0.07f, 0.78f), Box(0.36f, 0.05f, 0f, 0.05f, 0.25f, 0.88f), Box(-0.36f, 0.05f, 0f, 0.05f, 0.25f, 0.88f), Box(0f, 0.05f, 0.85f, 0.33f, 0.25f, 0.05f), Box(0f, 0.05f, -0.85f, 0.33f, 0.25f, 0.05f)); j.Rough = 0.4f; j.Roll = 180f; j.Deck = 0.31f;
            j = New(Kind.Mattress, "MATTRESS", 14f, V(0.62f, 0.12f, 0.98f)); j.Rough = 0.95f; j.Bounce = 0.45f; j.Ways = 2; j.Often = 1.2f; j.Spring = 1.6f;
            j = New(Kind.Bookshelf, "BOOKSHELF", 34f, V(0.55f, 0.18f, 1.0f)); j.Ways = 2; j.Stands = upright;
            j = New(Kind.Cart, "SHOPPING CART", 17f, V(0.26f, 0.45f, 0.47f), Box(0f, 0.12f, 0.02f, 0.25f, 0.22f, 0.42f), Box(0f, -0.33f, 0f, 0.22f, 0.12f, 0.40f)); j.Rough = 0.05f;
            j = New(Kind.Barrel, "OIL DRUM", 20f, V(0.31f, 0.31f, 0.46f), Hull.Drum(Vector3.zero, 2, 0.31f, 0.46f, 12)); j.Rough = 0.55f; j.Stands = upright; j.Ways = 4;
            j = New(Kind.Tyre, "TYRE", 9f, V(0.35f, 0.11f, 0.35f), Hull.Drum(Vector3.zero, 1, 0.35f, 0.11f, 12)); j.Rough = 0.9f; j.Bounce = 0.5f; j.Ways = 2; j.Spring = 1.4f;
            j = New(Kind.Crate, "CRATE", 21f, V(0.42f, 0.42f, 0.42f)); j.Ways = 4; j.Often = 1.3f;
            j = New(Kind.Cone, "TRAFFIC CONE", 2.5f, V(0.2f, 0.2f, 0.32f), Box(0f, 0f, -0.29f, 0.2f, 0.2f, 0.025f), Hull.Drum(V(0f, 0f, 0.02f), 2, 0.14f, 0.30f, 8, 0.25f)); j.Rough = 0.8f; j.Deck = 0.12f; j.Stands = upright; j.Ways = 4;
            j = New(Kind.Whiteboard, "WHITEBOARD", 15f, V(0.6f, 0.03f, 1.2f)); j.Rough = 0.3f; j.Ways = 2;
            j = New(Kind.Fence, "FENCE PANEL", 14f, V(0.5f, 0.04f, 1.0f)); j.Rough = 0.7f; j.Ways = 2;
            j = New(Kind.Sign, "STOP SIGN", 11f, V(0.36f, 0.05f, 1.25f), Hull.Drum(V(0f, 0f, -0.2f), 2, 0.035f, 1.05f, 6), Hull.Drum(V(0f, 0.045f, 0.89f), 1, 0.36f, 0.015f, 8)); j.Rough = 0.5f; j.Ways = 2; j.Often = 0.8f;
            j = New(Kind.Toilet, "TOILET", 27f, V(0.22f, 0.4f, 0.34f), Box(0f, -0.2f, 0.06f, 0.17f, 0.2f, 0.26f), Box(0f, 0.18f, -0.23f, 0.22f, 0.2f, 0.10f)); j.Rough = 0.4f; j.Deck = 0f;
            j = New(Kind.Vending, "VENDING MACHINE", 118f, V(0.5f, 0.42f, 0.95f)); j.Rough = 0.55f; j.Stands = upright; j.Ways = 4; j.Often = 0.6f;
            j = New(Kind.HalfPlank, "HALF A PLANK", 9f, V(0.15f, 0.03f, 1.08f)); j.Rough = 0.75f; j.Ways = 2; j.Often = 0f;
            j = New(Kind.HalfLadder, "HALF A LADDER", 6f, V(0.24f, 0.04f, 1.03f)); j.Rough = 0.55f; j.Ways = 2; j.Often = 0f;
        }

        public Body Make(Kind k, Vector3 at, Quaternion face)
        {
            var b = new Body { At = at, Face = face, Light = 1f / Mass, Nimble = Nimble, Rough = Rough, Bounce = Bounce, Tag = (int)k, Shapes = new Shape[Hulls.Length] };
            for (int i = 0; i < Hulls.Length; i++) b.Shapes[i] = new Shape(Hulls[i]);
            return b;
        }
    }
}
