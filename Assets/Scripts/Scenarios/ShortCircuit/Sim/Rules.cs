using UnityEngine;

namespace Rc.Sim
{
    /// <summary>The cars there are to choose from.</summary>
    public enum Model { Buggy, Truck, Rally }

    /// <summary>What one of them can do.</summary>
    public struct Kit
    {
        public string Name, Says;
        /// <summary>For whoever chooses, out of five.</summary>
        public int Speed, Grip, Weight;
        /// <summary>How fast it gets (metres of this world a second), how hard it pulls away, how sharply it turns (degrees a second), and how much of a slide it can stop.</summary>
        public float Top, Pull, Turn, Hold;
        /// <summary>How heavy it is.</summary>
        public float Mass;
        /// <summary>How much of its speed is left beside the track, in mud and over bumps, and after a jump.</summary>
        public float Rough, Mud, Bumps, Lands;
    }

    /// <summary>All numbers of the remote control race. A car is a little less than 1 long.</summary>
    public static class Rules
    {
        public const float Frame = 1f / 60f;

        // The match
        public const int Laps = 6;
        /// <summary>To choose a car, and from there to green.</summary>
        public const float PickFor = 15f, CountFor = 3.6f;
        /// <summary>Longest that a race takes. Then whoever is ahead wins.</summary>
        public const float RaceFor = 150f;

        // The cars
        public static readonly Kit[] Kits =
        {
            new Kit { Name = "Buggy", Says = "Lands every jump", Speed = 4, Grip = 3, Weight = 2, Top = 4.95f, Pull = 7.0f, Turn = 215f, Hold = 13.0f, Mass = 0.8f, Rough = 0.66f, Mud = 0.70f, Bumps = 1.00f, Lands = 1.00f },
            new Kit { Name = "Monster truck", Says = "Shoves hardest, and mud won't stop it", Speed = 3, Grip = 4, Weight = 5, Top = 4.70f, Pull = 6.6f, Turn = 205f, Hold = 14.0f, Mass = 1.9f, Rough = 0.84f, Mud = 0.80f, Bumps = 0.90f, Lands = 0.90f },
            new Kit { Name = "Rally car", Says = "Fastest flat out", Speed = 5, Grip = 2, Weight = 3, Top = 5.25f, Pull = 6.6f, Turn = 212f, Hold = 12.0f, Mass = 1.1f, Rough = 0.56f, Mud = 0.62f, Bumps = 0.84f, Lands = 0.82f },
        };
        public const float Brake = 11f, Back = 2.0f, Roll = 1.6f;
        /// <summary>A car is two circles, this far before and behind its middle.</summary>
        public const float Half = 0.21f, Body = 0.235f, High = 0.36f;

        // Sliding on purpose
        /// <summary>How much sharper it turns then, and how much of its hold is left.</summary>
        public const float DriftTurn = 1.30f, DriftHold = 0.50f, DriftFrom = 2.2f;

        // Boost, from 0 to 1
        public const float BoostTop = 1.34f, BoostPull = 2.0f, BoostFor = 2.4f, BoostStart = 0.4f;
        public const float BoostBattery = 0.35f, BoostDrift = 0.26f, BoostAir = 0.55f;
        public const float BatteryNear = 0.42f, BatteryBack = 7f;

        // Up in the air
        public const float Gravity = 14f;

        // Trouble
        /// <summary>This far beside the edge of the track somebody puts the car back, which takes so long.</summary>
        public const float Far = 1.05f, FetchFor = 1.1f;
        /// <summary>After it has run into the cat.</summary>
        public const float DizzyFor = 0.75f, SafeFor = 1.6f;
        /// <summary>How much two cars bounce off each other, and off anything else.</summary>
        public const float Bounce = 0.45f, Wall = 0.35f;

        // The cat
        public const float CatFirst = 9f, CatLeast = 8f, CatMost = 13f, CatSpeed = 0.95f, CatWide = 0.27f, CatHalf = 0.36f;
        /// <summary>It sits up and looks for so long before it goes.</summary>
        public const float CatWarns = 1.2f;

        // The ball
        public const float BallWide = 0.40f, BallMass = 0.30f, BallRoll = 0.85f;
    }
}
