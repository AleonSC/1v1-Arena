using Foresight;
using UnityEngine;

namespace Crunch.Sim
{
    public enum Power { Halo, Swift, White, Famine, Lead, Quake }

    /// <summary>All the numbers of Big Crunch. Units are about a planet's distance to the next; mass is in percent of what a black hole can hold.</summary>
    public static class Rules
    {
        public const float Dt = 1f / 60f;
        /// <summary>If nobody has lost by then, the smaller black hole wins.</summary>
        public const float Seconds = 180f;

        // ---- How many
        /// <summary>All planets there are, a god's galaxy at the start, how many small ones there are, and each of theirs. The first has to be a multiple of 32.</summary>
        public const int Planets = 36000, Each = 14000, Strays = 5, Stray = 1600, Gods = 2, Galaxies = Gods + Strays;
        /// <summary>With fewer than this around it, a god has lost.</summary>
        public const int Fewest = 300;

        // ---- Where
        public const float W = 55f, H = 31f;
        /// <summary>The same on both sides, and nothing in between the two gods.</summary>
        public static readonly Vector2[] Starts = { new Vector2(-28f, 0f), new Vector2(28f, 0f), new Vector2(-19f, -22f), new Vector2(19f, -22f), new Vector2(-45f, 21f), new Vector2(45f, 21f), new Vector2(0f, 23f) };
        /// <summary>How far out a god's planets go round at the start, beyond the hole.</summary>
        public const float Wide = 7f;

        // ---- The black hole
        /// <summary>Until it is too big, at the start, and the small ones: at the start and at the most, whatever is thrown into them.</summary>
        public const float Full = 100f, Start = 20f, StrayStart = 7f, StrayFull = 14f, Least = 3f;
        /// <summary>What it loses by itself in a second, and how much more of that for each percent it has. It gets less and less until this second, so that no match goes on forever.</summary>
        public const float Leak = 0.25f, LeakMore = 0.006f, StrayLeak = 0.05f, LeakUntil = 70f;
        /// <summary>What a planet adds for its size, how much more if it was thrown, and how close to the hole that has to come, in radii and beyond.</summary>
        public const float Feeds = 0.07f, Hot = 1.5f, HitWide = 1.12f, HitMore = 0.25f;
        /// <summary>What part of its planets falls in by itself in a second, how much more of that for each percent, and with Famine.</summary>
        public const float Falls = 0.0018f, FallsMore = 0.00003f, FallsFamine = 0.02f, StrayFalls = 0.35f;

        // ---- Moving
        public const float Top = 14f, TopLess = 0.045f, Push = 34f;
        /// <summary>How hard two gods' galaxies push each other away once they touch, and how much the small ones want to be where they began.</summary>
        public const float Apart = 24f, Home = 0.04f;

        // ---- Throwing
        /// <summary>How fast it winds up (all the way in 1 / this), how many it takes at the least and more all the way, how fast they fly and more all the way, and how far they spread.</summary>
        public const float Wind = 0.85f, Takes = 120f, TakesMore = 1100f, Throw = 33f, ThrowMore = 15f, Spread = 0.055f;
        /// <summary>How much slower planets get in a second while they fly through a galaxy, and from how slow on it catches them.</summary>
        public const float Brake = 2.2f, Catch = 13f;
        /// <summary>Never more than this part of all it has, and this many.</summary>
        public const float TakesPart = 0.22f, TakesLeast = 60f;

        // ---- Powers
        public const int Powers = 6;
        /// <summary>How long each lasts, and how long until the next.</summary>
        public static readonly float[] Lasts = { 3.5f, 6f, 0.8f, 5f, 4f, 0.8f }, Waits = { 16f, 15f, 22f, 20f, 18f, 20f };
        /// <summary>Those are for yourself, the others for your rival.</summary>
        public static bool Good(int power) => power < 3;
        /// <summary>White hole: how much lighter, down to what, and how many planets come back out.</summary>
        public const float Whiter = 16f, WhiteLeast = 4f;
        public const int WhiteSpits = 700;
        /// <summary>Quake: this part of the rival's planets flies off. Dead weight: how fast they still are, and how well they hold on to their planets.</summary>
        public const float Shakes = 0.13f, LeadTop = 0.28f, LeadGrip = 0.7f;
        public const float SwiftWind = 2f, SwiftThrow = 1.35f, SwiftSpin = 1.7f;

        public static string Name(int power) => new[] { "Halo", "Swift Hands", "White Hole", "Famine", "Dead Weight", "Quake" }[power];
    }

    /// <summary>What a player presses in one step, as it goes over the line.</summary>
    public struct Stick
    {
        /// <summary>Length up to 1.</summary>
        public Vector2 Move;
        /// <summary>Which way they aim, in degrees. 0: to the right, 90: up the screen.</summary>
        public float Aim;
        /// <summary>Held: planets gather. Let go: they fly.</summary>
        public bool Hold;
        /// <summary>One bit for each power.</summary>
        public int Cast;

        /// <summary>A power counts even if it was only pressed for a moment.</summary>
        public const long Taps = 63L << 25;

        void Do(ref Press p)
        {
            p.Do(ref Move, 7);
            p.Turn(ref Aim, 10);
            p.Do(ref Hold);
            p.Do(ref Cast, Rules.Powers);
        }

        public long Pack() { var p = Press.Packing(); var s = this; s.Do(ref p); return p.All; }
        public static Stick Unpack(long all) { var p = Press.Unpacking(all); var s = new Stick(); s.Do(ref p); return s; }
        public bool Casts(int power) => (Cast >> power & 1) != 0;
    }
}
